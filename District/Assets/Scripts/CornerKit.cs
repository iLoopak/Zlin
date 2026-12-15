using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Blender exports ZCK1 meshes in the same absolute metre coordinates as Site.bytes.
// The street vertices already follow Grade: draping a second time would bury the curbs.
sealed partial class Forms {
    struct KitVertex {
        public Vector3 point,normal;
        public Color32 ink;
        public Vector2 properties;
    }

    // Reuse the district's upload/material path. Keep small groups of neighbouring
    // details together for frustum culling, not one renderer per sill or one city mesh.
    sealed class KitTile {
        public readonly Forms mesh=new();
        readonly Dictionary<int,int> local=new();
        public void Add(KitVertex[] vertices,int source){
            if(!local.TryGetValue(source,out int index)){
                index=mesh.pos.Count;
                local.Add(source,index);
                var v=vertices[source];
                mesh.pos.Add(v.point);mesh.norm.Add(v.normal);
                mesh.colors.Add(v.ink);mesh.props.Add(v.properties);
            }
            mesh.indices.Add(index);
        }
    }

    // Format: ZCK1, int32 vertex count and index count; little-endian
    // float3 position, float3 normal, byte R,G,B,kind, float glow; int32 indices.
    static Dictionary<(int x,int z),KitTile> ReadKit(byte[] bytes,bool whole=false){
        using var f=new BinaryReader(new MemoryStream(bytes,false));
        if(bytes.Length<12||f.ReadUInt32()!=0x314b435a)
            throw new InvalidDataException("Expected ZCK1");
        int n=f.ReadInt32(),count=f.ReadInt32();
        if(n<3||count<3||count%3!=0||12L+32L*n+4L*count!=bytes.LongLength)
            throw new InvalidDataException("Incorrect mesh length");
        Vector3 Read3()=>new(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
        var vertices=new KitVertex[n];
        for(int i=0;i<n;i++){
            Vector3 p=Read3(),normal=Read3();
            var ink=new Color32(f.ReadByte(),f.ReadByte(),f.ReadByte(),255);
            byte kind=f.ReadByte();float glow=f.ReadSingle();
            // Language-level finite tests also reject NaN without a Unity API dependency.
            if(!(p.sqrMagnitude<1000000f&&normal.sqrMagnitude>.8f&&normal.sqrMagnitude<1.2f
                 &&kind<=18&&glow>=0&&glow<=16))
                throw new InvalidDataException($"Bad vertex {i}");
            vertices[i]=new KitVertex{point=p,normal=normal,ink=ink,properties=new(kind,glow)};
        }
        var tiles=new Dictionary<(int x,int z),KitTile>();
        for(int i=0;i<count;i+=3){
            int a=f.ReadInt32(),b=f.ReadInt32(),c=f.ReadInt32();
            if((uint)a>=(uint)n||(uint)b>=(uint)n||(uint)c>=(uint)n)
                throw new InvalidDataException($"Bad triangle {i/3}");
            Vector3 p=(vertices[a].point+vertices[b].point+vertices[c].point)/3;
            var key=whole?(0,0):(Mathf.FloorToInt(p.x/64),Mathf.FloorToInt(p.z/64));
            if(!tiles.TryGetValue(key,out var tile))tiles.Add(key,tile=new KitTile());
            tile.Add(vertices,a);tile.Add(vertices,b);tile.Add(vertices,c);
        }
        return tiles;
    }

    // A cutaway shelter is one volume with one fading renderer, even across a
    // normal tile boundary. Reuse the same validated format and vertex data.
    public static bool AppendKit(string resource,Forms destination){
        var data=Resources.Load<TextAsset>(resource);
        if(!data)return false;
        try{
            var mesh=ReadKit(data.bytes,true)[(0,0)].mesh;
            int first=destination.pos.Count;
            destination.pos.AddRange(mesh.pos);destination.norm.AddRange(mesh.norm);
            destination.colors.AddRange(mesh.colors);destination.props.AddRange(mesh.props);
            foreach(int i in mesh.indices)destination.indices.Add(first+i);
            return true;
        }catch(InvalidDataException e){
            Debug.LogWarning($"{resource}: {e.Message}; using procedural geometry.");return false;
        }finally{
            Resources.UnloadAsset(data);
        }
    }
    public static bool LoadKit(string resource,bool casts=true,System.Action<Forms> decorate=null){
        var data=Resources.Load<TextAsset>(resource);
        if(!data){Debug.LogWarning($"{resource} missing; using procedural geometry.");return false;}
        try {
            // Do not touch the live scene until the complete stream passes validation.
            var tiles=ReadKit(data.bytes);
            foreach(var pair in tiles){
                var mesh=pair.Value.mesh;
                decorate?.Invoke(mesh);
                mesh.Finish($"{resource} {pair.Key.x}:{pair.Key.z}",null,false,casts);
            }
            return true;
        }catch(InvalidDataException e){
            Debug.LogWarning($"{resource}: {e.Message}; using procedural geometry.");return false;
        }finally{
            Resources.UnloadAsset(data);
        }
    }
}

public partial class District {
    bool atlasKit,districtKit,referenceDistrict;
    void LoadCornerKits(){
        var args=System.Environment.GetCommandLineArgs();
        bool check=System.Array.IndexOf(args,"-streetTest")>=0;
        referenceDistrict=check&&System.Array.IndexOf(args,"-referenceDistrict")>=0;
        PrepareGateOne(referenceDistrict||check&&System.Array.IndexOf(args,"-gateOneBase")>=0,check);
        atlasKit=!referenceDistrict&&Forms.LoadKit("CornerKit");
        districtKit=!referenceDistrict&&Forms.LoadKit("DistrictKit");
        if(check)Debug.Log($"DISTRICT reference={referenceDistrict} Atlas={atlasKit} district={districtKit}");
    }
}
