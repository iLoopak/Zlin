using UnityEngine;
using UnityEngine.InputSystem;
using Zlin.Story;
using Zlin.Atmosphere;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
using WashBeat=Zlin.Story.Mycka.Beat;
using WashTo=Zlin.Story.Mycka.Recipient;

public partial class District {
    readonly Mycka archive=new();
    static readonly V archiveEntry=new(161.55f,252.95f),archiveGate=new(164.8f,253.25f),
        archiveFolder=new(167.2f,252.64f),archiveCompare=new(175.31f,259.77f),archiveProof=new(179.43f,262.92f),
        archivePatrik=new(181.07f,252.93f),archivePhone=new(181.92f,261.23f),
        archiveEast=new(182.65f,255.58f),archiveWest=new(164.87f,253.12f);
    static readonly Rect archiveBounds=new(158.65f,246.25f,26.8f,21.56f);
    static readonly Rect[] archiveWalls={
        new(163.96f,248.48f,.23f,2.88f),new(163.96f,254.82f,.23f,11.27f),
        new(163.96f,248.48f,19.69f,.22f),new(163.96f,265.91f,19.69f,.23f),
        new(183.47f,248.48f,.24f,5.55f),new(183.47f,257.24f,.24f,8.9f),
        new(166.41f,251.01f,2.45f,.73f),new(169.72f,255.25f,9.79f,2.29f),
        new(174.21f,260.61f,2.36f,.81f),new(178.02f,263.76f,3.05f,1.05f),
        new(181.95f,261.86f,1.21f,1.82f)
    };
    float archiveLook,archivePulse,archiveOldHeading,archiveOldStride,archiveEntryView;
    V archiveOldSpot,archiveVelocity;
    double archiveOldHour;
    bool archiveOldPause;
    AtmosphereDirector archiveSky;
    AudioSource archiveDrip;
    readonly System.Collections.Generic.List<Agent> archiveHidden=new();
    bool ArchiveActive=>archive.Active;

    bool ArchiveCanStart=>!KilnActive&&!ArchiveActive&&!ServiceActive&&!RallyActive&&!odvoz.Active&&!ranni.Active&&!StoryTalking&&!paused&&!atlasOpen&&
        !driving&&!below&&!Inside&&!PassActive&&!gallery.active&&job==Job.None&&Level==0&&patrol==null&&!WaitingForPatrol&&
        D(foot,archiveEntry)<2.75f;
    bool InArchive(V p,float r=.33f){
        if(!archiveBounds.Contains(p)||Solid(p,r)||HitsRide(p,r))return false;
        foreach(var wall in archiveWalls)if(Hits(p,r,wall))return false;
        return true;
    }
    bool ArchiveSiteReady(){
        // Never add a wall, remove an object, or remodel the actual square.
        // Leave the available preview closed if a vehicle was parked through it.
        for(float x=163.8f;x<=183.9f;x+=.75f)
        for(float z=248.5f;z<=266.4f;z+=.75f)
            if(Solid(new V(x,z),.42f)||HitsRide(new V(x,z),.74f))return false;
        return InArchive(foot,.4f);
    }
    V ArchiveGoal=>archive.Stage switch{
        WashBeat.Door=>archiveGate,
        WashBeat.Folder=>archiveFolder,
        WashBeat.Align=>archiveCompare,
        WashBeat.Proof or WashBeat.Decide=>archiveProof,
        WashBeat.Recipient=>archive.SendTo==WashTo.Patrik?archivePatrik:archivePhone,
        _=>archive.SendTo==WashTo.Patrik?archiveWest:archiveEast
    };
    bool ArchiveNear=>D(foot,ArchiveGoal)<1.9f;

    void ArriveAtArchiveDemo(){
        foot=archiveEntry;facing=94;SnapView();
        archiveEntryView=1;
    }

    void ArchiveEntryCamera(float dt,float streetLift){
        if(archiveEntryView<=0)return;
        // The plaza is between the tall 14 and 15 slabs. Regular Follow
        // eases its roof clearance, so a fresh jump at low pitch starts
        // inside a façade. Frame the doorway above the gap on that draw.
        // Keep the player's normal orbit heading and movement axes.
        if(!ArchiveActive||archive.Stage!=WashBeat.Door)
            archiveEntryView=MoveTowards(archiveEntryView,0,dt*2);
        if(archiveEntryView<=0)return;
        float weight=SmoothStep(0,1,archiveEntryView);
        var aim=Ground(V.Lerp(foot,new V(169.1f,255.6f),.51f),.69f);
        var rotation=Quaternion.Euler(71,bearing,0);
        float reach=Clamp(27*magnification,22,32);
        var eye=aim-rotation*Vector3.forward*reach;
        cam.transform.SetPositionAndRotation(Vector3.Lerp(cam.transform.position,eye,weight),
            Quaternion.Slerp(cam.transform.rotation,rotation,weight));
        cam.fieldOfView=Lerp(cam.fieldOfView,38,weight);
        Shader.SetGlobalFloat("_Lift",Lerp(streetLift,0,weight));
    }

    bool StartArchive(){
        if(!ArchiveCanStart)return false;
        if(!ArchiveSiteReady()){Warn("U servisního boxu není volno.");return false;}
        if(!archive.Begin(rally.LastReply))return false;
        archiveOldSpot=foot;archiveOldHeading=facing;archiveOldStride=stride;
        archiveLook=archivePulse=0;archiveEntryView=1;
        archiveVelocity=velocity=V.zero;interact=atlasOpen=false;offer=null;
        archiveSky=AtmosphereDirector.Active;
        if(archiveSky){
            archiveOldHour=archiveSky.ClockHour;archiveOldPause=archiveSky.paused;
            archiveSky.paused=true;archiveSky.SetTime(22.73);
        }
        foreach(var a in crowd)if(a.person&&archiveBounds.Contains(a.p)){
            archiveHidden.Add(a);
            if(a.walker!=null&&a.walker.root)a.walker.root.gameObject.SetActive(false);
        }
        ShowArchive(true);
        Note("MYCKA opened wash inventory");
        return true;
    }

