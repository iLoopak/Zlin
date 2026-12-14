using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    const int BrezX=-48,BrezZ=-108,BrezW=33,BrezH=17;
    const int BrezMapX=-44,BrezMapZ=-98,BrezMapW=264,BrezMapH=160;
    const int BrezJoinEast=60,BrezJoinNorth=-40;
    const int BrezPavers=24; // Dusk's private ground finish for this connector.
    const string BrezLayoutDigest="GtnVzA9OgoIEZbsumcrDmqDheVnY19LKFD1odLy35qQ=";
    static BrezSheet brezWalk;
    sealed class BrezSheet {
        public float[] grade;
        public byte[] cells,ink;
        public V[] aperture,axis,trees;
        public bool directionCourses;
        public readonly V[][] mesh=new V[3][];
    }

    void FindBrezWalk(byte[] site){
        brezWalk=null;
        if(ClassicMap)return;
        var args=Environment.GetCommandLineArgs();
        bool check=Array.IndexOf(args,"-streetTest")>=0&&Array.IndexOf(args,"-brezWalkProof")>=0;
        if(Array.IndexOf(args,"-brezWalkOriginal")>=0||
           check&&Array.IndexOf(args,"-brezWalkBase")>=0)return;
        var data=Resources.Load<TextAsset>("BreznickaWalk");
        if(!data)return;
        try{
            var bytes=data.bytes;
            using var f=new BinaryReader(new MemoryStream(bytes,false));
            if(f.BaseStream.Length>700000||f.ReadUInt32()!=0x3157425A||
               f.ReadInt32()!=BrezX||f.ReadInt32()!=BrezZ||f.ReadInt32()!=BrezW||f.ReadInt32()!=BrezH||
               f.ReadInt32()!=BrezMapX||f.ReadInt32()!=BrezMapZ||
               f.ReadInt32()!=BrezMapX+BrezMapW/2||f.ReadInt32()!=BrezMapZ+BrezMapH/2)
                throw new InvalidDataException("Obrys výřezu.");
            var expected=f.ReadBytes(32);
            using var sha=SHA256.Create();
            var installed=sha.ComputeHash(site);
            if(expected.Length!=installed.Length)throw new EndOfStreamException();
            for(int i=0;i<installed.Length;i++)if(expected[i]!=installed[i])
                throw new InvalidDataException("Změněná dlaždice Site.");
            var b=new BrezSheet{grade=new float[(BrezW+1)*(BrezH+1)]};
            for(int i=0;i<b.grade.Length;i++){
                float h=f.ReadSingle();
                if(!(h>=-4&&h<=26))throw new InvalidDataException("Výška výřezu.");
                b.grade[i]=h;
            }
            b.cells=f.ReadBytes(BrezW*BrezH);
            b.ink=f.ReadBytes(BrezMapW*BrezMapH);
            if(b.cells.Length!=BrezW*BrezH||b.ink.Length!=BrezMapW*BrezMapH)throw new EndOfStreamException();
            for(int i=0;i<b.cells.Length;i++)
                if(b.cells[i]>1||i%BrezW<(BrezJoinEast-BrezX)/4&&b.cells[i]!=1)
                    throw new InvalidDataException("Dlaždice výřezu.");
            foreach(byte c in b.ink)if(c is not (0 or 16 or 27 or 54 or 56 or 137 or 213))
                throw new InvalidDataException("Mapová vrstva.");
            V[] Read(int min,int max,float x0,float z0,float x1,float z1){
                int n=f.ReadInt32();
                if(n<min||n>max)throw new InvalidDataException("Počet bodů.");
                var result=new V[n];
                for(int i=0;i<n;i++){
                    var x=f.ReadSingle();var z=f.ReadSingle();
                    if(!(x>=x0&&x<=x1&&z>=z0&&z<=z1))throw new InvalidDataException("Bod mimo výřez.");
                    result[i]=new V(x,z);
                }
                return result;
            }
            b.aperture=Read(10,360,-44,-98,88,-18);
            b.axis=Read(9,65,-42,-93,104,-12);
            b.trees=Read(0,7,BrezX,BrezZ,BrezJoinEast,BrezJoinNorth);
            for(int j=0;j<b.mesh.Length;j++){
                b.mesh[j]=Read(3,21000,BrezX-.002f,BrezZ-.002f,BrezX+4*BrezW+.002f,BrezZ+4*BrezH+.002f);
                if(b.mesh[j].Length%3!=0)throw new InvalidDataException("Síť.");
                for(int i=0;i<b.mesh[j].Length;i+=3){
                    V p=(b.mesh[j][i]+b.mesh[j][i+1]+b.mesh[j][i+2])/3;
                    if(!BrezTile(b,p))throw new InvalidDataException("Plocha mimo náhradu.");
                }
            }
            if(f.BaseStream.Position!=f.BaseStream.Length)throw new InvalidDataException("Nadbytečná data.");
            // The finish is calibrated to these surveyed edges. Other valid
            // sheets still load, but use the legacy Stone rather than stale UVs.
            b.directionCourses=Array.IndexOf(args,"-brezWalkWorldStone")<0&&
                Convert.ToBase64String(sha.ComputeHash(bytes))==BrezLayoutDigest;
            brezWalk=b;
        }catch(Exception e)when(e is IOException||e is InvalidDataException){
            Debug.LogWarning("Březnická: "+e.Message+" Původní hranice zůstává.");
        }finally{Resources.UnloadAsset(data);}
    }

    static bool BrezTile(BrezSheet b,V p){
        if(b==null||p.x<BrezX||p.x>=BrezX+4*BrezW||p.y<BrezZ||p.y>=BrezZ+4*BrezH)return false;
        int i=(int)((p.x-BrezX)*.25f),j=(int)((p.y-BrezZ)*.25f);
        return b.cells[j*BrezW+i]!=0;
    }
    static bool BrezPatchGrade(float x,float z,out float y){
        y=0;
        var b=brezWalk;
        if(b==null||x<BrezX||x>=BrezJoinEast||z<BrezZ||z>=BrezJoinNorth)return false;
        float u=(x-BrezX)*.25f,v=(z-BrezZ)*.25f;
        int i=(int)u,j=(int)v,k=j*(BrezW+1)+i;
        u-=i;v-=j;
        float a=b.grade[k+1],c=b.grade[k+BrezW+1];
        y=u+v<=1?b.grade[k]*(1-u-v)+a*u+c*v:
                  b.grade[k+BrezW+2]*(u+v-1)+a*(1-v)+c*(1-u);
        return true;
    }
    static float BrezWalkEdge(V p){
        var b=brezWalk;
        if(b==null||p.x<-47||p.x>91||p.y<-101||p.y>-15)return float.NegativeInfinity;
        float d=float.PositiveInfinity;
        bool inside=false;
        V a=b.aperture[^1];
        foreach(V q in b.aperture){
            V e=q-a;
            if((a.y>p.y)!=(q.y>p.y)&&p.x<a.x+e.x*(p.y-a.y)/e.y)inside=!inside;
            if(e.sqrMagnitude>1e-10f)d=Min(d,(p-a-e*Clamp01(V.Dot(p-a,e)/e.sqrMagnitude)).sqrMagnitude);
            a=q;
        }
        return (inside?1:-1)*Sqrt(d);
    }
    // No corresponding change to DriveZoneEdge; the old highway, bollards
    // and both directions of motor traffic stay outside this walk addition.
    void FinishBrezWalk(){
        var b=brezWalk;
        if(b==null)return;
        var inks=new[]{0xb6aca8,0xb0a69a,0x697341};
        int pavement=b.directionCourses?BrezPavers:Stone;
        for(int j=0;j<b.mesh.Length;j++){
            var model=new Forms();var v=b.mesh[j];
            int finish=j<2?pavement:Grass;
            for(int i=0;i<v.Length;i+=3)
                model.Triangle(Ground(v[i]),Ground(v[i+1]),Ground(v[i+2]),inks[j],finish);
            model.Finish("Březnická • pěší spojka, vrstva "+j,null,false,false);
            b.mesh[j]=null;
        }
        V start=Chart(new V(BrezMapX,BrezMapZ));
        for(int j=0;j<BrezMapH;j++){
            int p=((int)start.y+j)*mapW+(int)start.x;
            for(int i=0;i<BrezMapW;i++){
                byte c=b.ink[j*BrezMapW+i];
                if(c!=0)chartBytes[4*(p+i)]=c;
            }
        }
        b.ink=null;
        var state=UnityEngine.Random.state;
        try{
            UnityEngine.Random.InitState(766490247);
            if(b.trees.Length>0){
                var grove=new Forms();
                foreach(V p in b.trees)TownTree(p,grove);
                grove.Drape(Grade);
                grove.Finish("Březnická • orientační koruny DMP");
            }
        }finally{UnityEngine.Random.state=state;}
    }
}
