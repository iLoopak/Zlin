using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    // Lookdev only. No path, zone, grade, camera obstruction or physical
    // tree authority lives here. The original far atlas stays untouched.
    const string FloraOriginalFlag="-vrsavaFloraOriginal";
    const float FloraNear=26,FloraFar=33;
    const int FloraTrail=111734652;
    WoodlandFlora[] woodlandFlora;
    Material floraFinish;

    sealed class FloraMesh {
        public Vector3[] vertices,normals;
        public Color32[] color;
        public V[] uv;
        public int[] indices;
        public Mesh Upload(string label){
            var mesh=new Mesh{name=label};
            mesh.vertices=vertices;mesh.normals=normals;mesh.colors32=color;
            mesh.uv=uv;mesh.triangles=indices;
            mesh.RecalculateBounds();
            var padded=mesh.bounds;padded.Expand(.24f);mesh.bounds=padded; // shared leaf wind
            mesh.UploadMeshData(true);
            return mesh;
        }
    }

    sealed class WoodlandFlora {
        public TrailTile tile;
        public TrailTree stock;
        public FloraMesh close,mid;
        public Mesh closeMesh,midMesh;
        public MeshFilter view;
        public bool near;
    }

    static bool FloraRequested()=>Array.IndexOf(Environment.GetCommandLineArgs(),FloraOriginalFlag)<0;
    void LoadWoodlandFlora(){
        if(!FloraRequested()||vrsava==null)return;
        var shader=Resources.Load<Shader>("ParkCanopy");
        var leaves=Resources.Load<Texture2D>("VrsavaFloraLeaves");
        var bark=Resources.Load<Texture2D>("VrsavaFloraBark");
        var blob=Resources.Load<TextAsset>("VrsavaFlora");
        if(!blob)return;
        try{
            if(!shader||!shader.isSupported||!leaves||!bark)
                throw new InvalidDataException("Shared park cutout material is unavailable.");
            WoodlandFlora[] candidate;
            using(var zip=new GZipStream(new MemoryStream(blob.bytes,false),CompressionMode.Decompress))
            using(var read=new BinaryReader(zip))candidate=ReadWoodlandFlora(read);
            // Both stock sockets and all four levels must validate before
            // any legacy tree may be omitted from its near mesh.
            floraFinish=new Material(shader){name="Vršava • study cutout"};
            floraFinish.SetTexture("_LeafAtlas",leaves);floraFinish.SetTexture("_BarkMap",bark);
            woodlandFlora=candidate;
            if(TrailFlag("-vrsavaProof"))Debug.Log($"VRŠAVA FLORA ready: two F1 visual sockets, near {candidate[0].close.indices.Length/3+candidate[1].close.indices.Length/3} / mid {candidate[0].mid.indices.Length/3+candidate[1].mid.indices.Length/3} triangles.");
        }catch(Exception e)when(e is IOException||e is InvalidDataException){
            Debug.LogWarning($"VRŠAVA FLORA {e.Message} Existing trees kept.");
        }finally{Resources.UnloadAsset(blob);}
    }

    static WoodlandFlora[] ReadWoodlandFlora(BinaryReader read){
        if(!Array.Exists(vrsava.legs,leg=>leg.id==FloraTrail&&Abs(leg.width-7.6f)<.0001f)||
           read.ReadInt32()!=0x3130575a||read.ReadByte()!=2)
            throw new InvalidDataException("Expected ZW01 on the F1 foot-only woodland leg.");
        var result=new WoodlandFlora[2];
        for(int i=0;i<2;i++){
            int u=read.ReadInt32(),v=read.ReadInt32();
            if(u!=2112||v!=(i==0?1536:1472)||!vrsava.chart.TryGetValue((u,v),out var tile))
                throw new InvalidDataException("Art cell is outside the trial.");
            var socket=new V(read.ReadSingle(),read.ReadSingle());
            float height=read.ReadSingle();
            int kind=read.ReadInt32();
            float seed=read.ReadSingle();
            int hit=read.ReadInt32();
            float ground=read.ReadSingle();
            // The plane and socket must still belong to the same packed
            // survey rather than look vaguely close on a changed map.
            var stock=Array.FindAll(tile.trees,t=>t.p.Equals(socket)&&t.height==height&&t.kind==kind&&t.seed==seed);
            if(hit!=0||stock.Length!=1||stock[0].hit||TrailInk(socket)!=27||TrailEdge(socket)>=-5||
               !ForestGrade(socket.x,socket.y,out float actual)||!(Abs(actual-ground)<.004f))
                throw new InvalidDataException("Original socket or grade changed.");
            Vector3 at=P(socket,actual+.10f); // TrailFacet uses Ground(p) with a 10 cm render lift.
            result[i]=new WoodlandFlora{tile=tile,stock=stock[0],
                close=ReadFloraMesh(read,at,5500),mid=ReadFloraMesh(read,at,2300)};
        }
        if(read.BaseStream.ReadByte()!=-1)throw new InvalidDataException("Extra woodland data.");
        return result;
    }

    static FloraMesh ReadFloraMesh(BinaryReader r,Vector3 at,int limit){
        int n=r.ReadInt32(),count=r.ReadInt32();
        if(n<3||n>8100||count<3||count%3!=0||count/3>limit)
            throw new InvalidDataException("Art LOD exceeds its local budget.");
        var baked=new FloraMesh{vertices=new Vector3[n],normals=new Vector3[n],uv=new V[n],color=new Color32[n],indices=new int[count]};
        for(int i=0;i<n;i++){
            var p=new Vector3(r.ReadInt16()/512f,r.ReadInt16()/512f,r.ReadInt16()/512f);
            var normal=new Vector3(r.ReadSByte()/127f,r.ReadSByte()/127f,r.ReadSByte()/127f);
            if(Abs(p.x)>19||Abs(p.z)>19||p.y<-.72f||p.y>13.4f||normal.sqrMagnitude<.96f||normal.sqrMagnitude>1.04f)
                throw new InvalidDataException("Art vertex outside the authored envelope.");
            baked.vertices[i]=at+p;baked.normals[i]=normal.normalized;
            baked.uv[i]=new(r.ReadUInt16()/65535f,r.ReadUInt16()/65535f);
            baked.color[i]=new(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
        }
        for(int i=0;i<count;i+=3){
            int a=r.ReadUInt16(),b=r.ReadUInt16(),c=r.ReadUInt16();
            if(a>=n||b>=n||c>=n||a==b||b==c||c==a||
               (baked.color[a].a!=0)!=(baked.color[b].a!=0)||(baked.color[a].a!=0)!=(baked.color[c].a!=0))
                throw new InvalidDataException("Invalid woodland triangle or mixed alpha mode.");
            baked.indices[i]=a;baked.indices[i+1]=b;baked.indices[i+2]=c;
        }
        return baked;
    }

    WoodlandFlora FloraCell(TrailTile tile){
        if(woodlandFlora!=null)foreach(var p in woodlandFlora)if(p.tile==tile)return p;
        return null;
    }
    static bool FloraMode(bool wasNear,float squaredDistance)=>wasNear?squaredDistance<FloraFar*FloraFar:
        squaredDistance<=FloraNear*FloraNear;

    WoodlandFlora MountFloraNear(TrailTile tile){
        var patch=FloraCell(tile);
        if(patch==null)return null;
        if(patch.view)return patch;
        var at=new V(cam.transform.position.x,cam.transform.position.z);
        patch.closeMesh=patch.close.Upload("Vršava • detail korun");
        patch.midMesh=patch.mid.Upload("Vršava • střední koruny");
        var obj=new GameObject("Vršava • zkušební vegetace");
        obj.transform.SetParent(tile.art,false);
        patch.view=obj.AddComponent<MeshFilter>();
        obj.AddComponent<MeshRenderer>().sharedMaterial=floraFinish;
        patch.near=FloraMode(false,(at-patch.stock.p).sqrMagnitude);
        patch.view.sharedMesh=patch.near?patch.closeMesh:patch.midMesh;
        return patch;
    }

    void UpdateFloraLods(){
        if(woodlandFlora==null)return;
        var at=new V(cam.transform.position.x,cam.transform.position.z);
        foreach(var patch in woodlandFlora){
            if(!patch.view)continue;
            bool next=FloraMode(patch.near,(at-patch.stock.p).sqrMagnitude);
            if(next==patch.near)continue;
            patch.near=next;
            patch.view.sharedMesh=next?patch.closeMesh:patch.midMesh;
        }
    }

    void RetireFlora(WoodlandFlora patch){
        if(patch==null)return;
        if(patch.view){
            patch.view.gameObject.SetActive(false);
            Destroy(patch.view.gameObject);
        }
        if(patch.closeMesh)Destroy(patch.closeMesh);
        if(patch.midMesh)Destroy(patch.midMesh);
        patch.view=null;patch.closeMesh=null;patch.midMesh=null;
    }

    void DisposeWoodlandFlora(){
        if(woodlandFlora!=null)foreach(var patch in woodlandFlora)RetireFlora(patch);
        woodlandFlora=null;
        if(floraFinish)Destroy(floraFinish);
        floraFinish=null;
    }
}