    void LeaveArchive(bool finish){
        if(!ArchiveActive||finish&&!archive.Finish())return;
        if(!finish)archive.Cancel();
        if(archiveDrip&&archiveDrip.clip&&archiveDrip.clip.name=="amb.drips")archiveDrip.Stop();
        archiveDrip=null;
        ShowArchive(false);
        foreach(var a in archiveHidden)if(a.walker!=null&&a.walker.root)a.walker.root.gameObject.SetActive(true);
        archiveHidden.Clear();
        if(archiveSky){archiveSky.SetTime(archiveOldHour);archiveSky.paused=archiveOldPause;}
        archiveSky=null;
        foot=archiveOldSpot;facing=archiveOldHeading;stride=archiveOldStride;
        archiveVelocity=velocity=V.zero;interact=atlasOpen=false;
        if(hero!=null)hero.ready=false;
        SnapView();
        // The restore is also a positional snap. Shelter its first frame,
        // then let the usual roaming camera take over again.
        archiveEntryView=1;
        Warn(finish?"Další příběh · Noční služební (N), zastávka u 21":"Myčka · zpátky na Svitu");
        Note(finish?$"MYCKA first shown to {archive.LastRecipient}":"MYCKA returned early");
    }

    bool ArchiveAccept(){
        if(!archive.Comparing)return false;
        if(!archive.Check()){Play2D("ui.tick",.33f);return false;}
        archivePulse=2.65f;
        Play2D("seat.rail",.61f);
        archiveDrip=Shot("amb.drips",.37f,Ground(new V(175.6f,256.7f),1.2f),.68f,3);
        Note("MYCKA found ledger impression; wash lights change");
        return true;
    }
    bool ArchiveChoose(bool first)=>ArchiveNear&&archive.Choose(first?WashTo.Patrik:WashTo.Jindra);
    bool ArchiveInput(Keyboard k){
        if(!ArchiveActive)return (k.yKey.wasPressedThisFrame||k.zKey.wasPressedThisFrame)&&StartArchive();
        if(k.backspaceKey.wasPressedThisFrame){
            if(archive.Comparing)archive.BackFromTable();
            else LeaveArchive(false);
        }else if(archive.Talking){
            if(k.spaceKey.wasPressedThisFrame)archive.Skip();
            else if(k.eKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame)archive.Next();
            else return false;
        }else if(archive.Comparing){
            if(k.digit1Key.wasPressedThisFrame)archive.Inspect(0);
            else if(k.digit2Key.wasPressedThisFrame)archive.Inspect(1);
            else if(k.digit3Key.wasPressedThisFrame)archive.Inspect(2);
            else if(k.leftArrowKey.wasPressedThisFrame||k.aKey.wasPressedThisFrame){archive.Slide(-1);Play2D("ui.tick",.29f);}
            else if(k.rightArrowKey.wasPressedThisFrame||k.dKey.wasPressedThisFrame){archive.Slide(1);Play2D("ui.tick",.29f);}
            else if(k.fKey.wasPressedThisFrame)archive.AskIva();
            else if(k.eKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame)ArchiveAccept();
            else return false;
        }else if((k.digit1Key.wasPressedThisFrame!=k.digit2Key.wasPressedThisFrame)&&ArchiveChoose(k.digit1Key.wasPressedThisFrame)){}
        else return false;
        interact=false;accumulator=0;
        return true;
    }

    void ArchiveStep(Controls c){
        if(paused)return;
        archiveLook+=Step;
        archivePulse=Max(0,archivePulse-Step);
        if(archive.Talking||archive.Comparing||archive.Stage==WashBeat.Decide){archiveVelocity=velocity=V.zero;return;}
        if(c.use&&ArchiveNear){
            switch(archive.Stage){
                case WashBeat.Door:
                    if(archive.Enter())Play2D("door.open",.48f);
                    break;
                case WashBeat.Folder:
                    if(archive.TakeFolder())Play2D("parcel.pickup",.64f);
                    break;
                case WashBeat.Align:
                    if(archive.Compare())Play2D("ui.tick",.47f);
                    break;
                case WashBeat.Proof:
                    if(archive.FindProof())Play2D("parcel.handoff",.52f);
                    break;
                case WashBeat.Recipient:
                    if(archive.Send())Play2D("ui.confirm",.48f);
                    break;
                case WashBeat.Exit:
                    LeaveArchive(true);return;
            }
        }
        if(archive.Talking||archive.Comparing||archive.Stage==WashBeat.Decide){archiveVelocity=velocity=V.zero;return;}
        // This temporary replay lives over the normal paving, not in the live
        // car/traffic simulation; use the existing static contacts plus its set.
        float pace=c.shift?(archive.HasFolder?4.7f:6.4f):3.35f;
        archiveVelocity=V.MoveTowards(archiveVelocity,c.axes.normalized*pace,Step*32);
        V old=foot;
        var x=foot+new V(archiveVelocity.x*Step,0);
        if(InArchive(x))foot=x;
        var z=foot+new V(0,archiveVelocity.y*Step);
        if(InArchive(z))foot=z;
        velocity=archiveVelocity;
        if(velocity.sqrMagnitude>.02f)facing=MoveTowardsAngle(facing,Angle(velocity),Step*720);
        stride+=D(old,foot)*4.3f;
    }
}
