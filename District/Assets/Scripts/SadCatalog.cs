using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    static bool SadCatalogRequested()=>!CastleCanopyRequested()&&
        Array.IndexOf(Environment.GetCommandLineArgs(),"-sadCatalog")>=0;

    static readonly V[] sadCatalogAnchors={new(499,173),new(510,184),new(518,189)};
    readonly List<LODGroup> sadCatalogViews=new();

    // Three old trunk sockets and five small companion plants are an art-only
    // slice. Neither the Vršava installation script nor the original Castle
    // artwork is modified. Only swap the old renderers after validation.
    HashSet<V> InstallSadCatalog(V[] surveyed,HashSet<V> existing,byte[] centre){
        if(!SadCatalogRequested())return null;
        var blob=Resources.Load<TextAsset>("SadCatalog");
        try{
            var shader=Resources.Load<Shader>("ParkCanopy");
            // These are byte-identical copies of the shared catalogue maps
            // already imported for Vršava. No additional texture allocation.
            var bark=Resources.Load<Texture2D>("VrsavaFloraBark");
            var leaves=Resources.Load<Texture2D>("VrsavaFloraLeaves");
            if(!blob||!shader||!shader.isSupported||!bark||!leaves)
                throw new InvalidDataException("Catalogue resource or shared material missing.");
            var bytes=blob.bytes;
            if(bytes.Length<36||bytes.Length>340000)
                throw new InvalidDataException("Park catalogue outside archive budget.");
            var roots=new HashSet<V>();
            var known=new HashSet<V>(surveyed);
            var groups=new List<(V p,float floor,FloraMesh near,FloraMesh mid)>();
            int high=0,medium=0;
            using(var zip=new GZipStream(new MemoryStream(bytes,false),CompressionMode.Decompress))
            using(var read=new BinaryReader(zip)){
                if(read.ReadUInt32()!=0x3143535a)throw new InvalidDataException("Expected ZSC1.");
                using var sha=SHA256.Create();
                if(!read.ReadBytes(32).SequenceEqual(sha.ComputeHash(centre)))
                    throw new InvalidDataException("Centre survey or path edges changed; re-audit the placement.");
                if(read.ReadByte()!=sadCatalogAnchors.Length)
                    throw new InvalidDataException("Expected three catalogue sockets.");
                foreach(var exact in sadCatalogAnchors){
                    var p=new V(read.ReadSingle(),read.ReadSingle());
                    float h=read.ReadSingle();
                    if(!p.Equals(exact)||!known.Contains(p)||!roots.Add(p)||(existing!=null&&existing.Contains(p)))
                        throw new InvalidDataException("The selected trunk no longer matches Centre.");
                    float actual=Grade(p.x,p.y);
                    if(!(Mathf.Abs(h-actual)<.004f))
                        throw new InvalidDataException("The selected grade no longer matches Centre.");
                    // Same quantized vertex format and static cutout shader as
                    // the F1 authoring pipeline, but no trail or F1 mutations.
                    var near=ReadFloraMesh(read,Vector3.zero,4350);
                    var mid=ReadFloraMesh(read,Vector3.zero,2100);
                    high+=near.indices.Length/3;medium+=mid.indices.Length/3;
                    groups.Add((p,actual,near,mid));
                }
                if(zip.ReadByte()!=-1||high>12600||medium>6100)
                    throw new InvalidDataException("LOD budget or trailing vertices.");
            }
            var material=new Material(shader){name="Sad Svobody • místní lípy a podrost"};
            material.SetTexture("_LeafAtlas",leaves);material.SetTexture("_BarkMap",bark);
            foreach(var group in groups){
                var root=new GameObject("Sad Svobody • katalogová lípa").transform;
                root.position=P(group.p,group.floor+.10f);
                MeshRenderer Finish(FloraMesh data,string label){
                    var g=new GameObject(label);g.transform.SetParent(root,false);
                    g.AddComponent<MeshFilter>().sharedMesh=data.Upload(label);
                    var renderer=g.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
                    return renderer;
                }
                var lod=root.gameObject.AddComponent<LODGroup>();
                var near=Finish(group.near,"Lípa/podrost • detail");
                var mid=Finish(group.mid,"Lípa/podrost • silueta");
                lod.fadeMode=LODFadeMode.None;
                lod.SetLODs(new[]{new LOD(.39f,new Renderer[]{near}),new LOD(0,new Renderer[]{mid})});
                lod.RecalculateBounds();
                sadCatalogViews.Add(lod);
            }
            Debug.Log($"SAD CATALOG: {roots.Count} existing trunks, shared maps; near {high} / mid {medium} triangles, three active renderers maximum.");
            return roots;
        }catch(Exception e)when(e is IOException||e is InvalidDataException){
            Debug.LogWarning("SAD CATALOG: "+e.Message+" Existing trees kept.");
            return null;
        }finally{if(blob)Resources.UnloadAsset(blob);}
    }
}
