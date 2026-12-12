using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly int[] vistaCover={0x788062,0x6a755a,0x87907a,0x777c79,0x798475,0x5f7882};
    static readonly int[] vistaWalls={0xb4a58c,0xa9a097,0xaa9b89},vistaRoof={0x746258,0x78797c,0x845d4a};
    GameObject vistaRoot;
    Material vistaFinish;
    float vistaStreetClip;
    bool vistaOn,vistaAttempt;
    const float TerraceClip=440;

    void TowerVista(){
        // Only the occupied roof level uses the longer view. The extra LOD
        // never affects street culling, the elevator, rain, or simulation.
        bool want=TowerSky;
        if(!vistaAttempt && want){
            vistaAttempt=true;
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-vistaBaseline")<0)
                BuildTowerVista();
        }
        want=want&&vistaRoot;
        if(want!=vistaOn){
            if(want){vistaStreetClip=cam.farClipPlane;cam.farClipPlane=TerraceClip;}
            else cam.farClipPlane=vistaStreetClip;
            vistaRoot.SetActive(want);
            vistaOn=want;
        }
        if(vistaOn)vistaFinish.SetColor("_VistaSky",cam.backgroundColor);
    }

    sealed class VistaTile {
        public int x,z,w,h;
        public float[] elevation;
        public byte[] landCover;
        public bool Contains(V p)=>p.x>=x&&p.y>=z&&p.x<=x+8*(w-1)&&p.y<=z+8*(h-1);
        public float At(V p){
            float s=(p.x-x)*.125f,t=(p.y-z)*.125f;
            int ix=Min(w-2,(int)s),iz=Min(h-2,(int)t),i=ix+iz*w;
            float a=elevation[i],b=elevation[i+1],c=elevation[i+w],d=elevation[i+w+1];
            s-=ix;t-=iz;
            return s+t<=1?a*(1-s-t)+b*s+c*t:d*(s+t-1)+b*(1-t)+c*(1-s);
        }
    }

    void BuildTowerVista(){
        var asset=Resources.Load<TextAsset>("TowerVista");
        var shader=Resources.Load<Shader>("TowerVistaLook");
        if(!asset||!shader)return;
        var tiles=new List<VistaTile>();
        var houses=new List<(V[] ring,float rise,int shade)>();
        try{
            using var f=new BinaryReader(new MemoryStream(asset.bytes,false));
            if(f.ReadUInt32()!=0x3156545a || f.ReadByte()!=2)throw new InvalidDataException("Expected 2 ZTV1 tiles");
            for(int i=0;i<2;i++){
                int x=f.ReadInt16(),z=f.ReadInt16(),r=f.ReadInt16(),b=f.ReadInt16();
                if(x>=r||z>=b||r-x>800||b-z>1100||(r-x)%8!=0||(b-z)%8!=0)
                    throw new InvalidDataException("Invalid vista bounds");
                int w=(r-x)/8+1,h=(b-z)/8+1;
                var tile=new VistaTile{x=x,z=z,w=w,h=h,elevation=new float[w*h]};
                for(int j=0;j<w*h;j++)tile.elevation[j]=f.ReadInt16()*.01f;
                tile.landCover=f.ReadBytes((w-1)*(h-1));
                if(tile.landCover.Length!=(w-1)*(h-1) || System.Array.Exists(tile.landCover,n=>n>=vistaCover.Length))
                    throw new InvalidDataException("Invalid vista land cover");
                tiles.Add(tile);
            }
            int count=f.ReadUInt16();
            if(count>164)throw new InvalidDataException("Vista building budget");
            for(int i=0;i<count;i++){
                int n=f.ReadByte();float height=f.ReadUInt16()*.01f;int shade=f.ReadByte();
                if(n<3||shade>2||height<2.1f||height>18)throw new InvalidDataException("Invalid vista shell");
                var ring=new V[n];
                for(int j=0;j<n;j++){
                    var p=new V(f.ReadSingle(),f.ReadSingle());
                    if(!tiles.Exists(t=>t.Contains(p)))throw new InvalidDataException("Shell outside vista");
                    ring[j]=p;
                }
                houses.Add((ring,height,shade));
            }
            if(f.BaseStream.Position!=f.BaseStream.Length)throw new InvalidDataException("Extra vista data");
        }catch(System.Exception e) when (e is IOException || e is InvalidDataException){Debug.LogWarning($"TowerVista: {e.Message}");return;}
        finally{Resources.UnloadAsset(asset);}

        vistaRoot=new GameObject("Zlín · pohled z terasy");
        vistaFinish=new Material(shader);
        var meshes=new Dictionary<(int x,int z),Forms>();
        Forms Chunk(V p){
            var key=(FloorToInt(p.x/96),FloorToInt(p.y/96));
            if(!meshes.TryGetValue(key,out var b))meshes[key]=b=new Forms();
            return b;
        }
        foreach(var tile in tiles){
            Vector3 On(int x,int z)=>new(tile.x+8*x,tile.elevation[x+z*tile.w]+.1f,tile.z+8*z);
            // Retain every original four-metre edge vertex at joins. All
            // interior vista cells use the cheaper eight-metre mesh.
            bool streetWest=tile.x==-144;
            for(int z=0;z<tile.h-1;z++)
            for(int x=0;x<tile.w-1;x++){
                var a=On(x,z);var b=On(x,z+1);var c=On(x+1,z);var d=On(x+1,z+1);
                var mesh=Chunk(new(a.x,a.z));
                int cover=vistaCover[tile.landCover[x+z*(tile.w-1)]];
                // T joints meet at the existing terrain's exact edge grade.
                if(!streetWest&&x==tile.w-2&&c.z>=-176){
                    var e=new Vector3(c.x,Grade(c.x,c.z+4)+.1f,c.z+4);
                    mesh.Triangle(a,b,c,cover,Grass);
                    mesh.Triangle(b,d,e,cover,Grass);mesh.Triangle(b,e,c,cover,Grass);
                }else if(streetWest&&z==tile.h-2){
                    var e=new Vector3(b.x+4,Grade(b.x+4,b.z)+.1f,b.z);
                    mesh.Triangle(a,b,e,cover,Grass);mesh.Triangle(a,e,c,cover,Grass);
                    mesh.Triangle(e,d,c,cover,Grass);
                }else{
                    mesh.Triangle(a,b,c,cover,Grass);
                    mesh.Triangle(b,d,c,cover,Grass);
                }
            }
        }
        foreach(var h in houses){
            var r=h.ring;
            var mesh=Chunk(r[0]);
            float floor=0;
            foreach(V p in r)floor+=tiles.Find(t=>t.Contains(p)).At(p)/r.Length;
            float top=floor+h.rise;
            for(int i=1;i<r.Length-1;i++)mesh.Triangle(P(r[0],top),P(r[i],top),P(r[i+1],top),vistaRoof[h.shade],Roof);
            V a=r[^1];
            foreach(V b in r){
                mesh.Elevation(P(a,floor-1.6f),P(b,floor-1.6f),top-floor+1.6f,vistaWalls[h.shade],Stone);
                a=b;
            }
        }
        foreach(var pair in meshes){
            var t=pair.Value.Finish($"Výhled {pair.Key.x}:{pair.Key.z}",vistaRoot.transform,false,false);
            t.GetComponent<Renderer>().sharedMaterial=vistaFinish;
        }
        Debug.Log($"TOWER vista loaded {tiles.Count} tiles, {houses.Count} low-detail building outlines, {meshes.Count} mesh groups");
    }
}
