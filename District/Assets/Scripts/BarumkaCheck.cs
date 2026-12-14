using System.Collections.Generic;
using V=UnityEngine.Vector2;
using Beat=Zlin.Story.Barumka.Beat;
using RallyRoute=Zlin.Story.Barumka.Route;
using Answer=Zlin.Story.Barumka.Answer;

public partial class District {
    bool rallyCheck;

    IEnumerable<Controls> RallyScript(){
        Expect(!StartRally(),"Barumka is only available at the square programme");
        // Test harness puts the existing open-world player by the advertised demo entry.
        // Every remaining movement/action uses the same fixed-step path as keyboard play.
        foot=rallyEntry;facing=70;SnapView();
        Expect(CheckpointReachable(foot)&&RallySiteReady(),"survey, entrances and both exhibition paths clear");
        float frozen=clock;
        V home=foot;
        var original=ride;
        int cars=rides.Count,agents=crowd.Count;
        if(!StartRally()){Expect(false,"stand accepts B");yield break;}
        double displayHour=rallySky?rallySky.ClockHour:-1;
        double savedHour=rallyHour;
        Expect(!PassportAllowed&&!GalleryAllowed&&!TakeoversAllowed,"no competing free-roam activities");
        Expect(SaveRestriction()!=null,"cannot save an unfinished memory");
        Expect(!StartRally(),"a replay cannot be re-entered while active");
        Snap("b00-program");yield return default;
        LeaveRally(false);
        Expect(!RallyActive&&foot==home&&ride==original&&clock==frozen&&rides.Count==cars&&crowd.Count==agents,
            "early return restores the exact entry and does not add traffic");
        Expect(rallySet&&!rallySet.gameObject.activeSelf&&rallyHidden.Count==0,"early return hides temporary set and restores extras");

        for(int run=0;run<2;run++){
            if(!StartRally()){Expect(false,"can replay the square memory");yield break;}
            rally.Skip();
            foreach(var c in WalkTo(rallyBox,false,.34f,10))yield return c;
            foreach(var c in Press())yield return c;
            Expect(rally.HeldMic,"pick up the orange microphone at the stand");
            if(!rally.HeldMic)yield break;
            if(run==0){
                foreach(var c in WalkTo(new V(737.35f,185.0f),false,.34f,10))yield return c;
                Expect(RallyDance()&&!RallyDance(),"one optional invitation, not a requirement");
                rally.Skip();
                foreach(var c in Idle(2.4f))yield return c;
                Expect(rally.ReadLength<=0&&rally.HeldMic,"small gesture returns the player to the exact same task");
                foreach(var c in WalkPath(false,new V(742.5f,194.65f),new V(745.1f,197.29f),new V(751.24f,197.29f),rallyFront))
                    yield return c;
            }else{
                foreach(var c in WalkPath(true,new V(741.1f,182.27f),new V(761.4f,181.6f),rallyBack))
                    yield return c;
            }
            foreach(var c in Press())yield return c;
            Expect(rally.Stage==Beat.Fence&&rally.Approach==(run==0?RallyRoute.Crowd:RallyRoute.Quiet),
                "two physically distinct approaches to the volunteers");
            if(rally.Stage!=Beat.Fence)yield break;
            rally.Skip();
            if(run==1)
                foreach(var c in WalkPath(false,new V(770.4f,187.0f),new V(768.9f,198.2f)))yield return c;
            foreach(var c in WalkTo(rallyView,false,.34f,13))yield return c;
            Expect(!CanWalk(new V(rallyView.x,204.2f)),"temporary fence blocks entry to the demonstration lane");
            foreach(var c in Press())yield return c;
            Expect(rally.Stage==Beat.Run,"control on the spectator side starts the demonstration");
            if(rally.Stage!=Beat.Run)yield break;
            float hold=rally.Elapsed;paused=true;
            foreach(var c in Idle(.21f))yield return c;
            Expect(rally.Elapsed==hold&&clock==frozen,"pause holds the exhibition clock and the city");
            paused=false;
            bool first=false,second=false;
            for(int i=0;i<800&&rally.Stage==Beat.Run;i++){
                if(!first&&rally.Pass==0&&rally.PassTime>=1.15f){first=true;Snap("b0"+run+"-pass14");}
                if(!second&&rally.Pass==1&&rally.PassTime>=1.15f){second=true;Snap("b1"+run+"-pass27");}
                yield return default;
            }
            Expect(first&&second&&rally.Stage==Beat.Listen,"both fictional cars complete the closed lane");
            Expect(rally.Monitor==(run!=0),"arrival path changes initially tuned track");
            rally.Skip();
            foreach(var c in Press())yield return c;
            Expect(rally.Stage==Beat.Listen,"cannot confirm unexamined recording");
            Expect(RallyChoose(run==0?1:2),"first listening position");
            Snap("b2"+run+"-first-track");yield return default;
            rally.Skip();
            Expect(RallyChoose(run==0?2:1),"other track reveals the missing interval");
            rally.Skip();
            foreach(var c in Press())yield return c;
            Expect(rally.Stage==Beat.Response,"actual comparison opens a choice");
            Snap("b3"+run+"-response");yield return default;
            Expect(RallyChoose(run==0?1:2),"different responses in both runs");
            rally.Skip();
            foreach(var c in Press())yield return c;
            Expect(rally.LastReply==(run==0?Answer.Call:Answer.Text),"finish keeps the reply for this game session");
            Expect(!RallyActive&&!rallySet.gameObject.activeSelf&&foot==home&&rides.Count==cars&&crowd.Count==agents,
                "same free roam location; nothing duplicated");
            // Press yields one ordinary Sim step after returning.
            Expect(clock>=frozen&&clock<frozen+.024f,"no free-roam simulation time elapsed in the memory");
            frozen=clock;
            var sky=Zlin.Atmosphere.AtmosphereDirector.Active;
            if(sky)Expect(System.Math.Abs(sky.ClockHour-savedHour)<.13&&
                System.Math.Abs(displayHour-savedHour)>.05,"recover original lighting");
        }

        // Walking off the activity area is another voluntary exit, not a fail state.
        if(!StartRally()){Expect(false,"third replay starts clean");yield break;}
        rally.Skip();
        foreach(var c in WalkTo(new V(home.x,173.24f),true,.25f,12))yield return c;
        for(int i=0;i<40&&RallyActive;i++)yield return new Controls{axes=new(0,-1)};
        Expect(!RallyActive&&foot==home&&rally.LastReply==Answer.Text,"walking away restores original pose and last completed reply");
    }
}
