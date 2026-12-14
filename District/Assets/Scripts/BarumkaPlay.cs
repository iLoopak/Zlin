using UnityEngine;
using UnityEngine.InputSystem;
using Zlin.Story;
using Zlin.Atmosphere;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
using Beat=Zlin.Story.Barumka.Beat;
using Approach=Zlin.Story.Barumka.Route;
using Answer=Zlin.Story.Barumka.Answer;

public partial class District {
    readonly Barumka rally=new();
    static readonly V rallyEntry=new(735f,191.6f), rallyBox=new(738f,192.1f), rallyZanka=new(736.6f,185.6f);
    static readonly V rallyFront=new(752.6f,198.8f), rallyBack=new(771f,180.8f), rallyView=new(765f,201.15f);
    static readonly V rallyPA=new(767f,202f), rallyAudience=new(749f,199f);
    static readonly Rect rallyTheatre=new(725,173,63,59), rallyLane=new(733f,203.5f,50f,7.8f);
    // Closed rectangle for cars plus the stall row. Doors face south; both public routes stay outside.
    static readonly Rect[] rallyFurniture={
        rallyLane,new(745.1f,184.2f,17.4f,8.3f),new(737.35f,192.65f,3.8f,1.34f),
        new(770.4f,179.1f,3.7f,.73f),new(764.05f,202f,3.4f,.82f)
    };
    static readonly V[] rallySpectators={
        new(742.6f,200.3f),new(745.4f,201.4f),new(747.12f,199.4f),new(748.67f,201.33f),
        new(751.3f,201.68f),new(755.2f,201.5f),new(757.21f,201.04f),new(759.2f,201.41f)
    };
    V rallyHome;
    float rallyFacing,rallyStride,rallyWind;
    bool RallyActive=>rally.Active;
    AtmosphereDirector rallySky;
    double rallyHour;
    bool rallySkyPaused;
    AudioSource rallyPAOnce;
    AudioSource rallyTapOnce;
    AudioSource rallyMemoryOnce,rallyPalmOnce,rallyPlayOnce;
    bool rallyPalmStarted;
    readonly System.Collections.Generic.List<Agent> rallyHidden=new();

    bool RallyCanStart=>!KilnActive&&!ArchiveActive&&!ServiceActive&&!RallyActive&&!ranni.Active&&!odvoz.Active&&!StoryTalking&&!paused&&!atlasOpen&&
        !driving&&!below&&!Inside&&!PassActive&&!gallery.active&&job==Job.None&&Level==0&&patrol==null&&!WaitingForPatrol&&
        AtRally(rallyEntry,3.1f);
    bool AtRally(V p,float distance=1.8f)=>D(foot,p)<=distance;
    bool RallyBlocked(V p,float radius){
        foreach(var b in rallyFurniture)if(Hits(p,radius,b))return true;
        foreach(var a in rallySpectators)if(D(p,a)<radius+.33f)return true;
        return D(p,rallyZanka)<radius+.34f||D(p,rallyFront+new V(0,.82f))<radius+.31f||
            D(p,rallyBack+new V(.85f,.1f))<radius+.31f||D(p,rallyPA)<radius+.34f;
    }

    bool RallySiteReady(){
        foreach(var p in new[]{rallyEntry,rallyBox,rallyFront,rallyBack,rallyView,rallyZanka}){
            if(Solid(p,.42f)||HitsRide(p,.48f))return false;
        }
        foreach(var p in RallySweep()){
            if(Solid(p,1.15f)||HitsRide(p,1.3f))return false;
        }
        return !RallyBlocked(foot,.4f);
    }

    bool StartRally(){
        if(!RallyCanStart)return false;
        if(!RallySiteReady()){Warn("U stánku není volno. Uvolni náměstí.");return false;}
        if(!rally.Begin(odvoz.Settled?odvoz.SawProgramme:storyTrail.Programme))return false;
        rallyHome=foot;rallyFacing=facing;rallyStride=stride;rallyWind=0;
        velocity=V.zero;interact=false;atlasOpen=false;offer=null;
        StopRallyVoice(ref rallyMemoryOnce,"rally.memory");
        rallyPalmStarted=false;
        rallySky=AtmosphereDirector.Active;
        if(rallySky){
            rallyHour=rallySky.ClockHour;rallySkyPaused=rallySky.paused;
            rallySky.paused=true;rallySky.SetTime(19.9);
        }
        foreach(var a in crowd)if(a.person&&rallyTheatre.Contains(a.p)){
            rallyHidden.Add(a);
            if(a.walker!=null&&a.walker.root)a.walker.root.gameObject.SetActive(false);
        }
        ShowRally(true);
        Note("BARUMKA entered 14 August memory");
        return true;
    }

