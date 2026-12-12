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
    List<(Vector3 a,Vector3 b,Vector3 c)> vistaTestFaces;

    bool VistaGapInCamera(){
        if(vistaTestFaces==null)return false;
        // Exact player camera used for 05b, not an approximation or an
        // intersection against the unrendered height array.
        Ray ray=cam.ViewportPointToRay(new Vector3(.59f,.85f,0));
        foreach(var f in vistaTestFaces){
            Vector3 a=f.b-f.a,b=f.c-f.a,h=Vector3.Cross(ray.direction,b);
            float det=Vector3.Dot(a,h);
            if(det<.00001f)continue; // top-facing triangles only
            Vector3 s=ray.origin-f.a,q=Vector3.Cross(s,a);
            float u=Vector3.Dot(s,h)/det,v=Vector3.Dot(ray.direction,q)/det;
            float t=Vector3.Dot(b,q)/det;
            if(u<0||v<0||u+v>1||t<=0||t>TerraceClip)continue;
            var p=ray.GetPoint(t);
            Debug.Log($"TOWER south viewport (0.59, 0.85) intersects fill at {p}, t={t:F1} m");
            return p.x>-144&&p.x<60&&p.z>-176&&p.z< -40;
        }
        Debug.LogError($"TOWER missing terrain at south viewport; camera={cam.transform.position}, ray={ray.direction}");
        return false;
    }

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
        public int x,z,w,h,step;
        public float[] elevation;
        public byte[] landCover;
        public bool Contains(V p)=>p.x>=x&&p.y>=z&&p.x<=x+step*(w-1)&&p.y<=z+step*(h-1);
        public float At(V p){
            float s=(p.x-x)/step,t=(p.y-z)/step;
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
            if(f.ReadUInt32()!=0x3256545a || f.ReadByte()!=3)throw new InvalidDataException("Expected 3 ZTV2 tiles");
            for(int i=0;i<3;i++){
                int x=f.ReadInt16(),z=f.ReadInt16(),r=f.ReadInt16(),b=f.ReadInt16(),step=f.ReadByte();
                if(x>=r||z>=b||r-x>800||b-z>1100||step!=(i==2?4:8)||(r-x)%step!=0||(b-z)%step!=0)
                    throw new InvalidDataException("Invalid vista bounds");
                if(i==2&&(x!=-144||z!=-176||r!=60||b!=-40))
                    throw new InvalidDataException("Vista overlap with authored streets");
                int w=(r-x)/step+1,h=(b-z)/step+1;
                var tile=new VistaTile{x=x,z=z,w=w,h=h,step=step,elevation=new float[w*h]};
                for(int j=0;j<w*h;j++)tile.elevation[j]=f.ReadInt16()*.01f;
                tile.landCover=f.ReadBytes((w-1)*(h-1));
                if(tile.landCover.Length!=(w-1)*(h-1) || System.Array.Exists(tile.landCover,n=>n>=vistaCover.Length))
                    throw new InvalidDataException("Invalid vista land cover");
                tiles.Add(tile);
            }
            int count=f.ReadUInt16();
            if(count>172)throw new InvalidDataException("Vista building budget");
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
        var gap=tiles[2];
        float Stitch(float x,float z){
            V p=new(x,z);
            return (gap.Contains(p)?gap.At(p):Grade(x,z))+.1f;
        }
        foreach(var tile in tiles){
            Vector3 On(int x,int z)=>new(tile.x+tile.step*x,tile.elevation[x+z*tile.w]+.1f,tile.z+tile.step*z);
            // Join 8 m outer strips to the original 4 m terrain and the
            // new 4 m inner fill. Place the midpoint in the SAME geometry
            // so the rear strip does not leave T-junction cracks.
            bool west=tile==tiles[0],south=tile==tiles[1];
            for(int z=0;z<tile.h-1;z++)
            for(int x=0;x<tile.w-1;x++){
                var a=On(x,z);var b=On(x,z+1);var c=On(x+1,z);var d=On(x+1,z+1);
                var mesh=Chunk(new(a.x,a.z));
                int cover=vistaCover[tile.landCover[x+z*(tile.w-1)]];
                // T joints meet at the existing terrain's exact edge grade.
                if(west&&x==tile.w-2&&c.z>=-176){
                    var e=new Vector3(c.x,Stitch(c.x,c.z+4),c.z+4);
                    mesh.Triangle(a,b,c,cover,Grass);
                    mesh.Triangle(b,d,e,cover,Grass);mesh.Triangle(b,e,c,cover,Grass);
                }else if(south&&z==tile.h-2){
                    var e=new Vector3(b.x+4,Stitch(b.x+4,b.z),b.z);
                    mesh.Triangle(a,b,e,cover,Grass);mesh.Triangle(a,e,c,cover,Grass);
                    mesh.Triangle(e,d,c,cover,Grass);
                }else{
                    mesh.Triangle(a,b,c,cover,Grass);
                    mesh.Triangle(b,d,c,cover,Grass);
                    if(tile==gap&&towerCheck){
                        vistaTestFaces??=new();
                        vistaTestFaces.Add((a,b,c));vistaTestFaces.Add((b,d,c));
                    }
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
