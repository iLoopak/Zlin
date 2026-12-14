using System;
using System.IO;
using System.Security.Cryptography;

namespace Zlin.Dispatch {
    // All coordinates are in the survey's metres. A slot never contains live
    // actors, an unfinished mission, or settings/account data.
    internal readonly struct ShiftCheckpoint {
        public readonly long utc;
        public readonly float x,z,heading,hour;
        public readonly byte memory;
        public readonly StoryTrail trail;
        public ShiftCheckpoint(long utc,float x,float z,float heading,float hour,byte memory,StoryTrail trail=default){
            this.utc=utc;this.x=x;this.z=z;this.heading=heading;this.hour=hour;this.memory=memory;this.trail=trail;
        }
        public bool RanniDone=>(memory&1)!=0;
        public bool? Envelope=>!RanniDone?null:(memory&2)!=0;
        public bool Recipe=>(memory&4)!=0;
        public bool Board=>(memory&8)!=0;
        internal bool Valid=>utc>=630822816000000000L&&utc<=662380416000000000L
            &&x>=-2000&&x<=2000&&z>=-2000&&z<=2000&&heading>=0&&heading<360
            &&(hour==-1||hour>=0&&hour<24)&&memory<=15&&(RanniDone||memory==0)&&trail.Valid;
    }

    internal enum SlotStatus {Empty,Ready,Broken,Newer,Unavailable}
    internal readonly struct ShiftSlot {
        public readonly SlotStatus state;
        public readonly ShiftCheckpoint checkpoint;
        public readonly string revision;
        public ShiftSlot(SlotStatus state,ShiftCheckpoint checkpoint=default,string revision=null){
            this.state=state;this.checkpoint=checkpoint;this.revision=revision;
        }
    }

    internal sealed class ShiftStore {
        public const int Slots=3;
        const uint Tag=0x31534c5a; // ZLS1, little endian; version is independent.
        const ushort Version=2;
        const int OldBody=31,Body=33,Size=Body+32,ReadLimit=256;
        readonly string directory;
        public ShiftStore(string directory){this.directory=directory;}
        string PathFor(int i){
            if(i<0||i>=Slots)throw new ArgumentOutOfRangeException(nameof(i));
            return Path.Combine(directory,$"smena-{i+1}.zls");
        }
        static bool Io(Exception e)=>e is IOException||e is UnauthorizedAccessException||e is System.Security.SecurityException||e is NotSupportedException;

        static byte[] Encode(ShiftCheckpoint cp){
            using var stream=new MemoryStream(Size);
            using var writer=new BinaryWriter(stream);
            writer.Write(Tag);writer.Write(Version);writer.Write(cp.utc);
            writer.Write(cp.x);writer.Write(cp.z);writer.Write(cp.heading);writer.Write(cp.hour);writer.Write(cp.memory);writer.Write(cp.trail.bits);
            writer.Flush();
            using var sha=SHA256.Create();
            writer.Write(sha.ComputeHash(stream.GetBuffer(),0,Body));writer.Flush();
            return stream.ToArray();
        }
        static ShiftSlot Decode(byte[] bytes,string revision){
            if(bytes.Length<6)return new(SlotStatus.Broken,revision:revision);
            using var read=new BinaryReader(new MemoryStream(bytes,false));
            if(read.ReadUInt32()!=Tag)return new(SlotStatus.Broken,revision:revision);
            ushort version=read.ReadUInt16();
            if(version!=1&&version!=Version)return new(SlotStatus.Newer,revision:revision);
            int body=version==1?OldBody:Body;
            if(bytes.Length!=body+32)return new(SlotStatus.Broken,revision:revision);
            using var sha=SHA256.Create();
            var hash=sha.ComputeHash(bytes,0,body);
            for(int i=0;i<hash.Length;i++)if(hash[i]!=bytes[body+i])return new(SlotStatus.Broken,revision:revision);
            long utc=read.ReadInt64();
            float x=read.ReadSingle(),z=read.ReadSingle(),heading=read.ReadSingle(),hour=read.ReadSingle();
            byte memory=read.ReadByte();
            var trail=version==1?StoryTrail.Legacy(memory):new StoryTrail(read.ReadUInt16());
            var cp=new ShiftCheckpoint(utc,x,z,heading,hour,memory,trail);
            return cp.Valid?new(SlotStatus.Ready,cp,revision):new(SlotStatus.Broken,revision:revision);
        }
        public ShiftSlot Read(int i){
            string path=PathFor(i);
            try{
                using var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
                long n=file.Length;
                // Do not allocate an arbitrary-sized buffer for damaged files.
                var bytes=new byte[(int)Math.Min(n,ReadLimit)];
                for(int at=0;at<bytes.Length;){
                    int len=file.Read(bytes,at,bytes.Length-at);
                    if(len<=0)return new(SlotStatus.Unavailable);
                    at+=len;
                }
                using var sha=SHA256.Create();
                string revision=$"{n}:{File.GetLastWriteTimeUtc(path).Ticks}:{Convert.ToBase64String(sha.ComputeHash(bytes))}";
                // Decode the header even for oversized newer entries.
                return Decode(bytes,revision);
            }catch(FileNotFoundException){return new(SlotStatus.Empty);}
            catch(DirectoryNotFoundException){return new(SlotStatus.Empty);}
            catch(Exception e) when(Io(e)){return new(SlotStatus.Unavailable);}
        }

        public bool Write(int i,ShiftSlot expected,in ShiftCheckpoint cp,bool replace,out string error){
            string path=PathFor(i),tmp=null;
            error=null;
            if(!cp.Valid){error="Tuhle pozici nelze uložit.";return false;}
            if(expected.state==SlotStatus.Unavailable){error="Soubor není přístupný.";return false;}
            if(expected.state!=SlotStatus.Empty&&!replace){error="Přepsání vyžaduje potvrzení.";return false;}
            try{
                Directory.CreateDirectory(directory);
                string id=Guid.NewGuid().ToString("N");
                tmp=path+"."+id+".tmp";
                var bytes=Encode(cp);
                using(var file=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    file.Write(bytes,0,bytes.Length);file.Flush(true);
                }
                var current=Read(i);
                if(current.state!=expected.state||current.revision!=expected.revision){
                    error="Pozice se mezitím změnila. Vyber ji znovu.";return false;
                }
                // Atomic within this directory. Keep an exact, uniquely named
                // previous version after an explicitly confirmed replacement.
                if(current.state==SlotStatus.Empty)File.Move(tmp,path);
                else File.Replace(tmp,path,path+"."+id+".bak");
                tmp=null;
                return true;
            }catch(Exception e) when(Io(e)){
                error="Uložení se nezdařilo. Původní soubor jsme nepřepsali.";return false;
            }finally{
                if(tmp!=null)try{File.Delete(tmp);}catch(Exception e) when(Io(e)){}
            }
        }

        public static float SafeGain(float value,float baseline)=>float.IsNaN(value)||float.IsInfinity(value)
            ?baseline:Math.Max(0f,Math.Min(1f,value));
        public static int SafeSwitch(int value,int baseline)=>value==0||value==1?value:baseline;
    }
}
