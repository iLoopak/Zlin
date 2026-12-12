using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;
using Beat=Zlin.Story.Barumka.Beat;

public partial class District {
    static readonly V[] rallyFrom={new(736.8f,206.2f),new(778.8f,208.65f)},
        rallyTo={new(778.8f,206.2f),new(736.8f,208.65f)};
    static readonly int[] rallyStyle={0,5};
    Transform rallySet,rallyMic,rallyStreamer;
    Figure rallyHost,rallyPatrik,rallyRunner,rallyTech;
    readonly Transform[] rallyCars=new Transform[2];
    readonly Figure[] rallyFans=new Figure[rallySpectators.Length];
    float rallyVisualTime;
    partial void RallyMixState(bool active,bool monitor,V stage,V spectators,int pass,float passTime,V car);

    static V RallyAt(int i,float seconds){
        float u=Clamp01(seconds/Zlin.Story.Barumka.PassLength);
        return V.Lerp(rallyFrom[i],rallyTo[i],u*u*(3-2*u));
    }
    static IEnumerable<V> RallySweep(){
        for(int i=0;i<rallyFrom.Length;i++){
            // Sample the whole swept length, including nose and tail.
            V heading=(rallyTo[i]-rallyFrom[i]).normalized;
            float end=profiles[rallyStyle[i]].l+.15f;
            V a=rallyFrom[i]-heading*end,b=rallyTo[i]+heading*end;
            for(int j=0;j<=96;j++)yield return V.Lerp(a,b,j/96f);
        }
    }

    void RallyBoard(){
        const float x=733.4f,z=191.7f;
        var b=new Forms();
        b.Box(x,1.31f,z,2.1f,1.21f,.1f,0x263e39,Wood);
        b.Box(x,1.304f,z-.058f,1.94f,1.03f,.025f,0xe7d59e,Paint);
        for(int j=0;j<2;j++)b.Box(x-.82f+j*1.64f,.58f,z,.09f,1.16f,.16f,iron,Metal);
        b.Drape(Grade);b.Finish("Program na náměstí Míru");
        Block(x,z,2.1f,.14f);
        var a=Letter("14. SRPNA",x,Grade(x,z)+1.62f,z-.078f,.34f);a.GetComponent<TextMesh>().color=Ink(0x2d3b38);
        a=Letter("BARUMKA",x,Grade(x,z)+1.22f,z-.078f,.47f);a.GetComponent<TextMesh>().color=Ink(0x573a30);
    }

    void ShowRally(bool show){
        if(show&&!rallySet)BuildRally();
        if(rallySet)rallySet.gameObject.SetActive(show);
        rallyVisualTime=0;
    }

