using UnityEngine;
using UnityEngine.InputSystem;
using Zlin.Story;
using Zlin.Atmosphere;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
using Beat=Zlin.Story.Kotelna.Beat;
using Cargo=Zlin.Story.Kotelna.Cargo;

public partial class District {
    readonly Kotelna kiln=new();
    static readonly V kilnEntry=new(116.22f,250.95f),kilnIntake=new(122.43f,251.32f),
        kilnBench=new(123.82f,254.82f),kilnHouse=new(123.58f,263.51f),kilnSeveral=new(123.48f,257.54f),
        kilnReceiver=new(137.18f,255.98f),kilnExit=new(139.25f,258.43f);
    static readonly Rect kilnYard=new(114.1f,246.77f,26.8f,21.21f),
        kilnWet=new(127.71f,252.65f,2.38f,2.25f);
    // Floors, scenery and crossings are authored together in KotelnaSet.
    // The dry catwalk gap is 1.08m wide: a folder tray fits, the large box does not.
    static readonly Rect[] kilnWalls={
        new(117.72f,247.22f,.20f,2.0f),new(117.72f,252.53f,.20f,14.61f),
        new(117.72f,247.22f,22.17f,.20f),new(117.72f,266.96f,22.17f,.20f),
        new(139.69f,247.22f,.20f,9.78f),new(139.69f,259.9f,.20f,7.26f),
        new(128.42f,247.22f,.29f,5.48f),new(128.42f,254.86f,.29f,2.14f),
        new(128.42f,258.08f,.29f,5.25f),
        new(119.58f,252.31f,5.86f,1.08f),new(121.87f,255.51f,2.27f,.74f),
        new(121.32f,257.05f,1.37f,1.17f),new(121.35f,262.91f,1.33f,1.18f),
        new(137.62f,253.55f,1.23f,1.29f)
    };
    float kilnOldFacing,kilnOldStride,kilnSpill,kilnEntryView,kilnElapsed,kilnTransfer;
    V kilnHome,kilnVelocity;
    double kilnOldHour;
    bool kilnOldPause;
    AtmosphereDirector kilnSky;
    readonly System.Collections.Generic.List<Agent> kilnHidden=new();
    bool KilnActive=>kiln.Active;
    bool KilnCanStart=>StoryGuideFree&&!paused&&!atlasOpen&&!driving&&!below&&!Inside&&Level==0&&patrol==null&&!WaitingForPatrol&&D(foot,kilnEntry)<2.6f;
    float KilnRadius=>kiln.Stage==Beat.Carry&&kiln.Load==Cargo.House?.59f:.33f;
    V KilnShelf(Cargo load)=>load==Cargo.House?kilnHouse:kilnSeveral;

    bool KilnWalkable(V p,float r){
        if(!kilnYard.Contains(p)||Solid(p,r)||HitsRide(p,r)||kiln.Closed&&Hits(p,r,kilnWet))return false;
        foreach(var wall in kilnWalls)if(Hits(p,r,wall))return false;
        return true;
    }
    bool KilnSiteReady(){
        if(!KilnWalkable(foot,.38f))return false;
        // Don't erase parked cars or world geometry to stage the memory.
        for(float x=117.77f;x<139.89f;x+=.74f)
        for(float z=247.25f;z<267.16f;z+=.74f)
            if(Solid(new V(x,z),.38f)||HitsRide(new V(x,z),.70f))return false;
        return true;
    }
    bool StartKiln(){
        if(!KilnCanStart)return false;
        if(!KilnSiteReady()){Warn("U výdejního dvora není volno.");return false;}
        if(!kiln.Begin(nocni.LastHandover))return false;
        kilnHome=foot;kilnOldFacing=facing;kilnOldStride=stride;
        kilnSpill=kilnElapsed=kilnTransfer=0;kilnEntryView=1;
        kilnVelocity=velocity=walkMotion=V.zero;interact=atlasOpen=false;offer=null;
        kilnSky=AtmosphereDirector.Active;
        if(kilnSky){
            kilnOldHour=kilnSky.ClockHour;kilnOldPause=kilnSky.paused;
            kilnSky.paused=true;kilnSky.SetTime(5+51.0/60);
        }
        foreach(var a in crowd)if(a.person&&kilnYard.Contains(a.p)){
            kilnHidden.Add(a);
            if(a.walker!=null&&a.walker.root)a.walker.root.gameObject.SetActive(false);
        }
        ShowKiln(true);
        Note("KOTELNA intake opened");
        return true;
    }
    void LeaveKiln(bool finish){
        if(!KilnActive||finish&&!kiln.Finish())return;
        if(!finish)kiln.Cancel();
        ShowKiln(false);
        foreach(var a in kilnHidden)if(a.walker!=null&&a.walker.root)a.walker.root.gameObject.SetActive(true);
        kilnHidden.Clear();
        if(kilnSky){
            kilnSky.SetTime(kilnOldHour);kilnSky.paused=kilnOldPause;
        }
        kilnSky=null;
        if(!finish||!CheckpointReachable(foot)){
            foot=kilnHome;facing=kilnOldFacing;stride=kilnOldStride;
        }
        kilnVelocity=velocity=walkMotion=V.zero;
        interact=atlasOpen=false;kilnEntryView=1;
        if(hero!=null)hero.ready=false;
        SnapView();
        Warn(finish?"Kotelna · doklady jsou v suchu":"Kotelna · zpátky u výdeje");
        Note(finish?$"KOTELNA saved {kiln.LastLoad}":"KOTELNA returned early");
    }

