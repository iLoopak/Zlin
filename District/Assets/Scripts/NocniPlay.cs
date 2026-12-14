using UnityEngine;
using UnityEngine.InputSystem;
using Zlin.Story;
using Zlin.Atmosphere;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
using NightRun=Zlin.Story.Nocni.Beat;
using Choice=Zlin.Story.Nocni.Receipt;

public partial class District {
    readonly Nocni nocni=new();
    const float serviceStart=47.5f, serviceWait=16.5f, serviceFault=-9.2f, serviceEnd=-44f;
    const float serviceDeck=.78f;
    static V ServiceDoor(float x)=>new(x-7.72f,BusZ(x-7.72f)+2.65f);
    static V ServiceEntry=>ServiceDoor(serviceStart);
    static V ServiceDesk=>ServiceDoor(serviceEnd)+new V(-3.2f,1.1f);
    static V ServiceLine(float x)=>new(x,BusZ(x));
    float serviceX,serviceSpeed,serviceFade,serviceWalk,serviceSignalHit;
    V serviceHome,serviceLocal,serviceV;
    float serviceHeading,serviceOldFacing,serviceOldStride;
    AtmosphereDirector serviceSky;
    double serviceOldHour;
    bool serviceOldPause;
    readonly System.Collections.Generic.List<Agent> serviceHidden=new();
    bool ServiceActive=>nocni.Active;
    bool ServiceAboard=>nocni.Aboard;
    bool ServiceCanStart=>!KilnActive&&!ArchiveActive&&!ServiceActive&&!RallyActive&&!odvoz.Active&&!ranni.Active&&!StoryTalking&&!paused&&!atlasOpen&&
        !driving&&!below&&!Inside&&!PassActive&&!gallery.active&&job==Job.None&&Level==0&&patrol==null&&!WaitingForPatrol&&
        D(foot,ServiceEntry)<2.9f;
    bool ServiceAtDesk=>nocni.Stage==NightRun.Handoff&&D(foot,ServiceDesk)<2.2f;
    bool ServiceAtRear=>serviceLocal.y<=-5.67f;
    bool ServiceAtCab=>serviceLocal.y>=5.17f;
    bool ServiceAtDoor=>serviceLocal.y>=6.16f;
    float ServiceYaw=>Angle(ServiceLine(serviceX-4)-ServiceLine(serviceX+4));
    V ServicePoint(V local){
        V d=F(ServiceYaw);
        return ServiceLine(serviceX)+d*local.y+Right(d)*local.x;
    }

    bool ServiceSiteReady(){
        if(Solid(ServiceDoor(serviceStart),.42f)||Solid(ServiceDoor(serviceEnd),.42f)||Solid(ServiceDesk,.42f))return false;
        for(float x=serviceEnd-9;x<serviceStart+9;x+=.6f){
            V p=ServiceLine(x);
            if(Solid(p,1.32f)||HitsRide(p,1.32f))return false;
        }
        return true;
    }

    bool StartService(){
        if(!ServiceCanStart)return false;
        if(!ServiceSiteReady()){Warn("U zastávky není volná výluka.");return false;}
        if(!nocni.Begin(rally.LastReply,archive.LastRecipient))return false;
        serviceX=serviceStart;
        serviceSpeed=serviceFade=serviceWalk=0;
        serviceSignalHit=0;
        serviceHome=foot;serviceOldFacing=facing;serviceOldStride=stride;
        serviceLocal=serviceV=velocity=V.zero;
        interact=atlasOpen=false;offer=null;
        serviceSky=AtmosphereDirector.Active;
        if(serviceSky){
            serviceOldHour=serviceSky.ClockHour;serviceOldPause=serviceSky.paused;
            serviceSky.paused=true;serviceSky.SetTime(1+38.0/60);
        }
        foreach(var a in crowd){
            bool route=a.p.x>serviceEnd-22&&a.p.x<serviceStart+22&&Abs(a.p.y-BusZ(a.p.x))<(a.person?4.5f:7.6f);
            if(!route)continue;
            serviceHidden.Add(a);
            var model=a.person?a.walker?.root:a.model;
            if(model)model.gameObject.SetActive(false);
        }
        ShowService(true);
        Note("NOCNI 01:38 · night service");
        return true;
    }

    void LeaveService(bool finish){
        if(!ServiceActive||finish&&!nocni.Finish())return;
        if(!finish)nocni.Cancel();
        ShowService(false);
        foreach(var a in serviceHidden){
            var model=a.person?a.walker?.root:a.model;
            if(model)model.gameObject.SetActive(true);
        }
        serviceHidden.Clear();
        if(serviceSky){
            serviceSky.SetTime(serviceOldHour);serviceSky.paused=serviceOldPause;
        }
        serviceSky=null;
        V end=ServiceDoor(serviceEnd);
        if(!finish||!CheckpointReachable(foot))foot=finish&&CheckpointReachable(end)?end:serviceHome;
        facing=finish?12:serviceOldFacing;
        stride=finish?0:serviceOldStride;
        velocity=serviceV=V.zero;
        interact=atlasOpen=false;serviceFade=0;
        if(hero!=null)hero.ready=false;
        SnapView();
        Warn(finish?"Další příběh · Kotelna (L), výdejní dvůr na Svitu":"Noční služební · zpátky na zastávku");
        Note(finish?$"NOCNI handover {nocni.LastHandover}":"NOCNI returned early");
    }