    void BuildRally(){
        var state=Random.state;
        try{
            Random.InitState(140826);
            rallySet=new GameObject("Barumka • paměť náměstí").transform;
            var b=new Forms();
            const int red=0x9c4337,yellow=0xf5c969,cream=0xe6d7a9,green=0x234d4b;
            void Bar(V a,V d){
                float len=D(a,d);
                int divisions=CeilToInt(len/2.65f);
                for(int n=0;n<divisions;n++){
                    var begin=V.Lerp(a,d,(float)n/divisions);
                    var end=V.Lerp(a,d,(n+1f)/divisions);
                    var mid=(begin+end)*.5f;
                    b.Box(mid.x,.655f,mid.y,.086f,.20f,D(begin,end)+.028f,n%2==0?red:cream,Paint,0,Angle(end-begin));
                    b.Box(begin.x,.46f,begin.y,.109f,.92f,.12f,iron,Metal);
                    b.Box(begin.x,.084f,begin.y,.39f,.17f,.20f,0x483e30,Metal);
                }
            }
            V left=new(rallyLane.xMin,rallyLane.yMin),right=new(rallyLane.xMax,rallyLane.yMax);
            Bar(left,new(right.x,left.y));Bar(new(right.x,left.y),right);Bar(right,new(left.x,right.y));Bar(new(left.x,right.y),left);
            for(float x=736;x<782;x+=3.8f){
                b.Box(x,.132f,207.47f,1.7f,.011f,.069f,cream,Paint);
                b.Box(x,.131f,204.08f,1.76f,.008f,.13f,yellow,Paint);
            }
            void Table(float x,float z,float width,float depth,int color){
                b.Box(x,1.05f,z,width,.12f,depth,color,Wood,.05f);
                foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})
                    b.Box(x+i*(width*.5f-.086f),.51f,z+j*(depth*.5f-.09f),.071f,1.02f,.075f,green,Metal);
            }
            Table(739.25f,193.3f,3.8f,1.25f,cream);
            Table(772.25f,179.47f,3.7f,.73f,green);
            Table(765.75f,202.41f,3.4f,.82f,cream);
            b.Box(765.43f,1.197f,202.48f,1.14f,.22f,.52f,0x18272a,Metal);
            b.Box(765.39f,1.31f,202.53f,.71f,.021f,.1f,0x45b2a1,Paint,.45f);
            for(int i=0;i<7;i++)b.Box(764.98f+.13f*i,1.31f,202.32f,.048f,.025f,.08f,i%2==0?cream:red);
            for(int tent=0;tent<3;tent++){
                float x=748.05f+5.73f*tent,z=188.35f;
                int color=tent%2==0?green:red;
                foreach(float xo in new[]{-2.67f,2.67f})
                foreach(float zo in new[]{-3.85f,3.85f})
                    b.Box(x+xo,1.22f,z+zo,.073f,2.46f,.073f,iron,Metal);
                b.Box(x,.79f,z,5.18f,1.56f,7.53f,tent==1?0x9a6b45:0x536558,Wood);
                for(int j=0;j<10;j++){
                    float from=x-2.79f+j*.558f,to=from+.561f;
                    int tint=j%2==0?color:cream;
                    b.Facet(new(from,2.42f,z-3.97f),new(from,3.32f,z),new(to,3.32f,z),new(to,2.42f,z-3.97f),tint);
                    b.Facet(new(to,2.42f,z+3.97f),new(to,3.32f,z),new(from,3.32f,z),new(from,2.42f,z+3.97f),tint);
                    b.Box((from+to)*.5f,2.34f,z-3.96f,.56f,.17f,.04f,tint,Cloth);
                }
            }
            foreach(var x in new[]{737.1f,766.9f,779.8f}){
                b.Box(x,1.36f,203.5f,.065f,2.72f,.07f,iron,Metal);
                b.Box(x,2.57f,203.5f,.45f,.68f,.4f,0x2b3134,Metal);
                b.Rod(new(x,2.48f,203.29f),new(x,2.48f,203.27f),.147f,0x4c4944,0,18);
                b.Box(x+.37f,.326f,203.5f,.21f,.29f,.21f,yellow,Paint,1.4f);
            }
            b.Box(756.8f,3.36f,211.31f,8.52f,.61f,.07f,green,Cloth);
            foreach(float x in new[]{752.34f,761.19f})b.Box(x,1.8f,211.31f,.065f,3.6f,.069f,iron,Metal);
            b.Drape(Grade);b.Finish("Stánky a oplocení • ukázková jízda",rallySet);
            void Sign(string label,float x,float h,float z,float size,int ink){
                var sign=Letter(label,x,Grade(x,z)+h,z,size);
                sign.GetComponent<TextMesh>().color=Ink(ink);
                sign.SetParent(rallySet,true);
            }
            Sign("UKÁZKOVÉ JÍZDY",756.8f,3.36f,211.262f,.53f,cream);
            Sign("RÁDIO DŘEVNICE",765.65f,1.015f,201.994f,.26f,cream);
            Sign("RANNÍ",738.82f,.995f,192.65f,.4f,0x3e4543);

