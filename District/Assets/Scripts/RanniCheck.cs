using System.Collections.Generic;
using V=UnityEngine.Vector2;
using Leg=Zlin.Story.Ranni.Leg;
using Handoff=Zlin.Story.Ranni.Handoff;

public partial class District {
    bool storyCheck;

    // Real controls and traffic. No pose writes, stop forcing, collision bypass, or debug warp.
    // Dialogues are advanced directly; shortcuts use the game's own F action.
    IEnumerable<Controls> RanniScript(){
        Expect(!RanniExtra()&&!ranni.Active,"Ranní is opt-in at the counter only");
        foreach(var c in WalkPath(false,new V(-7.7f,38),new V(-7.7f,43.6f),new V(-12.6f,44.1f),counter))yield return c;
        Expect(RanniExtra()&&ranni.Talking&&job==Job.None,"counter: start story without taking parcel");
        if(!ranni.Talking)yield break;
        Snap("r00-ranni");yield return default;
        ranni.Skip();
        foreach(var c in Press())yield return c;
        Expect(job==Job.None&&ranni.Goal==Leg.Coffee,"parcel mission locked while holding Dad's coffee");
        foreach(var c in WalkPath(false,new V(-7.7f,44),new V(-7.7f,36),new V(-.5f,36),
                new V(-.5f,23.9f),new V(40,23.9f),new V(40,15.13f),RanniGoal))yield return c;
        for(float t=0;t<45&&!ranni.DoorsOpen;t+=Step)yield return default;
        Expect(AtRanniGoal&&ranni.DoorsOpen,"door of the real line 6 at Building 21");
        if(!ranni.DoorsOpen)yield break;
        atlasOpen=true;
        foreach(var c in Press())yield return c;
        Expect(!ranni.Talking&&ranni.Goal==Leg.Coffee,"open map cannot trap a hand-off dialogue");
        atlasOpen=false;
        Snap("r01-six");yield return default;
        foreach(var c in Press())yield return c;
        Expect(ranni.Coffee==Handoff.FirstStop&&ranni.Talking,"handed over coffee at first stop");
        ranni.Skip();
        foreach(var c in WalkPath(true,new V(40,23.9f),new V(-.5f,23.9f),new V(-.5f,36),
                new V(-7.7f,36),new V(-7.7f,44),counter))yield return c;
        Expect(RanniExtra()&&ranni.ReadRecipe,"Marie's optional recipe");
        ranni.Skip();
        foreach(var c in Press())yield return c;
        Expect(ranni.Goal==Leg.Site&&ranni.CoffeeLeft==100,"fresh delivery from Žanka");
        ranni.Skip();
        foreach(var c in WalkPath(true,new V(-7.7f,44),new V(-7.7f,36),new V(-.5f,36),
                new V(-.5f,92.36f),new V(110,92.36f),new V(110,98),modulFront))yield return c;
        Expect(AtRanniGoal&&ranni.Tip==180,"Dvacátá: running spills coffee but never blocks progress");
        Snap("r02-modul");yield return default;
        Expect(RanniExtra()&&ranni.ReadBoard,"optional DÍLNA schedule");
        ranni.Skip();
        foreach(var c in Press())yield return c;
        ranni.Skip();ranni.Next();
        Expect(ranni.Choosing&&!ranni.TookEnvelope.HasValue,"E and skip cannot take the envelope");
        Snap("r03-envelope");yield return default;
        ranni.Answer(false);ranni.Skip();
        Expect(ranni.Goal==Leg.Home&&ranni.TookEnvelope==false,"refused, return to Ranní");
        foreach(var c in WalkPath(true,new V(110,98),new V(110,92.36f),new V(-.5f,92.36f),
                new V(-.5f,36),new V(-7.7f,36),new V(-7.7f,44),counter))yield return c;
        foreach(var c in Press())yield return c;
        Expect(ranni.Goal==Leg.Closing,"settle at original counter");
        while(ranni.Talking&&!ranni.FinalCard&&!ranni.Choosing)ranni.Next();
        Snap("r04-end");yield return default;
        ranni.Next();
        Expect(!ranni.Active&&job==Job.None&&AtCounter,"free roam after story");
        foreach(var c in Press())yield return c;
        Expect(job==Job.Active&&carrying,"Poslední rozvoz can still start");
    }
}