    bool ServiceChoose(bool first){
        if(!ServiceActive||nocni.Speaking)return false;
        if(nocni.Stage==NightRun.Ask)return nocni.Ask(first?Nocni.Memory.Height:Nocni.Memory.Picture);
        if(!ServiceAtDesk)return false;
        return nocni.Deliver(first?Choice.AtAtlas:Choice.ThroughIva);
    }

    bool ServiceAssist()=>ServiceAboard&&ServiceAtCab&&nocni.Assist();

    bool ServiceInput(Keyboard k){
        if(!ServiceActive)return k.nKey.wasPressedThisFrame&&StartService();
        if(k.backspaceKey.wasPressedThisFrame)LeaveService(false);
        else if(nocni.Speaking){
            if(k.spaceKey.wasPressedThisFrame)nocni.Skip();
            else if(k.eKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame)nocni.Next();
            else return false;
        }else if(k.fKey.wasPressedThisFrame&&ServiceAssist()){}
        else if((k.digit1Key.wasPressedThisFrame||k.digit2Key.wasPressedThisFrame)&&
            ServiceChoose(k.digit1Key.wasPressedThisFrame)){}
        else return false;
        interact=false;accumulator=0;
        return true;
    }

    void ServiceStep(Controls c){
        if(paused)return;
        serviceFade=Max(0,serviceFade-Step);serviceSignalHit=MoveTowards(serviceSignalHit,0,2*Step);
        if(!nocni.Speaking&&serviceFade<=0&&c.use){
            if(nocni.Stage==NightRun.Stop&&D(foot,ServiceEntry)<2.9f&&nocni.Board()){
                serviceLocal=new V(.14f,6.53f);serviceHeading=180;serviceFade=.79f;
                serviceWalk=0;
                if(hero!=null)hero.ready=false;
                Play2D("trolley.doors",.55f);
                SnapView();
            }else if(ServiceAtRear&&nocni.PickUp()){
                ServiceClick("parcel.pickup",.54f);
            }else if(ServiceAtCab&&nocni.AtCab()){
                ServiceClick("parcel.handoff",.58f);
            }else if(nocni.Stage==NightRun.Test&&ServiceAtCab){
                var tap=nocni.Signal();
                serviceSignalHit=tap==Nocni.Tap.Read?1:tap==Nocni.Tap.Early?-1:0;
                if(tap!=Nocni.Tap.Ignored)ServiceClick(tap==Nocni.Tap.Read?"seat.rail":"ui.tick",.46f);
            }else if(ServiceAtDoor&&nocni.Alight()){
                foot=ServiceDoor(serviceEnd);
                facing=12;serviceFade=.75f;serviceV=velocity=V.zero;
                if(hero!=null)hero.ready=false;
                Play2D("trolley.doors",.55f);SnapView();
            }else if(nocni.Stage==NightRun.Final){LeaveService(true);return;}
        }
        float target=nocni.Stage switch {
            NightRun.Rear or NightRun.Cab or NightRun.Ask=>serviceWait,
            NightRun.Coast when !nocni.Speaking=>serviceFault,
            NightRun.Out=>serviceEnd,
            _=>serviceX
        };
        bool moves=serviceX>target+.003f&&serviceFade<=0;
        serviceSpeed=MoveTowards(serviceSpeed,moves?Min(5.2f,Sqrt(3.2f*(serviceX-target))):0,Step*2.7f);
        if(moves)serviceX=Max(target,serviceX-serviceSpeed*Step);
        if(nocni.Stage==NightRun.Coast&&serviceX<=serviceFault+.01f&&nocni.Outage()){
            ServiceClick("radio.static",.18f);
        }
        if(nocni.Stage==NightRun.Out&&serviceX<=serviceEnd+.01f&&nocni.Arrive())Play2D("trolley.chime",.48f);
        nocni.Step(Step);

        if(nocni.Aboard){
            V d=F(ServiceYaw);
            bool walkingAllowed=!nocni.Speaking&&!nocni.Deciding&&serviceFade<=0;
            V axes=walkingAllowed?new V(V.Dot(c.axes,Right(d)),V.Dot(c.axes,d)).normalized:V.zero;
            serviceV=V.MoveTowards(serviceV,axes*2.36f,Step*14);
            V start=serviceLocal;
            if(walkingAllowed){
                serviceLocal+=serviceV*Step;
                serviceLocal=new V(Clamp(serviceLocal.x,-.415f,.415f),Clamp(serviceLocal.y,-7.2f,7.36f));
                if(serviceV.sqrMagnitude>.02f)serviceHeading=MoveTowardsAngle(serviceHeading,Angle(serviceV),500*Step);
            }
            serviceWalk+=D(start,serviceLocal);
            foot=ServicePoint(serviceLocal);
            facing=ServiceYaw+serviceHeading;
            velocity=V.zero;
        }else if(nocni.Stage==NightRun.Handoff&&!nocni.Speaking&&serviceFade<=0){
            MoveOnFoot(c,c.shift?6.4f:3.35f);
            if(D(foot,ServiceDesk)>26)LeaveService(false);
        }else velocity=V.zero;
    }

    void ServiceClick(string cueName,float gain)=>Play2D(cueName,gain);
}
