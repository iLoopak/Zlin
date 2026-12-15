// Standalone math/mesh shim for cast regression captures. This is not Unity.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using V=UnityEngine.Vector2;
using UnityEngine;
using Q=System.Numerics.Quaternion;
using Vec=System.Numerics.Vector3;

namespace UnityEngine.Rendering {
    public enum IndexFormat {UInt16,UInt32}
    public enum ShadowCastingMode {Off}
}
namespace UnityEngine {
    public static class Mathf {
        public const float PI=MathF.PI,Deg2Rad=PI/180,Rad2Deg=180/PI;
        public static float Sin(float v)=>MathF.Sin(v);
        public static float Cos(float v)=>MathF.Cos(v);
        public static float Sqrt(float v)=>MathF.Sqrt(v);
        public static float Acos(float v)=>MathF.Acos(v);
        public static float Atan2(float y,float x)=>MathF.Atan2(y,x);
        public static float Pow(float v,float p)=>MathF.Pow(v,p);
        public static float Exp(float v)=>MathF.Exp(v);
        public static float Abs(float v)=>MathF.Abs(v);
        public static float Min(float a,float b)=>MathF.Min(a,b);
        public static int Min(int a,int b)=>Math.Min(a,b);
        public static float Max(float a,float b)=>MathF.Max(a,b);
        public static int Max(int a,int b)=>Math.Max(a,b);
        public static float Clamp(float v,float lo,float hi)=>Math.Clamp(v,lo,hi);
        public static float Clamp01(float v)=>Clamp(v,0,1);
        public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
        public static float SmoothStep(float a,float b,float t){t=Clamp01(t); return Lerp(a,b,t*t*(3-2*t));}
        public static float InverseLerp(float a,float b,float v)=>Clamp01((v-a)/(b-a));
        public static float Repeat(float a,float n)=>a-MathF.Floor(a/n)*n;
        public static float MoveTowards(float a,float b,float d)=>a+Clamp(b-a,-d,d);
        public static float DeltaAngle(float a,float b)=>Repeat(b-a+180,360)-180;
        public static int FloorToInt(float v)=>(int)Math.Floor(v);
        public static int RoundToInt(float v)=>(int)Math.Round(v);
    }
    public struct Vector2 {
        public float x,y;
        public static Vector2 operator/(Vector2 v,float k)=>v*(1/k); public float sqrMagnitude=>x*x+y*y; public static float Dot(Vector2 a,Vector2 b)=>a.x*b.x+a.y*b.y;
        public Vector2(float x,float y){this.x=x;this.y=y;}
        public static Vector2 operator*(Vector2 v,float k)=>new(v.x*k,v.y*k);
        public static Vector2 operator*(float k,Vector2 v)=>v*k;
        public static Vector2 operator+(Vector2 a,Vector2 b)=>new(a.x+b.x,a.y+b.y);
        public static Vector2 operator-(Vector2 a,Vector2 b)=>new(a.x-b.x,a.y-b.y);
    }
    public struct Vector3 {
        public float x,y,z;
        public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 up=>new(0,1,0);public static Vector3 right=>new(1,0,0);public static Vector3 forward=>new(0,0,1);
        public static Vector3 down=>-up;public static Vector3 zero=>new(0,0,0);public static Vector3 one=>new(1,1,1);
        public float magnitude=>MathF.Sqrt(x*x+y*y+z*z);
        public Vector3 normalized=>magnitude>.00001f?this/magnitude:zero;
        public static Vector3 Cross(Vector3 a,Vector3 b)=>new(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
        public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
        public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>a+(b-a)*Mathf.Clamp01(t);
        public static Vector3 Slerp(Vector3 a,Vector3 b,float t)=>Lerp(a,b,t).normalized;
        public static Vector3 operator*(Vector3 v,float k)=>new(v.x*k,v.y*k,v.z*k);
        public static Vector3 operator*(float k,Vector3 v)=>v*k;
        public static Vector3 operator/(Vector3 v,float k)=>v*(1/k);
        public static Vector3 operator+(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator-(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator-(Vector3 v)=>new(-v.x,-v.y,-v.z);
    }
    public struct Quaternion {
        public Q q;
        public static Quaternion Slerp(Quaternion a,Quaternion b,float t)=>new(Q.Slerp(a.q,b.q,t));
        public Quaternion(Q v){q=v;}
        public static Quaternion Euler(float x,float y,float z)=>new(Q.CreateFromYawPitchRoll(y*Mathf.Deg2Rad,x*Mathf.Deg2Rad,z*Mathf.Deg2Rad));
        public static Quaternion operator*(Quaternion l,Quaternion r)=>new(l.q*r.q);
        public static Vector3 operator*(Quaternion r,Vector3 v){Vec w=Vec.Transform(new(v.x,v.y,v.z),r.q);return new(w.X,w.Y,w.Z);}
    }
    public static class Shader {public static void SetGlobalFloat(string key,float n){} }
    public class Camera {public Transform transform=new(); public float fieldOfView,aspect=1440f/540;}
    public class Light {public Transform transform=new();}
    public static class RenderSettings {public static Light sun=new();}
    public static class ScreenCapture {
        public static HashSet<string> cuts=new();
        public static void CaptureScreenshot(string name){
            if(!cuts.Add(name))throw new Exception("duplicate camera");
        }
    }
    public static class Debug {public static void Log(string s)=>Console.WriteLine(s); public static void LogWarning(string s)=>Console.WriteLine(s);}
    public static class Application {public static int exiting;public static void Quit()=>exiting++;}
    public class Transform {
        public static implicit operator bool(Transform t)=>t!=null;
        public void LookAt(Vector3 p){}
        public T GetComponent<T>() where T:new()=>new T();
        public GameObject gameObject;
        public Transform parent;
        public readonly List<Transform> children=new();
        public Vector3 localScale=Vector3.one;
        public Quaternion localRotation=new(Q.Identity);
        public Vector3 localPosition=Vector3.zero;
        public Quaternion rotation {get=>parent==null?localRotation:parent.rotation*localRotation;set=>localRotation=parent==null?value:new Quaternion(Q.Inverse(parent.rotation.q))*value;}
        public Vector3 position { get=>TransformPoint(0,0,0);set=>localPosition=parent==null?value:parent.InverseTransformPoint(value);}
        public void SetParent(Transform p,bool same){parent=p;if(p!=null)p.children.Add(this);}
        public void SetPositionAndRotation(Vector3 p,Quaternion q){position=p;rotation=q;}
        public Vector3 TransformPoint(float x,float y,float z)=>TransformPoint(new(x,y,z));
        static Vector3 Stretch(Vector3 a,Vector3 b)=>new(a.x*b.x,a.y*b.y,a.z*b.z);
        static Vector3 Unstretch(Vector3 a,Vector3 b)=>new(a.x/b.x,a.y/b.y,a.z/b.z);
        public Vector3 TransformPoint(Vector3 p){var v=localPosition+localRotation*Stretch(p,localScale);return parent==null?v:parent.TransformPoint(v);}
        public Vector3 InverseTransformPoint(Vector3 p){var v=parent==null?p:parent.InverseTransformPoint(p);return Unstretch(new Quaternion(Q.Inverse(localRotation.q))*(v-localPosition),localScale);}
        public Vector3 Normal(Vector3 n){var v=localRotation*Unstretch(n,localScale);return parent==null?v.normalized:parent.Normal(v);}

    }
    public struct Matrix4x4 {
        public Vector3 translation;
        public static Matrix4x4 Translate(Vector3 p)=>new Matrix4x4{translation=p};
    }
    public struct BoneWeight {public int boneIndex0,boneIndex1;public float weight0,weight1;}
    public struct Bounds {public Bounds(Vector3 c,Vector3 s){}}
    public class SkinnedMeshRenderer {
        public Mesh sharedMesh;
        public Transform rootBone;
        public Transform[] bones;
        public Material sharedMaterial;
        public Bounds localBounds;
    }
    public class Mesh {
        public Vector3[] vertices {set=>pos=new List<Vector3>(value);}
        public Vector3[] normals {set=>norm=new List<Vector3>(value);}
        public int[] triangles {set=>indices=new List<int>(value);}
        public Color32[] colors32 {set=>colors=new List<Color32>(value);}
        public Vector2[] uv {set=>props=new List<Vector2>(value);}
        public BoneWeight[] boneWeights;
        public Matrix4x4[] bindposes;

        public string name;
        public UnityEngine.Rendering.IndexFormat indexFormat;
        public List<Vector3> pos,norm;
        public List<Color32> colors;
        public List<Vector2> props;
        public List<int> indices;
        public void SetVertices(List<Vector3> arr)=>pos=arr;
        public void SetNormals(List<Vector3> arr)=>norm=arr;
        public void SetColors(List<Color32> arr)=>colors=arr;
        public void SetUVs(int c,List<Vector2> arr)=>props=arr;
        public void SetTriangles(List<int> arr,int c)=>indices=arr;
        public void RecalculateBounds(){}
        public void UploadMeshData(bool f){}
    }
    public class MeshFilter {public Mesh sharedMesh;}
    public class MeshRenderer {public bool enabled;public Material sharedMaterial;public UnityEngine.Rendering.ShadowCastingMode shadowCastingMode;}
    public class Material {}
    public class GameObject {
        public bool activeSelf=true;public void SetActive(bool a)=>activeSelf=a;
        public Transform transform=new();
        public MeshFilter mf;public SkinnedMeshRenderer skinned;
        public string name;
        public GameObject(string s){transform.gameObject=this;name=s;}
        public T AddComponent<T>() where T:new(){T t=new();if(t is MeshFilter f)mf=f;if(t is SkinnedMeshRenderer k)skinned=k;return t;}
    }
    public struct Color32 {public byte r,g,b,a;public Color32(byte r,byte g,byte b,byte a){this.r=r;this.g=g;this.b=b;this.a=a;}}
    public static class Random {public static float value=>.33f;public static float Range(float a,float b)=>throw new Exception("unexpected randomness");public static Vector3 insideUnitSphere=>throw new Exception();public static Vector3 onUnitSphere=>throw new Exception();}
    public class Texture2D {public static implicit operator bool(Texture2D t)=>t!=null;}
    public class TextAsset {
        public byte[] bytes;
        public static implicit operator bool(TextAsset t)=>t!=null;
    }
    public static class Resources {
        public static T Load<T>(string file) where T:new(){
            if(typeof(T)==typeof(TextAsset)){
                string mode=Environment.GetEnvironmentVariable("ZANKA_ASSET")??"";
                if(mode=="missing")return default;
                string path=Environment.GetEnvironmentVariable("RESOURCE_PATH")+"/"+file+".bytes";
                byte[] data=File.Exists(path)?File.ReadAllBytes(path):null;
                if(data==null)return default;
                if(file.StartsWith("ZankaPortrait")){
                    if(mode=="bad")data[0]=0;
                    if(mode=="truncated")Array.Resize(ref data,data.Length-1);
                    if(mode=="nan")BitConverter.GetBytes(float.NaN).CopyTo(data,20);
                    if(mode=="overflow")data[^2]=data[^1]=255;
                }
                return (T)(object)new TextAsset{bytes=data};
            }
            return new();
        }
    }
    public struct Rect {public float x,y,width,height;public Rect(float x,float y,float w,float h){this.x=x;this.y=y;this.width=w;this.height=h;}}
    public class GUIStyle {public bool wordWrap;}
    public enum TextAnchor {MiddleLeft,MiddleRight}
    public static class GUI {public static int count;public static void DrawTextureWithTexCoords(Rect dest,Texture2D t,Rect uv,bool a){count++;if(uv.x<0||uv.y<0||uv.x+uv.width>1||uv.y+uv.height>1||dest.width!=dest.height)throw new Exception("UVs");}}
}
public partial class District {
    class Landing { public float Surface(V p)=>0; } Landing LandmarkAccessAt(V p)=>null; float HeroFooting(V p)=>Grade(p.x,p.y); void DispatchCard(Rect r,object c){}
    int[] colors=new int[6];
    class Bus { public void Place(V p,bool x){} }
    Bus Solaris(bool q)=>new();
    Transform Vehicle(int i,int colour)=>new();
    bool configured=false;
    void ConfigureCapture(string[] args){
        if(!System.IO.Directory.Exists(folder)||configured)throw new Exception("configure");
        configured=true;
    }
    void CaptureFrame(string path){
        if(!configured)throw new Exception("capture before configure");
        ScreenCapture.CaptureScreenshot(path);
    }
    string folder=".";
    Camera cam=new();
    void Chair(Forms b,int a,int c,int d){}
    public Transform cafeGroup=new();
    static int iron=0x333333;
    float clock=0.1f;
    bool below;
    static float LowLevel(float x,float y)=>0;
    static float Grade(float x,float y)=>.133f*x-.086f*y;
    static float D(V a,V b)=>MathF.Sqrt((a.x-b.x)*(a.x-b.x)+(a.y-b.y)*(a.y-b.y));
    static V F(float yaw)=>new(MathF.Sin(yaw*Mathf.Deg2Rad),MathF.Cos(yaw*Mathf.Deg2Rad));
    static V Right(V v)=>new(v.y,-v.x);
    static Vector3 P(V p,float y)=>new(p.x,y,p.y);
    static float Ramp(float a,float b,float value)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,value));
    static readonly Color32 teal=Forms.Ink(0x33bbaa),paper=Forms.Ink(0xfff5dc),dim=Forms.Ink(0x6a6e70),amber=Forms.Ink(0xffbc60);
    GUIStyle textStyle=new();
    void Fill(Rect area,Color32 color){}
    void Caption(Rect area,string s,int size,Color32 color,bool bold,TextAnchor anchor){}
    static void Dump(string file,Transform root){
        using var output=new BinaryWriter(File.Create(file+".bin"));
        int verts=0,tris=0;
        void Write(Transform t){
            var skinned=t.gameObject.skinned;
            Mesh m=t.gameObject.mf?.sharedMesh??skinned?.sharedMesh;
            if(m!=null&&!m.name.Contains("shadow")&&m.name!="Contact"){
                if(m.pos.Count!=m.norm.Count||m.colors.Count!=m.pos.Count||m.indices.Any(x=>x<0||x>=m.pos.Count))throw new Exception("mesh data");
                output.Write(m.pos.Count);output.Write(m.indices.Count);
                for(int i=0;i<m.pos.Count;i++){
                    var p=t.TransformPoint(m.pos[i]); var n=t.Normal(m.norm[i]); var c=m.colors[i];
                    if(skinned!=null){
                        var w=m.boneWeights[i];
                        if(MathF.Abs(w.weight0+w.weight1-1)>.0001f)throw new Exception("weight sum");
                        var a=skinned.bones[w.boneIndex0];var b=skinned.bones[w.boneIndex1];
                        p=a.TransformPoint(m.pos[i]+m.bindposes[w.boneIndex0].translation)*w.weight0
                            +b.TransformPoint(m.pos[i]+m.bindposes[w.boneIndex1].translation)*w.weight1;
                        n=(a.Normal(m.norm[i])*w.weight0+b.Normal(m.norm[i])*w.weight1).normalized;
                    }
                    if(!float.IsFinite(p.x+p.y+p.z+n.x+n.y+n.z))throw new Exception("NaN");
                    output.Write(p.x);output.Write(p.y);output.Write(p.z);output.Write(n.x);output.Write(n.y);output.Write(n.z);
                    output.Write(c.r);output.Write(c.g);output.Write(c.b);output.Write((byte)m.props[i].x);
                }
                foreach(int i in m.indices)output.Write(i);
                verts+=m.pos.Count;tris+=m.indices.Count/3;
            }
            foreach(var child in t.children)Write(child);
        }
        Write(root);Console.WriteLine($"{file} {verts} vertices {tris} triangles");
    }
    int photoFrame;
    void PoseCarriedSvit(Figure f,float v,float u){}
}

namespace Zlin.Atmosphere { public static class Atmosphere { public static class State { public static float RainIntensity=0; } }}

public partial class District {
    const float QuarterSide=.92f,StreetPivot=1.23f,QuarterPitch=30,QuarterLift=7.5f,QuarterArm=8.15f;
    bool footFeelCheck;
    WalkPose footProofPose;
    void SettleHeroSoles(Figure f,V p,V ahead,float ground,float hip,float speed,bool reset,Sole left,Sole right)=>
        throw new Exception("Fixed-tick player capture is not part of this standalone rig adapter.");
}
