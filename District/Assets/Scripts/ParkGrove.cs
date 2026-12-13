using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using V=UnityEngine.Vector2;

public partial class District {
    static bool ParkArtFlag(string flag){
        var args=Environment.GetCommandLineArgs();
        return Array.IndexOf(args,"-streetTest")>=0&&Array.IndexOf(args,flag)>=0;
    }

    sealed class ParkCell {
        public readonly Vector3[] points,normals;
        public readonly Vector2[] uv;
        public readonly Color32[] tint;
        public readonly int[] index;
        public readonly int x,z;
        public ParkCell(int u,int v,int nv,int ni){
            x=u;z=v;points=new Vector3[nv];normals=new Vector3[nv];
            uv=new Vector2[nv];tint=new Color32[nv];index=new int[ni];
        }
        public void Finish(Material finish){
            var mesh=new Mesh{name=$"Park Komenského • {x}/{z}"};
            mesh.vertices=points;mesh.normals=normals;mesh.colors32=tint;mesh.uv=uv;
            mesh.triangles=index;mesh.RecalculateBounds();
            var padded=mesh.bounds;padded.Expand(.18f);mesh.bounds=padded; // wind bounds
            mesh.UploadMeshData(true);
            var view=new GameObject(mesh.name);
            view.AddComponent<MeshFilter>().sharedMesh=mesh;
            view.AddComponent<MeshRenderer>().sharedMaterial=finish;
        }
    }

    // Only switch if every sampled survey root still exists and every cell
    // loads. A partial asset never removes an old tree or its old collider.
    HashSet<V> InstallParkGrove(V[] surveyed){
        if(ParkArtFlag("-parkArtBase")){
            Debug.Log("PARK GROVE legacy survey trees");return null;
        }
        var shader=Resources.Load<Shader>("ParkCanopy");
        var leaves=Resources.Load<Texture2D>("ParkLeaves");
        var bark=Resources.Load<Texture2D>("ParkBark");
        var blob=Resources.Load<TextAsset>("ParkGrove");
        if(!shader||!shader.isSupported||!leaves||!bark||!blob){
            Debug.LogWarning("PARK GROVE material incomplete; using legacy survey trees.");return null;
        }
        try {
            var roots=new HashSet<V>();
            var survey=new HashSet<V>(surveyed);
            var tiles=new List<ParkCell>();
            var cells=new HashSet<(int x,int z)>();
            int vertices=0,triangles=0;
            using(var zip=new GZipStream(new MemoryStream(blob.bytes,false),CompressionMode.Decompress))
            using(var r=new BinaryReader(zip)){
                if(r.ReadInt32()!=0x3130475a)throw new InvalidDataException("Expected ZG01.");
                int count=r.ReadInt32();
                if(count<1||count>66)throw new InvalidDataException("Invalid tree count.");
                for(int i=0;i<count;i++){
                    var p=new V(r.ReadSingle(),r.ReadSingle());
                    if(!survey.Contains(p)||!roots.Add(p))throw new InvalidDataException("Survey roots do not match.");
                }
                count=r.ReadInt32();
                if(count<1||count>20)throw new InvalidDataException("Invalid cell count.");
                for(int c=0;c<count;c++){
                    int x=r.ReadInt32(),z=r.ReadInt32(),nv=r.ReadInt32(),ni=r.ReadInt32();
                    if(x<13||x>19||z<1||z>3||!cells.Add((x,z))||nv<3||nv>60000||
                       ni<3||ni%3!=0||ni>120000||vertices+nv>290000||triangles+ni/3>155000)
                        throw new InvalidDataException("Outside local geometry budget.");
                    var mesh=new ParkCell(x,z,nv,ni);tiles.Add(mesh);
                    for(int i=0;i<nv;i++){
                        float px=r.ReadInt16()/512f,py=r.ReadInt16()/512f,pz=r.ReadInt16()/512f;
                        var n=new Vector3(r.ReadSByte()/127f,r.ReadSByte()/127f,r.ReadSByte()/127f);
                        if(Mathf.Abs(px)>23||Mathf.Abs(pz)>23||Mathf.Abs(py)>28||n.sqrMagnitude<.96f||n.sqrMagnitude>1.04f)
                            throw new InvalidDataException("Invalid position or normal.");
                        mesh.points[i]=new(32*x+16+px,py,32*z+16+pz);
                        mesh.normals[i]=n.normalized;
                        mesh.uv[i]=new(r.ReadUInt16()/65535f,r.ReadUInt16()/65535f);
                        mesh.tint[i]=new(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                    }
                    for(int i=0;i<ni;i++){
                        int j=r.ReadUInt16();
                        if(j>=nv)throw new InvalidDataException("Invalid index.");
                        mesh.index[i]=j;
                    }
                    vertices+=nv;triangles+=ni/3;
                }
                if(zip.ReadByte()!=-1)throw new InvalidDataException("Unexpected end of resource.");
            }
            var finish=new Material(shader){name="Park Komenského • foliage and bark"};
            finish.SetTexture("_LeafAtlas",leaves);finish.SetTexture("_BarkMap",bark);
            foreach(var cell in tiles)cell.Finish(finish);
            if(ParkArtFlag("-streetTest"))
                Debug.Log($"PARK GROVE {roots.Count} survey roots, {tiles.Count} cells, {vertices} verts, {triangles} tris");
            return roots;
        }catch(Exception e) when(e is IOException||e is InvalidDataException){
            Debug.LogWarning($"PARK GROVE {e.Message} Using legacy survey trees.");return null;
        }finally{
            Resources.UnloadAsset(blob);
        }
    }
}