            b=new Forms();
            b.Facet(new(-.018f,0,0),new(-.018f,0,1.45f),new(.48f,0,1.37f),new(.53f,0,0),red);
            for(int i=0;i<6;i++)b.Box(.24f,.006f,.21f+i*.183f,.448f,.009f,.064f,cream,Cloth);
            rallyStreamer=b.Finish("Pruh nad mikrofonem",rallySet);
            rallyStreamer.position=Ground(rallyPA,3.28f);
            b=new Forms();
            b.Rod(new(0,.01f,0),new(0,.01f,.26f),.031f,0x283637,0,10);
            b.Orb(0,.01f,.283f,.058f,.055f,.065f,0xd66a35,Cloth,.02f,12,8);
            rallyMic=b.Finish("Oranžový mikrofon Rádia Dřevnice",rallySet);
            for(int i=0;i<rallyCars.Length;i++){
                int style=rallyStyle[i],paint=i==0?0xc55331:0x3c7885;
                var car=Vehicle(style,paint,true);
                car.SetParent(rallySet,true);
                var p=profiles[style];
                b=new Forms();
                b.Box(0,p.height+.032f,-.41f,.59f,.031f,.69f,cream,Paint);
                b.Box(0,p.belt-.05f,p.l-.35f,1.10f,.047f,.24f,green,Paint);
                for(int side=-1;side<=1;side+=2)
                    b.Box(side*p.w,.58f,-.36f,.033f,.36f,.61f,cream,Paint);
                b.Box(0,.51f,-p.l+.054f,1.26f,.13f,.24f,0x22292c,Metal);
                for(int k=0;k<2;k++)b.Box(-.23f+.45f*k,p.height-.092f,p.tail-.035f,.09f,.19f,.17f,0x22292c,Metal);
                b.Box(0,p.height+.012f,p.tail-.123f,1.31f,.054f,.28f,0x22292c,Metal);
                b.Finish("Soutěžní odlišení",car);
                var no=Letter(i==0?"14":"27",0,p.height+.053f,-.41f,.43f);
                no.SetParent(car,false);no.localRotation=Quaternion.Euler(90,0,0);
                no.GetComponent<TextMesh>().color=Ink(0x22292c);
                rallyCars[i]=car;
            }
            rallyHost=Dress(Look.Guest,0x244743,1,1.731f,.91f,CastRole.Zanka);
            rallyPatrik=CastFigure(CastRole.Patrik);
            rallyRunner=Dress(Look.Cap,0xcb7839,84,1.73f,.91f);
            rallyTech=Dress(Look.Jersey,0x3f6573,93,1.74f,.99f);
            foreach(var f in new[]{rallyHost,rallyPatrik,rallyRunner,rallyTech})f.root.SetParent(rallySet,true);
            for(int i=0;i<rallyFans.Length;i++){
                rallyFans[i]=Pedestrian(109+i);
                rallyFans[i].root.SetParent(rallySet,true);
            }
            BuildRallyDressing();
        }finally{Random.state=state;}
    }

    void RallyDraw(float dt){
        if(!RallyActive||!rallySet)return;
        if(!paused)rallyVisualTime+=dt;
        for(int i=0;i<rallyCars.Length;i++){
            float partial=rally.Stage==Beat.Run?
                rally.Elapsed-(i==0?Zlin.Story.Barumka.FirstPass:Zlin.Story.Barumka.SecondPass):
                rally.Stage>=Beat.Listen?Zlin.Story.Barumka.PassLength:0;
            PlaceCar(rallyCars[i],RallyAt(i,partial),(rallyTo[i]-rallyFrom[i]).normalized);
        }
        float flutter=Sin(9*rallyVisualTime)*(9+21*rallyWind)+rallyWind*56;
        rallyStreamer.rotation=Quaternion.Euler(16+flutter*.5f,32+flutter*.44f,flutter);
        rallyMic.position=rally.HeldMic&&hero!=null?
            hero.arm[1].TransformPoint(0,-.256f,.068f):
            Ground(rally.Stage==Beat.PickUp?rallyBox+new V(.8f,1.1f):new V(766.45f,202.48f),1.12f);
        rallyMic.rotation=Quaternion.Euler(0,rally.HeldMic?facing:98,0);
        void Pose(Figure f,V p,float heading){if(f!=null)StepPose(f,p,heading,dt>0?dt:Step);}
        for(int i=0;i<rallyFans.Length;i++)Pose(rallyFans[i],rallySpectators[i],-7+i*2.7f);
        Pose(rallyRunner,rallyFront+new V(0,.82f),163);
        Pose(rallyTech,rallyBack+new V(.85f,.1f),-97);
        Pose(rallyPatrik,rallyPA,180);
        float gesture=0;
        if(rally.ReadLength>0&&!rally.Talking){
            gesture=Sin(PI*Clamp01(1-rally.ReadLength/2.25f));
            var d=(foot-rallyZanka).normalized;
            Pose(rallyHost,rallyZanka+d*.38f*gesture,Angle(d)+12*gesture);
        }else Pose(rallyHost,rallyZanka,Angle(foot-rallyZanka));
        if(gesture>0){
            rallyHost.sleeve[1].localRotation=Quaternion.Euler(-53*gesture,0,-12);
            rallyHost.arm[1].localRotation=Quaternion.Euler(-38,0,4);
        }
        PoseRallyDressing();
        RallyMixState(true,rally.Monitor,rallyPA,rallyAudience,rally.Pass,rally.PassTime,
            rally.Pass>=0?RallyAt(rally.Pass,rally.PassTime):V.zero);
    }
}