    bool KilnAt(V p,float range=1.48f)=>D(foot,p)<range;
    bool AssistKiln(){
        if(!KilnAt(kilnIntake)||!kiln.HoldTray())return false;
        Play2D("ui.confirm",.45f);
        return true;
    }
    bool KilnInput(Keyboard k){
        if(!KilnActive)return k.lKey.wasPressedThisFrame&&StartKiln();
        bool use=k.eKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame;
        if(k.backspaceKey.wasPressedThisFrame)LeaveKiln(false);
        else if(kiln.Intro&&(use||k.spaceKey.wasPressedThisFrame))kiln.Reveal();
        else if(kiln.Talking&&use)kiln.Next();
        else if(kiln.Talking&&k.spaceKey.wasPressedThisFrame)kiln.Skip();
        else if(k.fKey.wasPressedThisFrame&&AssistKiln()){}
        else return false;
        interact=false;accumulator=0;
        return true;
    }

    void KilnUse(){
        switch(kiln.Stage){
            case Beat.Intake when KilnAt(kilnIntake):
                var lift=kiln.Catch();
                if(lift==Kotelna.Lift.Taken)Play2D("parcel.pickup",.64f);
                else if(lift==Kotelna.Lift.Miss)Play2D("ui.tick",.33f);
                break;
            case Beat.Bench when KilnAt(kilnBench):
                if(kiln.HandTray()){kilnSpill=2.1f;Play2D("parcel.handoff",.58f);}
                break;
            case Beat.Pick:
                if(KilnAt(kilnHouse)&&KilnWalkable(foot,.59f)&&kiln.Pick(Cargo.House)||KilnAt(kilnSeveral)&&kiln.Pick(Cargo.Several))
                    Play2D("parcel.pickup",.64f);
                break;
            case Beat.Carry:
                if(KilnAt(kilnReceiver)&&kiln.Deliver())Play2D("parcel.handoff",.65f);
                else if(KilnAt(KilnShelf(kiln.Load))&&kiln.PutBack())Play2D("ui.tick",.39f);
                break;
            case Beat.Exit when KilnAt(kilnExit):
                LeaveKiln(true);break;
        }
    }
    void KilnStep(Controls c){
        if(paused)return;
        bool ready=kiln.InReach;
        kiln.Tick(Step);
        kilnElapsed+=Step;kilnSpill=Max(0,kilnSpill-Step);
        if(kiln.Closed)kilnTransfer+=Step;
        if(kiln.Stage==Beat.Intake&&kiln.InReach&&!ready)Play2D("seat.rail",.47f);
        if(!kiln.Intro&&!kiln.Talking&&c.use)KilnUse();
        if(!KilnActive)return;
        if(kiln.Intro||kiln.Talking){
            kilnVelocity=velocity=walkMotion=V.zero;return;
        }
        float pace=kiln.Stage==Beat.Carry&&kiln.Load==Cargo.House?2.36f:kiln.Holding?(c.shift?4.1f:3.1f):c.shift?6.4f:3.35f;
        kilnVelocity=V.MoveTowards(kilnVelocity,c.axes.normalized*pace,Step*32);
        var old=foot;
        V x=foot+new V(kilnVelocity.x*Step,0);
        if(KilnWalkable(x,KilnRadius))foot=x;
        V z=foot+new V(0,kilnVelocity.y*Step);
        if(KilnWalkable(z,KilnRadius))foot=z;
        walkMotion=velocity=(foot-old)/Step;
        if(kilnVelocity.sqrMagnitude>.02f)facing=MoveTowardsAngle(facing,Angle(kilnVelocity),Step*720);
        stride+=D(old,foot)*4.3f;
    }
}
