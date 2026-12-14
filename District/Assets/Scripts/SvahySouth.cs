using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    // S1/south: there is already surveyed terrain here. Do not load it twice.
    // The overlap at 904 is internal to S1 + S2, not extra territory.
    static bool svahySouth;
    static readonly int[] southHouseIds={55609131,55976042,55976043,55976044,55976033};
    sealed class SouthSheet {
        public byte[] ink;
        public (float roof,V[] ring,V[] triangles)[] homes=new (float,V[],V[])[southHouseIds.Length];
    }
    SouthSheet southSheet;
    const int SouthChartX=644,SouthChartZ=782,SouthChartW=312,SouthChartH=248;

    void FindSvahySouth(){
        svahySouth=false;southSheet=null;
        if(ClassicMap||!slunecnaBlock||!okruzniBlock)return;
        var args=Environment.GetCommandLineArgs();
        if(Array.IndexOf(args,"-streetTest")>=0&&Array.IndexOf(args,"-svahySouthBase")>=0)return;
        var resource=Resources.Load<TextAsset>("SvahySouth");
        if(!resource)return;
        try{
            using var f=new BinaryReader(new MemoryStream(resource.bytes,false));
            if(f.ReadUInt32()!=0x3130535a||f.ReadInt32()!=SouthChartX||f.ReadInt32()!=SouthChartZ||
               f.ReadInt32()!=SouthChartW||f.ReadInt32()!=SouthChartH)
                throw new InvalidDataException("Expected ZS01 / Slunečná south.");
            var book=new SouthSheet{ink=f.ReadBytes(SouthChartW*SouthChartH)};
            if(book.ink.Length!=SouthChartW*SouthChartH||f.ReadInt32()!=southHouseIds.Length)
                throw new InvalidDataException("Incomplete Slunečná area.");
            foreach(byte c in book.ink)
                if(c!=0&&c!=16&&c!=27&&c!=54&&c!=56&&c!=80&&c!=137&&c!=213)
                    throw new InvalidDataException("Invalid Slunečná chart code.");
            V[] ReadPoints(int low,int high){
                int n=f.ReadInt32();
                if(n<low||n>high)throw new InvalidDataException("Bad point count.");
                var result=new V[n];
                for(int j=0;j<n;j++){
                    float x=f.ReadSingle(),z=f.ReadSingle();
                    if(!(x>=652&&x<=775&&z>=787&&z<=910))throw new InvalidDataException("Ring outside surveyed area.");
                    result[j]=new V(x,z);
                }
                return result;
            }
            for(int i=0;i<book.homes.Length;i++){
                int id=f.ReadInt32();float roof=f.ReadSingle();int levels=f.ReadInt32();
                if(id!=southHouseIds[i]||!(roof>27&&roof<59)||levels!=(i==0?1:5))
                    throw new InvalidDataException("Unrecognised Slunečná home.");
                var ring=ReadPoints(4,32);
                int vertices=(ring.Length-2)*3;
                book.homes[i]=(roof,ring,ReadPoints(vertices,vertices));
            }
            if(f.BaseStream.Position!=f.BaseStream.Length)throw new InvalidDataException("Unexpected Slunečná bytes.");
            southSheet=book;svahySouth=true;
        }catch(Exception e)when(e is IOException||e is InvalidDataException){
            Debug.LogWarning("Slunečná south: "+e.Message+" Retaining S1/S2.");
        }finally{Resources.UnloadAsset(resource);}
    }

    void FinishSvahySouth(){
        if(!svahySouth)return;
        V offset=Chart(new V(SouthChartX,SouthChartZ));
        for(int j=0;j<SouthChartH;j++){
            int first=((int)offset.y+j)*mapW+(int)offset.x;
            for(int i=0;i<SouthChartW;i++){
                byte c=southSheet.ink[j*SouthChartW+i];
                if(c!=0)chartBytes[4*(first+i)]=c;
            }
        }
        // Keep the exact existing collision rings, RNG and dawn/night effects.
        // Only the visible shells are replaced after both grade grids exist.
        for(int i=0;i<southHouseIds.Length;i++){
            var h=southSheet.homes[i];
            SouthHouse(i,h.roof,h.ring,h.triangles);
        }
        southSheet=null;
    }
}