    void LeaveRally(bool finish){
        if(!RallyActive||finish&&!rally.Finish())return;
        if(!finish)rally.Close();
        RallyMixState(false,false,rallyPA,rallyAudience,-1,0,V.zero);
        StopRallyVoice(ref rallyPAOnce,"rally.pa");
        StopRallyVoice(ref rallyTapOnce,"rally.tap");
        StopRallyVoice(ref rallyPalmOnce,"rally.palm");
        StopRallyVoice(ref rallyPlayOnce,"rally.pass.1");
        if(finish)rallyMemoryOnce=Shot("rally.memory",.58f,Vector3.zero,0,1);
        ShowRally(false);
        foreach(var a in rallyHidden)if(a.walker!=null&&a.walker.root)a.walker.root.gameObject.SetActive(true);
        rallyHidden.Clear();
        if(rallySky){
            rallySky.SetTime(rallyHour);rallySky.paused=rallySkyPaused;
        }
        rallySky=null;
        foot=rallyHome;facing=rallyFacing;stride=rallyStride;velocity=V.zero;
        interact=atlasOpen=false;
        SnapView();
        Warn(finish?"Další příběh · Myčka (Y), servisní box na Svitu":"Barumka · zpátky na náměstí");
        Note(finish?$"BARUMKA reply {rally.LastReply}":"BARUMKA returned early");
    }

    static void StopRallyVoice(ref AudioSource shot,string clip){
        if(shot&&shot.clip&&shot.clip.name==clip)shot.Stop();
        shot=null;
    }

    // One fixed-step fence simulation; it does not advance traffic, jobs, clock,
    // free-roam damage or your original position while in the memory.
    void RallyStep(Controls c){
        if(paused)return;
        if(rally.Talking){velocity=V.zero;return;}
        if(rally.ReadLength>0&&!rallyPalmStarted){
            rallyPalmStarted=true;
            rallyPalmOnce=Shot("rally.palm",.46f,Vector3.zero,0);
        }
        if(c.use){
            if(rally.Stage==Beat.PickUp&&AtRally(rallyBox)&&rally.TakeMic()){
                Play2D("parcel.pickup",.54f);velocity=V.zero;
            }else if(rally.Stage==Beat.Carry){
                Approach side=AtRally(rallyFront)?Approach.Crowd:AtRally(rallyBack)?Approach.Quiet:Approach.None;
                if(rally.Deliver(side)){rallyWind=0;velocity=V.zero;}
            }else if(rally.Stage==Beat.Fence&&AtRally(rallyView,2.4f)&&rally.Watch()){
                rallyPAOnce=Shot("rally.pa",.48f,Ground(rallyPA,2.1f),.8f,2,1,6,70);
            }else if(rally.Stage==Beat.Listen&&AtRally(rallyView,2.4f)){
                if(rally.Compare())StopRallyVoice(ref rallyPlayOnce,"rally.pass.1");
            }
            else if(rally.Stage==Beat.Return){
                LeaveRally(true);return;
            }
        }
        if(!rally.Talking&&rally.Stage!=Beat.Response&&rally.ReadLength<=0){
            MoveOnFoot(c,c.shift?(rally.HeldMic?4.7f:6.4f):3.35f);
            if(!rallyTheatre.Contains(foot)){
                LeaveRally(false);return;
            }
        }else velocity=V.zero;
        int previous=rally.Pass;
        var beat=rally.Stage;
        rally.Step(Step);
        if(rally.Pass>=0&&rally.Pass!=previous)Note($"BARUMKA pass {rally.Pass+1}");
        if(beat==Beat.Run&&rally.Stage==Beat.Listen)rallyWind=1;
    }

    bool RallyChoose(int n){
        if(!RallyActive||rally.Talking)return false;
        if(rally.Stage==Beat.Listen&&AtRally(rallyView,2.4f)&&rally.Listen(n==2)){
            StopRallyVoice(ref rallyPlayOnce,"rally.pass.1");
            if(n==1)rallyPlayOnce=Shot("rally.pass.1",.44f,Vector3.zero,0);
            StopRallyVoice(ref rallyTapOnce,"rally.tap");
            rallyTapOnce=Shot("rally.tap",.42f,Vector3.zero,0);
            return true;
        }
        return rally.Respond(n==1?Answer.Call:Answer.Text);
    }

    bool RallyDance(){
        if(!RallyActive||!AtRally(rallyZanka,2.4f)||!rally.Dance())return false;
        velocity=V.zero;
        return true;
    }

    bool RallyInput(Keyboard k){
        if(!RallyActive)return k.bKey.wasPressedThisFrame&&StartRally();
        bool consumed=true;
        if(k.backspaceKey.wasPressedThisFrame)LeaveRally(false);
        else if(rally.Talking){
            if(k.spaceKey.wasPressedThisFrame)rally.Skip();
            else if(k.eKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame)rally.Next();
            else consumed=false; // Sim holds still, space and use resume on next frame.
        }else if(k.fKey.wasPressedThisFrame&&RallyDance()){}
        else if(k.digit1Key.wasPressedThisFrame&&RallyChoose(1)){}
        else if(k.digit2Key.wasPressedThisFrame&&RallyChoose(2)){}
        else consumed=false;
        if(consumed){interact=false;accumulator=0;}
        return consumed;
    }
}
