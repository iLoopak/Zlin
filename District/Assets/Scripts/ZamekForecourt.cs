using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    static bool CastlePavingRequested()=>Array.IndexOf(Environment.GetCommandLineArgs(),"-zamekForecourt")>=0;
    sealed class CastlePaving {
        const int Ink=0xbf9791;
        public int vertices,equipped,faces;
        public int Expected=>pieces.Count;
        readonly Dictionary<int,Tile[]> pieces=new();
        readonly struct Tile{
            readonly bool clay;
            readonly V u,v,w;
            public Tile(bool clay,V u,V v,V w){this.clay=clay;this.u=u;this.v=v;this.w=w;}
            public void Draw(Forms g,Vector3 a,Vector3 b,Vector3 c,int original){
                // Color subdivision only. Evaluate in the parent mesh
                // plane, which can differ slightly from a new DMR lookup.
                Vector3 At(V p)=>a+(b-a)*p.x+(c-a)*p.y;
                g.Triangle(At(u),At(v),At(w),clay?Ink:original,Forms.Stone);
            }
        }
        public bool Draw(Forms box,V[] layer,int i,int original){
            if(layer.Length!=vertices||!pieces.TryGetValue(i/3,out var clip))return false;
            var a=Ground(layer[i]);var b=Ground(layer[i+1]);var c=Ground(layer[i+2]);
            foreach(var p in clip)p.Draw(box,a,b,c,original);
            equipped++;faces+=clip.Length;
            return true;
        }
        V ReadWeight(BinaryReader r){
            float x=r.ReadSingle(),z=r.ReadSingle();
            if(!(x>=-.00001f&&z>=-.00001f&&x+z<=1.00001f))
                throw new InvalidDataException("A clipped paving face left its original triangle.");
            return new V(x,z);
        }
        public static CastlePaving Read(byte[] data,byte[] parent){
            if(data.Length<44||data.Length>45000)throw new InvalidDataException("Unexpected paving payload size.");
            var art=new CastlePaving();
            using var zip=new GZipStream(new MemoryStream(data,false),CompressionMode.Decompress);
            using var r=new BinaryReader(zip);
            using var sha=SHA256.Create();
            if(r.ReadUInt32()!=0x3143465a||!r.ReadBytes(32).SequenceEqual(sha.ComputeHash(parent)))
                throw new InvalidDataException("Wrong panel or Centre survey version.");
            int v=art.vertices=r.ReadInt32(),n=r.ReadInt32(),last=-1,count=0;
            if(v<3||v>250000||v%3!=0||n<=0||n>220)throw new InvalidDataException("Wrong parent or paving scope.");
            for(int i=0;i<n;i++){
                int id=r.ReadInt32(),k=r.ReadUInt16();
                if(id<=last||id>=v/3||k<=0||k>=28||count+k>520)
                    throw new InvalidDataException("Unsorted paving entry or clipped face budget.");
                last=id;count+=k;
                var all=new Tile[k];bool seen=false;double area=0;
                for(int j=0;j<k;j++){
                    int slot=r.ReadByte();
                    if(slot>1)throw new InvalidDataException("Former forecourt uses only original gray and clay.");
                    seen|=slot==1;
                    var a=art.ReadWeight(r);var b=art.ReadWeight(r);var c=art.ReadWeight(r);
                    float ratio=(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
                    if(!(ratio>0))throw new InvalidDataException("Bad winding in forecourt piece.");
                    area+=ratio;
                    all[j]=new Tile(slot==1,a,b,c);
                }
                if(!seen||Math.Abs(area-1)>2e-5)
                    throw new InvalidDataException("Split paving pieces do not cover the parent face.");
                art.pieces.Add(id,all);
            }
            if(zip.ReadByte()!=-1)throw new InvalidDataException("Trailing paving geometry.");
            return art;
        }
    }

    CastlePaving castlePaving;
    void ReadCastlePaving(byte[] parent){
        if(!CastlePavingRequested())return;
        var source=Resources.Load<TextAsset>("ZamekForecourt");
        if(!source){Debug.LogWarning("ZÁMEK: Paving layout missing; default stone kept.");return;}
        try{castlePaving=CastlePaving.Read(source.bytes,parent);}
        catch(Exception e)when(e is IOException||e is InvalidDataException){
            Debug.LogWarning("ZÁMEK: "+e.Message+" Default stone kept.");
        }finally{Resources.UnloadAsset(source);}
    }

    // Existing OSM three-edge route around the former central forecourt.
    // These are already available to the player. The test only walks them.
    static readonly V[] castleForecourtRoute={
        new(543.6455f,197.5653f),new(540.8931f,197.78f),new(504.4141f,192.2629f),
        new(502.8404f,201.8149f),new(500.8855f,213.6873f),new(499.787f,220.3305f),
        new(513.6252f,220.1129f),new(527.4359f,221.571f),new(542.6671f,222.6405f)
    };
    float castlePavingProgress,castlePavingStall;
    int castlePavingPoint,castlePavingSteps;
    int castlePavingSurfaceProbes;
    string castlePavingSurfaceError;
    void CaptureCastlePavingSurface(){
        if((!ParkArtFlag("-zamekForecourtProof")&&!ParkArtFlag("-zamekShellProof"))||chartBytes==null)return;
        for(int i=1;i<castleForecourtRoute.Length;i++){
            var a=castleForecourtRoute[i-1];var b=castleForecourtRoute[i];
            int n=Mathf.CeilToInt(D(a,b)/.19f);
            for(int j=0;j<=n;j++){
                V p=V.Lerp(a,b,j/(float)n);
                castlePavingSurfaceProbes++;
                if(Surface(p)==54)continue;
                castlePavingSurfaceError=$"forecourt walk does not reach original gray surface at {p}";
                return;
            }
        }
    }
    void CastlePavingFrames(){
        if(delay-->0)return;
        if(stage==0){
            bool active=castlePaving!=null&&castlePaving.equipped>0;
            if(active!=(CastlePavingRequested()&&!ParkArtFlag("-zamekForecourtFallbackProof"))){
                CastleCanopyFailure("unexpected paving mode");return;
            }
            if(active&&(castlePaving.equipped!=castlePaving.Expected||castlePaving.faces==0)){
                CastleCanopyFailure("no valid paving face from the loaded archive");return;
            }
            if(castlePavingSurfaceProbes==0||castlePavingSurfaceError!=null){
                CastleCanopyFailure(castlePavingSurfaceError??"missing chart sample");return;
            }
            int probes=0;
            for(int i=1;i<castleForecourtRoute.Length;i++){
                var a=castleForecourtRoute[i-1];var b=castleForecourtRoute[i];
                int n=Mathf.CeilToInt(D(a,b)/.19f);
                for(int j=0;j<=n;j++){
                    V p=V.Lerp(a,b,j/(float)n);probes++;
                    if(Solid(p,.39f)){
                        CastleCanopyFailure($"forecourt walk is obstructed at {p}");return;
                    }
                }
            }
            Debug.Log($"ZÁMEK {castlePavingSurfaceProbes} pavement probes, {probes} collider probes, {castlePaving?.equipped??0} replaced parent faces, {castlePaving?.faces??0} pieces");
            CastleCanopyCamera(new V(526.4f,195.61f),279,true);
            Checkpoint("01-zamek-od-chodniku");return;
        }
        if(stage==1){
            var p=new V(570f,186f);
            foot=focus=new V(537.8f,197.3f);velocity=V.zero;hideHud=true;
            Draw(2);
            var view=Ground(p,57f);
            var aim=Ground(new V(509f,206f),4.6f);
            cam.nearClipPlane=.075f;cam.fieldOfView=51;
            cam.transform.SetPositionAndRotation(view,Quaternion.LookRotation(aim-view,Vector3.up));
            Shader.SetGlobalFloat("_Lift",0);Shader.SetGlobalFloat("_Arch",0);
            Checkpoint("02-zamek-predprostor-nadhled");return;
        }
        if(stage==2){
            foot=focus=castleForecourtRoute[0];velocity=V.zero;
            castlePavingPoint=1;stage++;return;
        }
        int dir=stage==3?1:-1;
        for(int tick=0;tick<256;tick++){
            V aim=castleForecourtRoute[castlePavingPoint];
            if(D(foot,aim)<.15f){
                castlePavingPoint+=dir;
                if(castlePavingPoint>=castleForecourtRoute.Length||castlePavingPoint<0){
                    Debug.Log($"ZÁMEK {(dir>0?"outward":"return")} walked {castlePavingProgress:F2} m of existing pedestrian route.");
                    if(dir<0){
                        Debug.Log("ROUTE PASS – Zámek forecourt, original gray approaches and full route both ways.");
                        Application.Quit();return;
                    }
                    stage++;castlePavingPoint=castleForecourtRoute.Length-2;castlePavingSteps=0;
                    castlePavingStall=castlePavingProgress=0;velocity=V.zero;return;
                }
                continue;
            }
            V was=foot;MoveOnFoot(new Controls{axes=aim-foot},3.38f);castlePavingSteps++;
            float dd=D(was,foot);castlePavingProgress+=dd;castlePavingStall=dd<.001f?castlePavingStall+Step:0;
            if(castlePavingStall>2.65f||castlePavingSteps>12000){
                CastleCanopyFailure($"forecourt walk stalled at {foot}, target={aim}");return;
            }
        }
    }
}
