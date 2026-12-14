using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // Layer beside (not a replacement for) the old site. The trail is a
    // pedestrian extension. Existing public car reach and reference grades
    // are intentionally not derived from this asset.
    const int TrailCell=64;
    static TrailBook vrsava;
    sealed class TrailBook {
        public int x0,z0,x1,z1,w;
        public float[] grade;
        public TrailLeg[] legs;
        public V[][] closed;
        public V[] runout;
        public TrailTile[] tiles;
        public Dictionary<(int,int),TrailTile> chart = new();
    }
    sealed class TrailTile {
        public int x,z;
        public byte[] ink;
        public V[][] ground;
        public TrailTree[] trees;
        public TrailHouse[] homes;
        public Texture2D map;
        public Transform art,near,far;
        public V Centre=>new(x+32,z+32);
    }
    struct TrailTree {
        public V p;
        public float height,seed;
        public int kind;
        public bool hit;
    }
    struct TrailHouse {
        public long id;
        public int kind,levels;
        public float top;
        public V[] ring,facets;
    }
    sealed class TrailLeg {
        public long id;
        public float width;
        public V[] keys;
        public Rect bounds;
    }
    static bool TrailFlag(string flag){
        var args=Environment.GetCommandLineArgs();
        return Array.IndexOf(args,"-streetTest")>=0&&Array.IndexOf(args,flag)>=0;
    }
    void FindVrsavaTrail(){
        vrsava=null;
        if(!okruzniBlock||TrailFlag("-vrsavaBase"))return;
        var source=Resources.Load<TextAsset>("VrsavaTrail");
        if(!source){
            Debug.LogWarning("VRŠAVA trail resource missing; existing map kept.");
            return;
        }
        try{
            using var r=new BinaryReader(new MemoryStream(source.bytes,false));
            if(r.ReadInt32()!=0x3130465a)throw new InvalidDataException("Expected ZF01.");
            int Count(int min,int max){
                int n=r.ReadInt32();
                if(n<min||n>max)throw new InvalidDataException("Count outside trail budget.");
                return n;
            }
            float Field(float lo,float hi){
                float x=r.ReadSingle();
                if(!(x>=lo&&x<=hi))throw new InvalidDataException("Non-finite or out-of-range trail field.");
                return x;
            }
            var b=new TrailBook();
            b.x0=Count(668,990);b.z0=Count(800,1056);
            b.x1=Count(2612,2816);b.z1=Count(1550,1792);
            if((b.x0|b.x1|b.z0|b.z1)%4!=0)
                throw new InvalidDataException("Terrain not on shared grade lattice.");
            b.w=(b.x1-b.x0)/4+1;
            b.grade=new float[b.w*((b.z1-b.z0)/4+1)];
            for(int i=0;i<b.grade.Length;i++)b.grade[i]=Field(-20,130);
            V Point()=>new(Field(b.x0-65,b.x1+65),Field(b.z0-65,b.z1+65));
            V[] Read(int lo,int hi){
                var points=new V[Count(lo,hi)];
                for(int i=0;i<points.Length;i++)points[i]=Point();
                return points;
            }
            b.legs=new TrailLeg[Count(21,21)];
            for(int i=0;i<b.legs.Length;i++){
                var a=new TrailLeg{id=r.ReadInt64(),width=Field(2.5f,7.7f),keys=Read(2,52)};
                if(i>0&&D(b.legs[i-1].keys[^1],a.keys[0])>.002f)throw new InvalidDataException("Broken leg connection.");
                float w=float.MaxValue,e=float.MinValue,s=w,n=e;
                foreach(var p in a.keys){w=Min(w,p.x);e=Max(e,p.x);s=Min(s,p.y);n=Max(n,p.y);}
                a.bounds=new(w-9,s-9,e-w+18,n-s+18);b.legs[i]=a;
            }
            if(b.legs[0].id!=65655729||b.legs[^1].id!=111734652||D(b.legs[0].keys[0],new V(879.45f,1022.50f))>.015f||
                D(b.legs[^1].keys[^1],new V(2611.95f,1254.49f))>.015f)
                throw new InvalidDataException("Expected real S2 and Horní Vršava IV joins.");
            b.runout=Read(15,25);
            b.closed=new V[Count(0,44)][];
            for(int i=0;i<b.closed.Length;i++)b.closed[i]=Read(3,256);
            b.tiles=new TrailTile[Count(36,192)];
            int triangleCount=0,crownCount=0,homeCount=0;
            for(int i=0;i<b.tiles.Length;i++){
                var tile=new TrailTile{x=Count(640,2816),z=Count(768,1792)};
                if(tile.x%TrailCell!=0||tile.z%TrailCell!=0||!b.chart.TryAdd((tile.x,tile.z),tile))
                    throw new InvalidDataException("Duplicate or misaligned trail tile.");
                tile.ink=r.ReadBytes(TrailCell*TrailCell);
                if(tile.ink.Length!=TrailCell*TrailCell)throw new EndOfStreamException();
                tile.ground=new V[8][];
                for(int k=0;k<8;k++){
                    var mesh=Read(0,21000);
                    if(mesh.Length%3!=0)throw new InvalidDataException("Incomplete ground triangle.");
                    foreach(var p in mesh)
                        if(p.x<tile.x-.012f||p.x>tile.x+TrailCell+.012f||p.y<tile.z-.012f||p.y>tile.z+TrailCell+.012f)
                            throw new InvalidDataException("Ground vertex outside its cull cell.");
                    tile.ground[k]=mesh;triangleCount+=mesh.Length/3;
                }
                tile.trees=new TrailTree[Count(0,144)];
                for(int k=0;k<tile.trees.Length;k++)
                    tile.trees[k]=new TrailTree{p=Point(),height=Field(3.6f,16.4f),kind=Count(0,2),
                                               seed=Field(0,1),hit=Count(0,1)==1};
                crownCount+=tile.trees.Length;
                tile.homes=new TrailHouse[Count(0,32)];
                for(int k=0;k<tile.homes.Length;k++)
                    tile.homes[k]=new TrailHouse{id=r.ReadInt64(),kind=Count(0,2),top=Field(10,166),levels=Count(1,15),
                                                 ring=Read(3,260),facets=Read(3,768)};
                homeCount+=tile.homes.Length;
                b.tiles[i]=tile;
            }
            if(triangleCount>125000||crownCount>4300||homeCount>730||r.BaseStream.Position!=r.BaseStream.Length)
                throw new InvalidDataException($"Trail resource exceeds budgets ({triangleCount}/{crownCount}/{homeCount}) or has trailing data.");
            vrsava=b;
            if(TrailFlag("-vrsavaProof"))Debug.Log($"VRŠAVA survey {b.tiles.Length} chunks, {triangleCount} ground triangles, {crownCount} trees, {homeCount} silhouettes");
        }catch(Exception e)when(e is IOException||e is InvalidDataException){Debug.LogWarning($"VRŠAVA: {e.Message} Existing map kept.");}
        finally{Resources.UnloadAsset(source);}
    }

    void ExtendVrsavaRunout(List<V> route){
        if(vrsava==null)return;
        // The last old point is replaced by the lane fillet, not reused
        // as a stop at the crossing or as a shortcut over the median.
        route.RemoveAt(route.Count-1);
        route.AddRange(vrsava.runout);
    }

    static bool ForestGrade(float x,float z,out float h){
        h=0;
        var b=vrsava;
        if(b==null||x<b.x0||x>=b.x1||z<b.z0||z>=b.z1)return false;
        // These are the exact old survey footprints, not their walk limits.
        // Never let tiles outside the new stage change bridge/centre grades.
        if(x<=668&&z<=1412 || x<=808&&z>=780&&z<=1196 ||
           x<=1072&&x>=808&&z>=864&&z<=1168)return false;
        float u=(x-b.x0)*.25f,v=(z-b.z0)*.25f;
        int i=(int)u,j=(int)v,k=j*b.w+i;
        u-=i;v-=j;
        float a=b.grade[k+1],c=b.grade[k+b.w];
        h=u+v<=1?b.grade[k]*(1-u-v)+a*u+c*v:
            b.grade[k+b.w+1]*(u+v-1)+a*(1-v)+c*(1-u);
        return true;
    }

    static float TrailEdge(V p){
        var b=vrsava;
        if(b==null||p.x<872||p.x>2622||p.y<1008||p.y>1570)return -999;
        float edge=-999;
        foreach(var leg in b.legs){
            if(!leg.bounds.Contains(p))continue;
            for(int i=1;i<leg.keys.Length;i++){
                V a=leg.keys[i-1],d=leg.keys[i]-a;
                float dd=d.sqrMagnitude;
                if(dd<.000001f)continue;
                V q=p-a;
                edge=Max(edge,leg.width-(q-d*Clamp01(V.Dot(q,d)/dd)).magnitude);
            }
        }
        if(edge<0)return edge;
        foreach(var polygon in b.closed)if(Touches(p,.36f,polygon))return -1;
        return edge;
    }
    static int TrailInk(V p){
        var b=vrsava;
        if(b==null||p.x<b.x0-64||p.x>=b.x1+64||p.y<b.z0-64||p.y>=b.z1+64)return 0;
        int u=FloorToInt(p.x),v=FloorToInt(p.y);
        int x=(u/TrailCell)*TrailCell,z=(v/TrailCell)*TrailCell;
        return b.chart.TryGetValue((x,z),out var tile)?tile.ink[(v-z)*TrailCell+u-x]:0;
    }
    static bool OnVrsavaTrail(V p)=>BaseZoneEdge(p)<-.09f&&TrailEdge(p)>=0;
    static string TrailPlace(V p)=>p.x>2585?"Horní Vršava IV":
        p.x>=1981?"Les mezi Podlesím a Vršavou":
        p.x>=1922?"Podlesí · Pohádkový les":
        p.x>1400?"Centrální park · Jižní Svahy":
        p.x>1065?"Ke Středové · pěší trasa":"Okružní · pěší pokračování";
}
