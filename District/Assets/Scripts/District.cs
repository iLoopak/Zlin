using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District : MonoBehaviour
{
    const float Step=1f/90;
    static Vector3 P(V p,float y=0)=>new(p.x,y,p.y);
    static V F(float degrees)=>new(Sin(degrees*Deg2Rad),Cos(degrees*Deg2Rad));
    static V Right(V d)=>new(d.y,-d.x);
    static float Angle(V d)=>Atan2(d.x,d.y)*Rad2Deg;
    static float D(V a,V b)=>(a-b).magnitude;
    V foot=new(-13.4f,36.1f), velocity, focus, walkMotion;
    float facing=124,accumulator,clock,stride;
    bool driving, interact;
    string warning;
    float warned;
    Camera cam;
    Transform human;
    readonly List<Rect> walls=new();
    class Agent {
        public V p,d;
        public float travel,rate;
        public V motion,detour;
        public float waitUntil;
        public float restAt,restSeconds;
        public bool yieldingCar;
        public Figure walker;
        public PedReaction bump;
        public bool bumpShown;
        public int row;
        public bool person,bus,boulevard,articulated;
        public BusRig rig;
        public float half=2.14f,width=.94f;
        public int trafficStyle=-1;
        public Ride trafficRide;
        public bool exitDriver;
        public float trafficReturnAt,exitStartedAt;
        public Transform model;
        public V[] route;
        public float length;
        public HillLine hill;
        public float Span=>hill!=null?hill.Length:row==1?955:bus?1095:957;
        static V FactoryAxis(float u){
            if(u<=302)return new(u,Street(u,1));
            if(u<=314){
                float a=(u-302)*.1309f;
                return new(302+8.9f*Sin(a),94.5f-8.9f*Cos(a));
            }
            return u>349?FactoryBend(u):new V(310.9f,94.5f+u-314);
        }
        // Trolleybus stop dwell, patrol state and the agent's own sound.
        public float dwell,moved,flash,since=9;
        public int doors,served=-1;
        public bool patrol,leaving,chirped;
        public AudioSource voice;
        public V At(float s) {
            if(hill!=null)return hill.At(Repeat(s,Span));
            if(bus||boulevard){
                float x=Repeat(s,Span)-154;
                if(row==1){
                    var tangent=(FactoryAxis(x+.4f)-FactoryAxis(x-.4f)).normalized;
                    return FactoryAxis(x)+Right(tangent)*(rate<0?-1.77f:1.77f);
                }
                return new(x,bus?BusZ(x):ThroughCarZ(x));
            }
            s=Repeat(s,length);
            for(int i=1;i<route.Length;i++){
                float l=D(route[i],route[i-1]);
                if(s<=l){
                    V q=V.Lerp(route[i-1],route[i],s/l);

                    return q;
                }
                s-=l;
            }
            return route[0];
        }
        public void Place(){
            p=At(travel);
            if(hill!=null){d=hill.Direction(Repeat(travel,Span));return;}
            V next=At(travel+.38f),prev=At(travel-.38f);
            if((bus||boulevard)&&D(next,p)>50)next=p;
            if((bus||boulevard)&&D(prev,p)>50)prev=p;
            d=(next-prev).normalized;
            if(rate<0)d=-d;
        }
    }
    readonly List<Agent> crowd=new();
    V Target=>driving?car:foot;
    bool Inside=>!driving && cafeRoom.Contains(foot);
    static readonly Rect cafeRoom=new(-19.7f,39.85f,15,9);
    void Block(float x,float z,float w,float h){
        if(placing){x=3.3f-x;z=30.85f-z;}
        walls.Add(new(x-w/2,z-h/2,w,h));
    }
    bool Hits(V p, float r,Rect b){
        float x=Clamp(p.x,b.xMin,b.xMax)-p.x,z=Clamp(p.y,b.yMin,b.yMax)-p.y;
        if(x*x+z*z>=r*r)return false;
        if(parkedBodies.TryGetValue(b,out var auto))return !auto.bay.taken&&CarShape(auto).Meets(p,r,out _);
        if(looseByWall.TryGetValue(b,out var prop))return prop.standing.Meets(p,r,out _);
        if(!roundBases.Contains(b))return true;
        float reach=r+b.width*.5f;
        return (b.center-p).sqrMagnitude<reach*reach;
    }
    static bool HitsCar(V p,float r,V q,V d,float half=2.14f,float width=.94f){
        var v=p-q;
        float x=Max(0,Abs(V.Dot(v,Right(d)))-width),z=Max(0,Abs(V.Dot(v,d))-half);
        return x*x+z*z<r*r;
    }
    static bool Outside(V p,float r)=>ZoneEdge(p)<r;
    bool Solid(V p,float r){
        if(Outside(p,r))return true;
        if(HitsParcels(p,r))return true;
        foreach(var b in walls)if(Hits(p,r,b))return true;
        return HitsFallenLamp(p,r)||HitsLooseProp(p,r);
    }
    bool Occupied(V p,float r,Agent skip=null,bool belowStreet=false){
        foreach(var a in crowd)if(a!=skip&&(!RallyActive||!rallyHidden.Contains(a))&&(!ServiceActive||!serviceHidden.Contains(a))&&(!a.person||NearPerson(a,p,r))){
            bool hits=a.person?PedestrianBody(a,a.p).Meets(p,r,out _):HitsTraffic(p,r,a);
            if(hits&&Abs(Footing(a.p)-(belowStreet&&(Slot(p)||OnGhLevel(p,true))?LowLevel(p.x,p.y)+.11f:Footing(p)))<1.29f)return true;
        }
        if(porterOn&&D(porterAt,p)<r+.31f)return true;
        return false;
    }
    bool CanWalk(V p,float r=.32f,Agent omitTraffic=null){
        if(!PassageClear(p,r)||RallyActive&&RallyBlocked(p,r)||ServiceActive&&ServicePropBlocks(p,r))return false;
        if(below&&(Slot(p)||OnGhLevel(p,true))&&Grade(p.x,p.y)-LowLevel(p.x,p.y)>1.35f)
            return !HitsRide(p,r,belowStreet:true);
        return !Solid(p,r)&&!HitsRide(p,r,belowStreet:below)&&!Occupied(p,r,omitTraffic,belowStreet:below);
    }
    void Warn(string s){warning=s; warned=clock+(s.Length>24?2.6f:1.6f);}
    void Use(){
        if(TowerUse()||DepartmentUse()||OdvozUse()||RanniUse()||MissionUse())return;
        if(!driving){
            var r=NearRide()??TakeStreetCar();
            if(r==null)return;
            string no=Refuse(r);
            if(no!=null){Warn(no);return;}
            if(!rode){drivingIntro=clock+6;rode=true;}
            ride=r;BeginDoor(foot);driving=true;velocity=V.zero;stride=0;
            BoardWith(r);Boarded(r);
        }else LeaveCar();
    }
    bool LeaveCar(){
        if(ride.vel.sqrMagnitude>1.3f*1.3f){Warn("Nejdřív zabrzdi");return false;}
        bool oldBelow=below;
        below=ride.inPracePassage&&Slot(car);
        V d=F(yaw);
        // First free door side, as before. During a delivery the free spot nearest the doorway wins.
        V? best=null;
        float end=Max(3f,ride.half+.67f);
        foreach(float side in new[]{1,-1,1.35f,-1.35f,0f})
        foreach(float offset in new[]{.25f,-.7f,1.3f,-1.5f,-end,end}){
            V p=car+Right(d)*side*1.73f+d*offset;
            if(!CanWalk(p,.44f))continue;
            if(!below&&Solid(V.Lerp(car,p,.68f),.34f))continue;
            if(below && (!Slot(p)||Abs(LowLevel(p.x,p.y)-LaneGround(car.x,car.y))>.87f))continue;
            if(!below&&(Slot(p)&&Mouth(p)||GhOpen(p)))continue;
            if(best==null||job==Job.Active&&HitsCar(p,1.4f,car,d,ride.half,ride.width)&&D(p,porterAt)<D(best.Value,porterAt))best=p;
            if(job!=Job.Active)break;
        }
        if(best==null){below=oldBelow;Warn("U dveří není místo");return false;}
        BeginDoor(best.Value);foot=best.Value;facing=Angle(foot-car);driving=false;ride.vel=V.zero;ride.steer=0;
        LeaveWith(ride);Alighted(ride);
        return true;
    }
    struct Controls {public V axes; public bool shift,brake,use; public V? walkAxes;}
    void MoveOnFoot(Controls c,float pace){
        velocity=TowerElevated&&tower.lift.Busy?V.zero:V.MoveTowards(velocity,c.axes.normalized*pace,Step*32);
        V start=foot;
        var dx=new V(velocity.x*Step,0);var dz=new V(0,velocity.y*Step);
        if(HeroCanWalk(foot+dx))foot+=dx;
        if(HeroCanWalk(foot+dz))foot+=dz;
        if(!TowerElevated){
            DepartmentStep();
            if(!DepartmentRaised)below=OnGhLevel(foot,below)||Slot(foot)&&(below||Mouth(foot));
        }
        if(velocity.sqrMagnitude>.02f)facing=MoveTowardsAngle(facing,Angle(velocity),Step*720);
        walkMotion=(foot-start)/Step;
        stride+=D(start,foot)*4.3f;
        SampleHeroGait();
    }
    void Sim(Controls c){
        if(KilnActive){KilnStep(c);return;}
        if(ArchiveActive){ArchiveStep(c);return;}
        if(ServiceActive){ServiceStep(c);return;}
        if(RallyActive){RallyStep(c);return;}
        if(StoryTalking||InOpening){OpeningStep();return;}
        clock+=Step;StepSignals();StepStredovaSignals();
        TickTower();
        if(!TowerElevated&&!DepartmentRaised)CheckCarOffer();
        if(c.use)Use();
        if(StoryTalking)return;
        // E may switch owners mid-frame. Never steer a car with rotated walking axes.
        if(!driving&&c.walkAxes.HasValue)c.axes=c.walkAxes.Value;
        if(odvoz.Active&&((driving&&!odvoz.CanDrive)||odvoz.Goal==Zlin.Story.Odvoz.Leg.Exchange))
            c=new Controls{brake=true};
        input=c;
        walkMotion=V.zero;
        if(driving){
            V previous=ride.p;
            DriveStep(ride,c);
            CivilianNearDrive(previous,ride);
        }
        else MoveOnFoot(c,carrying?carrySpeed:c.shift?6.4f:3.35f);
        foreach(var a in crowd){
            a.motion=V.zero;
            if(a.bus&&Stop(a))continue;
            if(a.person&&(StepWalkerImpact(a)||StepTrafficDriver(a)||StepAside(a)||RestOnWalk(a)))continue;
            if(a.trafficRide is {Alive:false}){a.moved=0;continue;}
            bool blocked=a.bus&&(PodMergeWait(a)||BusYieldToHero(a));
            for(int i=0;i<3&&!blocked;i++){
                float lead=a.person?.35f:a.half-.16f;
                V ahead=a.At(a.travel+(a.rate<0?-1:1)*(lead+i*(a.person?.21f:.88f)));
                float margin=a.person?.38f:a.width+.08f;
                if((!a.bus&&D(ahead,foot)<margin+(a.person?.32f:.45f)&&ApproachesHero(ahead))||
                    HitsRide(ahead,margin)||Occupied(ahead,margin,a)){blocked=true;break;}
            }
            float was=a.travel;
            if(!blocked)AdvanceAgent(a);
            a.moved=Lerp(a.moved,Abs(a.travel-was)/Step,.08f);
        }
        StepLooseProps();AttentionStep();ReturnTrafficCars();MissionStep();
        if(ranni.Active)RanniStep(c);
        if(odvoz.Active)OdvozStep(c);
        if(!TowerElevated&&!DepartmentRaised)PassportStep();
        StepPassengers();
    }
    // Trolleybuses dwell at kerbside stops: doors open, chime, doors close, pull away.
    static readonly float[] stops={47.5f,-44};
    bool Stop(Agent a){
        if(a.dwell>0){
            a.dwell-=Step;a.moved=Lerp(a.moved,0,.08f);
            if(a.doors==0&&a.dwell<6.2f){a.doors=1;BusDoors(a,false);}
            if(a.doors==1&&a.dwell<1.9f){a.doors=2;BusDoors(a,true);}
            if(a.dwell<=0)a.since=0;
            return true;
        }
        float x=a.hill!=null?Repeat(a.travel,a.Span):a.p.x;
        float next=a.hill!=null?x+a.rate*Step:a.At(a.travel+a.rate*Step).x;
        var markers=a.hill?.stops??stops;
        for(int i=0;i<markers.Length;i++){
            float s=markers[i];
            if(a.served==i){if(Abs(x-s)>6)a.served=-1;continue;}
            if((x-s)*(next-s)<=0&&Abs(x-next)<1){a.dwell=7;a.doors=0;a.served=i;return true;}
        }
        return false;
    }
    // Ease into a stop over the last ten metres and pull away over three seconds.
    float Pace(Agent a){
        if(!a.bus)return 1;
        a.since+=Step;
        float gap=99,x=a.hill!=null?Repeat(a.travel,a.Span):a.p.x;
        foreach(float s in a.hill?.stops??stops){float d=(x-s)*Sign(-a.rate);if(d>0&&d<gap)gap=d;}
        return Max(.22f,Min(Clamp01(gap/10),Clamp01(.25f+a.since/3)));
    }
    void AddRoute(float x,float z,float width,float depth,int count,bool walk,bool reverse=false){
        float radius=walk?Min(1.2f,Min(width,depth)*.48f):5.5f;
        var points=new List<V>();
        for(int k=0;k<4;k++){
            V corner=new(x+(k<2?1:-1)*(width/2-radius),z+(k==0||k==3?-1:1)*(depth/2-radius));
            for(int j=0;j<=10;j++)points.Add(corner+F(180-k*90-j*9)*radius);
        }
        points.Add(points[0]);if(reverse)points.Reverse();
        float length=0;
        for(int i=1;i<points.Count;i++)length+=D(points[i-1],points[i]);
        for(int i=0;i<count;i++){
            var a=new Agent{travel=length*(i+.22f)/count,route=points.ToArray(),length=length,person=walk,rate=walk?1.23f:6.1f};
            a.Place();crowd.Add(a);
        }
    }
    void Start(){
        ConfigureContactDebug();
        Application.targetFrameRate=60;
        cam=new GameObject("Follow").AddComponent<Camera>();cam.tag="MainCamera";
        cam.nearClipPlane=.5f;cam.farClipPlane=170;
        var args=System.Environment.GetCommandLineArgs();
        ConfigureDevMapWarp(args);
        ConfigureSkyline(args);
        if(System.Array.IndexOf(args,"-driveFeelCheck")>=0){CheckDriveFeel();return;}
        if(System.Array.IndexOf(args,"-driveReserveCheck")>=0){CheckDriveReserve();return;}
        driveFeelLegacy=System.Array.IndexOf(args,"-driveFeelLegacy")>=0;
        bool parkingProof=System.Array.IndexOf(args,"-parkedWearCheck")>=0;
        if(parkingProof||System.Array.IndexOf(args,"-bodyWearCheck")>=0){
            driveYard=true;BuildWorld();CheckBodyWear(parkingProof);return;
        }
        driveYard=System.Array.IndexOf(args,"-driveFeel")>=0;
        if(driveYard){BuildWorld();InitSound();ReadOptions();DrawYard(1);return;}
        bool startAtLink=System.Array.IndexOf(args,"-link")>=0;
        if(startAtLink)foot=new(141.3f,89.3f);
        focus=foot;
        AddRoute(-64,73.94f,31,1.52f,4,true);
        AddRoute(1.45f,51,1.67f,48,6,true);
        AddRoute(88.3f,48,1.62f,52,5,true,true);
        AddRoute(46,93.94f,76,.93f,6,true);
        AddRoute(198,94.03f,168,1.02f,12,true,true);
        AddRoute(227,53,60,2.7f,5,true);
        AddRoute(304.5f,116,1.54f,29,3,true);
        AddRoute(-25,12.59f,35,1.47f,5,true);
        AddRoute(-12,34,13,1.76f,3,true,true);
        AddRoute(45.4f,22.94f,4.7f,11.3f,3,true);
        AddRoute(214.4f,-39,1.22f,51,4,true);
        AddRoute(238,-66,22,1.6f,3,true,true);
        foreach(float t in new[]{60,185,268,362,475}){
            var through=new Agent{travel=t,rate=7.6f,boulevard=true};through.Place();crowd.Add(through);
        }
        foreach(float t in new[]{84,211,313,391,489}){
            var local=new Agent{travel=t,rate=t==211||t==391?-6.2f:6.4f,boulevard=true,row=1};local.Place();crowd.Add(local);
        }
        var third=new Agent{travel=447,bus=true,rate=-6.4f};third.Place();crowd.Add(third);
        var artic=new Agent{travel=302,bus=true,articulated=true,rate=-6.4f};artic.Place();crowd.Add(artic);
        var bus=new Agent{travel=148,bus=true,rate=-6.4f};bus.Place();crowd.Add(bus);
        BuildWorld();
        if(showroom){cam.gameObject.AddComponent<AudioListener>();return;}
        if(startAtLink)car=new(139.5f,89.3f);
        BuildMission();BuildPassengers();CaptureMiruRoadSurface();BakeChart();BeginTest();
        BuildPassport();
        if(!testing||missionTest||civilianAudioCheck)InitSound();else cam.gameObject.AddComponent<AudioListener>();
        Draw(1);
        ConfigureThirdPerson(args);
        PrepareDispatch();
    }
    void Update(){
        TickDistrict();
        RefreshCivilianCall();
        ReconcileCarriedSvit();
        if(thirdPerson)SyncShoulderPointer();
    }
    void TickDistrict(){
        if(driveYard){YardFrame();return;}
        if(showroom){Catalogue();return;}
        if(testing&&Application.isBatchMode){RunTest();return;}
        var k=Keyboard.current;
        var mouse=Mouse.current;
        if(!testing)RefreshStoryGuide();
        if(!testing&&TowerInput(k)){Draw(0);Mix(Time.unscaledDeltaTime);return;}
        if(!testing&&DispatchInput(k,mouse))return;
        // No HUD/debug/atlas/gameplay command is buffered through a film.
        if(!testing&&InOpening){AdvanceOpeningInput(k,mouse);return;}
        if(k!=null&&k.hKey.wasPressedThisFrame)legend=!legend;
        if(k!=null&&k.mKey.wasPressedThisFrame||DevWarpPadMenu)ToggleCityPlan();
        if(k!=null&&k.f9Key.wasPressedThisFrame)hideHud=!hideHud;
        if(testing){RunTest();return;}
        if(devMapWarp&&hideHud)DismissCityPlan();
        if(DevWarpInput(k,mouse)){Mix(Time.unscaledDeltaTime);return;}
        if(k==null)return;
        if(!ShowDevWarpSheet&&StoryGuideInput(k)){Draw(0);Mix(Time.unscaledDeltaTime);return;}
        if(!TowerElevated&&!DepartmentRaised&&(KilnInput(k)||!KilnActive&&(ArchiveInput(k)||!ArchiveActive&&(ServiceInput(k)||!ServiceActive&&RallyInput(k))))){
            Draw(0);Mix(Time.unscaledDeltaTime);return;
        }
        if(!KilnActive&&!ArchiveActive&&!ServiceActive&&!RallyActive&&(OdvozInput(k)||(!odvoz.Active&&RanniInput(k)))){CloseGallery();PassportStep();RefreshStoryGuide();Draw(0);Mix(Time.unscaledDeltaTime);return;}
        if(!KilnActive&&!ArchiveActive&&!ServiceActive&&!RallyActive&&!TowerElevated&&!DepartmentRaised)PassportInput(k);
        bool results=job==Job.Results;
        if(results){
            if(k.rKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame){BeginJob(true);return;}
            if(k.eKey.wasPressedThisFrame)FreeRoam();
        }else interact|=k.eKey.wasPressedThisFrame;
        var c=new Controls{axes=new((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0)),brake=k.spaceKey.isPressed,shift=k.shiftKey.isPressed};
        if(results)c=new Controls{brake=true};
        float dt=Min(Time.deltaTime,.09f);
        float turn=((k.rightArrowKey.isPressed?1:0)-(k.leftArrowKey.isPressed?1:0))*dt*94;
        if(ShoulderView)ShoulderInput(ref c,k,mouse,turn);
        else {
            if(mouse!=null && mouse.rightButton.isPressed)turn+=mouse.delta.ReadValue().x*.24f;
            if(!InOpening&&!kiln.Intro&&!archive.Comparing)Orbit(turn,mouse==null?0:mouse.scroll.ReadValue().y,!results&&k.rKey.wasPressedThisFrame);
            if(!driving)c.axes=Relative(c.axes);
        }
        accumulator+=dt;
        while(accumulator>=Step){c.use=interact;interact=false;Sim(c);accumulator-=Step;}
        if(k.vKey.wasPressedThisFrame&&!k.kKey.wasPressedThisFrame&&!k.eKey.wasPressedThisFrame&&!k.mKey.wasPressedThisFrame)
            ToggleCarriedSvit();
        Draw(dt);if(!TowerElevated&&!DepartmentRaised)GalleryFrame(k,mouse);
        Mix(dt);
    }
}
