using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    static bool CastleCanopyRequested()=>Array.IndexOf(Environment.GetCommandLineArgs(),"-castleTreeStudy")>=0;
    static readonly V[] castleCanopyRoots={new(489,160),new(499,160),new(499,173),new(510,184),new(518,189),
        new(526,171),new(531,163),new(536,172),new(538,189)};
    readonly List<LODGroup> castleCanopyViews=new();
    sealed class CastleCanopyMesh {
        public readonly Vector3[] points,normals;
        public readonly V[] uv;
        public readonly Color32[] tint;
        public readonly int[] indices;
        public CastleCanopyMesh(int nv,int ni){
            points=new Vector3[nv];normals=new Vector3[nv];uv=new V[nv];tint=new Color32[nv];indices=new int[ni];
        }
        public MeshRenderer Install(Transform parent,Material surface,string label){
            var mesh=new Mesh{name=label};
            mesh.vertices=points;mesh.normals=normals;mesh.colors32=tint;mesh.uv=uv;mesh.triangles=indices;
            mesh.RecalculateBounds();
            var padded=mesh.bounds;
            padded.Expand(.18f);mesh.bounds=padded; // Same wind margin as ParkGrove.
            mesh.UploadMeshData(true);
            var view=new GameObject(label);view.transform.SetParent(parent,false);
            view.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=view.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=surface;
            return renderer;
        }
    }

    // Only the two pre-approved Centre cells. Parsing happens before any
    // renderer exists; a partial resource can never erase the stock tree.
    HashSet<V> InstallCastleCanopy(V[] surveyed){
        if(!CastleCanopyRequested())return null;
        var blob=Resources.Load<TextAsset>("CastleCanopy");
        try{
            var shader=Resources.Load<Shader>("ParkCanopy");
            var leaves=Resources.Load<Texture2D>("ParkLeaves");
            var bark=Resources.Load<Texture2D>("ParkBark");
            if(!shader||!shader.isSupported||!leaves||!bark||!blob)throw new InvalidDataException("Shared park material or pilot asset unavailable.");
            var asset=blob.bytes;
            if(asset.Length>1000000)throw new InvalidDataException("The private pilot exceeds its asset budget.");
            var roots=new HashSet<V>();
            var survey=new HashSet<V>(surveyed);
            var exact=new HashSet<V>(castleCanopyRoots);
            var cells=new HashSet<(int,int)>();
            var groups=new List<(int x,int z,CastleCanopyMesh near,CastleCanopyMesh mid)>();
            int high=0,medium=0,highVerts=0,midVerts=0;
            using(var zip=new GZipStream(new MemoryStream(asset,false),CompressionMode.Decompress))
            using(var r=new BinaryReader(zip)){
                if(r.ReadInt32()!=0x31304b5a||r.ReadInt32()!=castleCanopyRoots.Length)
                    throw new InvalidDataException("Wrong pilot header/root count.");
                for(int i=0;i<castleCanopyRoots.Length;i++){
                    var p=new V(r.ReadSingle(),r.ReadSingle());
                    if(!exact.Contains(p)||!survey.Contains(p)||!roots.Add(p))
                        throw new InvalidDataException("A pilot root is not the unchanged Centre root.");
                }
                if(r.ReadInt32()!=2)throw new InvalidDataException("Expected two catalogue cells.");
                CastleCanopyMesh Read(int vMax,int triMax){
                    int nv=r.ReadInt32(),ni=r.ReadInt32();
                    if(nv<3||nv>vMax||ni<3||ni%3!=0||ni/3>triMax)
                        throw new InvalidDataException("Outside per-mesh LOD budget.");
                    var m=new CastleCanopyMesh(nv,ni);
                    for(int i=0;i<nv;i++){
                        float x=r.ReadInt16()/512f,y=r.ReadInt16()/512f,z=r.ReadInt16()/512f;
                        var n=new Vector3(r.ReadSByte()/127f,r.ReadSByte()/127f,r.ReadSByte()/127f);
                        if(Mathf.Abs(x)>23||y< -9.5f||y>6f||Mathf.Abs(z)>23||n.sqrMagnitude<.96f||n.sqrMagnitude>1.04f)
                            throw new InvalidDataException("Outside site envelope or malformed normal.");
                        m.points[i]=new Vector3(x,y,z);m.normals[i]=n.normalized;
                        m.uv[i]=new V(r.ReadUInt16()/65535f,r.ReadUInt16()/65535f);
                        m.tint[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                    }
                    for(int f=0;f<ni;f+=3){
                        int a=r.ReadUInt16(),b=r.ReadUInt16(),c=r.ReadUInt16();
                        if(a>=nv||b>=nv||c>=nv||a==b||b==c||a==c)throw new InvalidDataException("Invalid mesh triangle.");
                        m.indices[f]=a;m.indices[f+1]=b;m.indices[f+2]=c;
                    }
                    return m;
                }
                for(int i=0;i<2;i++){
                    int x=r.ReadInt32(),z=r.ReadInt32();
                    if(x<15||x>16||z!=5||!cells.Add((x,z)))throw new InvalidDataException("Unexpected tree cell.");
                    var near=Read(35500,28300);
                    var mid=Read(13700,10500);
                    high+=near.indices.Length/3;medium+=mid.indices.Length/3;
                    highVerts+=near.points.Length;midVerts+=mid.points.Length;
                    groups.Add((x,z,near,mid));
                }
                if(zip.ReadByte()!=-1||high>43500||medium>14500||highVerts>52500||midVerts>19000)
                    throw new InvalidDataException("Global tree budget/trailing data.");
            }
            var material=new Material(shader){name="Sad Svobody • unchanged park canopy material"};
            material.SetTexture("_LeafAtlas",leaves);material.SetTexture("_BarkMap",bark);
            foreach(var group in groups){
                var root=new GameObject($"Sad Svobody • koruny {group.x}/{group.z}");
                root.transform.position=new Vector3(32*group.x+16,0,32*group.z+16);
                var lod=root.AddComponent<LODGroup>();
                var near=group.near.Install(root.transform,material,root.name+" Near");
                var mid=group.mid.Install(root.transform,material,root.name+" Mid");
                lod.fadeMode=LODFadeMode.None; // One active renderer per cell, including shadows.
                lod.SetLODs(new[]{new LOD(.39f,new Renderer[]{near}),new LOD(0,new Renderer[]{mid})});
                lod.RecalculateBounds();lod.size=13.7f;
                castleCanopyViews.Add(lod);
            }
            Debug.Log($"CASTLE CANOPY {roots.Count} existing roots / {groups.Count} cells; near {high}tris/{highVerts}v, mid {medium}tris/{midVerts}v.");
            return roots;
        }catch(Exception e)when(e is IOException||e is InvalidDataException){
            Debug.LogWarning($"CASTLE CANOPY {e.Message} Existing tree art retained.");
            return null;
        }finally{
            if(blob)Resources.UnloadAsset(blob);
        }
    }
}
