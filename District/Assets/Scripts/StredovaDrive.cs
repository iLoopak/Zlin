using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static StredovaSlice stredovaDrive;
    sealed class StredovaSlice {
        public int x,z,w,h;
        public byte[] road,walk,ink;
        public V[][] marks;
        public TIntersection[] fittings;
        public (long id,V a,V b)[] crossings;
        public V[] one,back,north,route;
        public Texture2D map;
        public V Origin=>new(x,z);
        public V Span=>new((w-1)*.5f,(h-1)*.5f);
        public float Edge(V p,bool onFoot){
            V q=(p-Origin)*2;
            if(q.x<0||q.y<0||q.x>=w-1||q.y>=h-1)return -999;
            int u=(int)q.x,v=(int)q.y,k=v*w+u;
            float a=q.x-u,b=q.y-v;
            byte[] f=onFoot?walk:road;
            // Binary distances (1/16 m). Conservative by 4 cm where the
            // drivable polygon rounds a kerb, not an extra physical barrier.
            return (Lerp(Lerp(f[k],f[k+1],a),Lerp(f[k+w],f[k+w+1],a),b)-128)*.0625f-.04f;
        }
    }
    readonly struct TIntersection {
        public readonly int kind;
        public readonly V place,facing;
        public TIntersection(int kind,V place,V facing){this.kind=kind;this.place=place;this.facing=facing;}
    }
    readonly List<(Transform stop,Transform go)> stredovaSignals=new();

    void LoadStredovaDrive(){
        stredovaDrive=null;
        if(vrsava==null||TrailFlag("-stredovaBase"))return;
        var source=Resources.Load<TextAsset>("StredovaDrive");
        if(!source)return;
        try{
            using var f=new BinaryReader(new MemoryStream(source.bytes));
            int ReadCount(int lo,int hi){
                int n=f.ReadInt32();
                if(n<lo||n>hi)throw new InvalidDataException("Středová count out of bounds.");
                return n;
            }
            float Field(float lo,float hi){
                float q=f.ReadSingle();
                if(float.IsNaN(q)||q<lo||q>hi)throw new InvalidDataException("Středová coordinate outside its cell.");
                return q;
            }
            byte[] Bytes(int n){
                byte[] a=f.ReadBytes(n);
                if(a.Length!=n)throw new EndOfStreamException();
                return a;
            }
            if(f.ReadUInt32()!=0x31304a5a)throw new InvalidDataException("Expected ZJ01.");
            var b=new StredovaSlice {x=ReadCount(880,880),z=ReadCount(1016,1016),w=ReadCount(417,417),h=ReadCount(369,369)};
            V Point()=>new(Field(b.x,b.x+b.Span.x),Field(b.z,b.z+b.Span.y));
            V[] ReadPoints(int lo,int hi){
                var p=new V[ReadCount(lo,hi)];
                for(int i=0;i<p.Length;i++)p[i]=Point();
                return p;
            }
            b.road=Bytes(b.w*b.h);b.walk=Bytes(b.w*b.h);
            b.ink=Bytes((int)(b.Span.x*b.Span.y));
            b.marks=new V[3][];
            for(int i=0;i<3;i++){
                b.marks[i]=ReadPoints(0,7200);
                if(b.marks[i].Length%3!=0)throw new InvalidDataException("Marker has an incomplete triangle.");
            }
            b.fittings=new TIntersection[ReadCount(2,20)];
            for(int i=0;i<b.fittings.Length;i++){
                int k=ReadCount(0,3);V q=Point(),n=new(Field(-1,1),Field(-1,1));
                if(Abs(n.sqrMagnitude-1)>.015f)throw new InvalidDataException("Invalid street fitting direction.");
                b.fittings[i]=new(k,q,n);
            }
            b.crossings=new (long,V,V)[ReadCount(5,5)];
            var ids=new HashSet<long>();
            for(int i=0;i<b.crossings.Length;i++){
                long id=f.ReadInt64();V a=Point(),c=Point();
                if(!ids.Add(id)||D(a,c)<3||D(a,c)>12.5f)throw new InvalidDataException("Invalid marked crossing.");
                b.crossings[i]=(id,a,c);
            }
            b.one=ReadPoints(5,5);b.back=ReadPoints(3,3);b.north=ReadPoints(5,5);b.route=ReadPoints(850,1250);
            if(f.BaseStream.Position!=f.BaseStream.Length||D(b.one[0],new V(1073.6185f,1180.9133f))>.01f||
                D(b.one[^1],new V(1041.2957f,1185.1594f))>.01f||
                D(b.route[0],new V(889.3f,1035.8f))>5||D(b.route[^1],b.route[0])>7)
                throw new InvalidDataException("Unrecognised Středová road anchors.");
            stredovaDrive=b;
        }catch(Exception e)when(e is IOException||e is InvalidDataException){
            Debug.LogWarning("Středová: "+e.Message+" Existing roads kept.");
        }finally{Resources.UnloadAsset(source);}
    }

    static float StredovaDriveEdge(V p)=>stredovaDrive?.Edge(p,false)??-999;
    static float StredovaWalkEdge(V p)=>stredovaDrive?.Edge(p,true)??-999;
    static float DriveZoneEdge(V p)=>Max(SportovniDrive(p),Max(BaseZoneEdge(p),StredovaDriveEdge(p)));
    static string StredovaPlace(V p){
        var b=stredovaDrive;
        if(b==null||p.x<886||StredovaWalkEdge(p)<-.62f)return null;
        return Min(SegmentGap(p,b.one),SegmentGap(p,b.back))<Min(5.5f,SegmentGap(p,b.north))
            ?"Středová":"Okružní";
    }
    static float SegmentGap(V p,V[] line){
        float near=float.PositiveInfinity;
        for(int i=1;i<line.Length;i++){
            V a=line[i-1],run=line[i]-a;
            near=Min(near,D(p,a+run*Clamp01(V.Dot(p-a,run)/run.sqrMagnitude)));
        }
        return near;
    }
    static bool StredovaWrongWay(V p,V movement){
        var b=stredovaDrive;
        if(b==null||p.x<1043||p.x>1072||p.y<1175||p.y>1190
                ||StredovaDriveEdge(p)<.12f||movement.sqrMagnitude<1.6f)return false;
        float start=0,nearest=2.15f,station=-1,direction=0;
        for(int i=1;i<b.one.Length;i++){
            V a=b.one[i-1],d=b.one[i]-a;
            float l=d.magnitude; d/=l;
            float along=Clamp(V.Dot(p-a,d),0,l);
            float gap=D(p,a+d*along);
            if(gap<nearest){nearest=gap;station=start+along;direction=V.Dot(movement.normalized,d);}
            start+=l;
        }
        // Only a warning, not a fictional wall or a damage event. Let the
        // player reverse to recover clear of traffic and out of the junction.
        return station>5.8f&&station<start-5.8f&&direction<-.55f;
    }
    bool NearStredovaCap(V p)=>stredovaDrive!=null &&
        (D(p,stredovaDrive.north[^1])<6.2f||D(p,stredovaDrive.back[0])<4.2f
            || D(p,new V(1054.68f,1152.32f))<3.7f);

    void BuildStredovaDriveArt(){
        var b=stredovaDrive;
        stredovaSignals.Clear();
        if(b==null)return;
        var root=new GameObject("Středová / Okružní • stávající veřejná komunikace").transform;
        var marks=new Forms();
        for(int j=0;j<b.marks.Length;j++){
            float y=j==2?.172f:.138f;
            int shade=j==0?0xa9a798:j==1?0xc1baab:0x9b6946;
            int material=j==2?Stone:Paint;
            var q=b.marks[j];
            for(int i=0;i<q.Length;i+=3)
                marks.Triangle(Ground(q[i],y),Ground(q[i+1],y),Ground(q[i+2],y),shade,material);
        }
        if(marks.VertexCount>0)marks.Finish("Značení vyříznuté podle asfaltu a nájezdů",root,false,false);
        var posts=new Forms();
        for(int i=0;i<b.fittings.Length;i++){
            var fit=b.fittings[i];V p=fit.place,d=fit.facing,n=Right(d);
            float a=Angle(d), y=Grade(p.x,p.y);
            posts.Rod(P(p,y+.11f),P(p,y+2.46f),.048f,0x6a6d66,0,9);
            // Real post footprint only, with clearance measured off road.
            if(StredovaWalkEdge(p)>.19f)RoundBase(p,.065f);
            if(fit.kind<2){
                V top=p+d*.095f;
                posts.Box(top.x,y+2.182f,top.y,.223f,.472f,.18f,0x2d302f,0,0,a);
                posts.Box(top.x,y+2.432f,top.y,.247f,.026f,.244f,0x262b2c,0,0,a);
                V front=top+d*.104f;
                for(int light=0;light<2;light++){
                    float h=y+2.304f-light*.202f;
                    posts.Rod(P(front-d*.021f,h),P(front+d*.013f,h),.091f,0x151d1f,0,14);
                }
                Transform Lens(int k,int tint){
                    var led=new Forms();float h=y+2.304f-k*.202f;
                    led.Rod(P(front+d*.012f,h),P(front+d*.026f,h),.070f,tint,1.51f,14);
                    return led.Finish(k==0?"Stůj":"Volno",root,false,false);
                }
                var red=Lens(0,0xf56b55);var go=Lens(1,0x59d9a2);
                go.gameObject.SetActive(false);
                stredovaSignals.Add((red,go));
                if(fit.kind==1){
                    V button=p+d*.079f;
                    posts.Box(button.x,y+1.168f,button.y,.106f,.151f,.084f,0xb08e42,0,0,a);
                    posts.Rod(P(button+d*.044f,y+1.167f),P(button+d*.052f,y+1.167f),.027f,0x223337,0,8);
                }
            }else{
                V q=p+d*.072f;
                if(fit.kind==2){
                    posts.Box(q.x,y+2.38f,q.y,.516f,.638f,.047f,0x2b649c,0,0,a);
                    Vector3 On(float x,float h)=>P(q+n*x+d*.033f,y+h);
                    posts.Triangle(On(-.125f,2.4f),On(0,2.60f),On(.125f,2.4f),0xe8e5d7,0);
                    V m=q+d*.033f;
                    posts.Box(m.x,y+2.347f,m.y,.106f,.141f,.015f,0xe8e5d7,0,0,a);
                }else{
                    posts.Rod(P(q-d*.029f,y+2.38f),P(q+d*.036f,y+2.38f),.279f,0xa84136,0,22);
                    posts.Rod(P(q+d*.033f,y+2.38f),P(q+d*.044f,y+2.38f),.246f,0xb34a40,0,22);
                    V centre=q+d*.052f;
                    posts.Box(centre.x,y+2.38f,centre.y,.349f,.102f,.011f,0xe9e3cb,0,0,a);
                }
            }
        }
        if(posts.VertexCount>0)posts.Finish("Přechodové hlavy a skutečný směr jednosměrky",root);
    }

    int stredovaLight=-1;
    void StepStredovaSignals(){
        if(stredovaSignals.Count==0)return;
        // A shared short game pedestrian phase, not Zlín's live signalling.
        int phase=(int)Repeat(clock,43f);
        int state=phase>=30&&phase<=36?1:0;
        if(state==stredovaLight)return;
        stredovaLight=state;
        foreach(var light in stredovaSignals){
            light.stop.gameObject.SetActive(state==0);light.go.gameObject.SetActive(state==1);
        }
    }
}
