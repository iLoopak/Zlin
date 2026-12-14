using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    bool departmentCheck;
    IEnumerator<Controls> shopping;
    string mallShot;
    int mallShotHold;

    void ConfigureDepartmentCheck(string[] args){
        departmentCheck=Array.IndexOf(args,"-departmentCheck")>=0;
        if(!departmentCheck||department==null)return;
        foot=department.shell.At(0,-5.22f);
        facing=department.shell.yaw;velocity=V.zero;orbit=desiredOrbit=0;
        SnapView();
    }

    IEnumerable<Controls> MallWalk(params V[] via){
        foreach(var q in via)foreach(var c in StraightWalk(department.shell.At(q.x,q.y)))yield return c;
    }

    IEnumerable<Controls> ShoppingScript(){
        var s=department.shell;
        // A matching route alone would also pass if the footprint guard fell back.
        if(DepartmentFacadeRequested)
            Expect(s.hullSigns!=null&&s.hullSigns.Count==0,"new department façade is active, all signs integrated into hull");
        if(DepartmentTerraceRequested){
            Expect(terrace!=null&&terrace.Clear(this),"terrace preserves the corner walk, north aisle and original approach");
            if(terrace!=null)Debug.Log($"OD terrace: {terrace.Sections} roof runs / {terrace.Posts} posts / {terrace.Planters} planters / {terrace.Tables} tables / {terrace.Chairs} chairs / {terrace.GlassQuads} glass panels / {terrace.Solids} visible collisions");
        }
        V turn=new(0,3.18f),start=new(MallStairX,MallStairLow-.51f),landing=new(MallStairX,MallStairHigh+.79f);
        foreach(var r in rides)
            Expect(Blocked(r,s.At(0,.31f),s.yaw,out _)==1&&Blocked(r,s.At(0,.31f),s.yaw+87,out _)==1,
                $"north entrance remains pedestrian-only ({r.style})");
        mallShot="01-severni-vstup";yield return default;
        foreach(var c in MallWalk(turn,new V(-9.8f,3.18f),new V(-9.8f,5.87f)))yield return c;
        foreach(var c in Idle(.73f))yield return c;
        Expect(InLandmarkRoom&&!DepartmentRaised&&s.cover.Contains(P(foot,HeroFooting(foot)+1))&&SaveRestriction()!=null,
            "walk off the Tržnice path into sheltered ground retail");
        Expect(!HeroCanWalk(s.At(-9.6f,7.72f))&&!HeroCanWalk(s.At(MallStairX,MallStairLow+2)),
            "counter and side access through steps are blocked");
        Expect(departmentReceptionLoaded!=DepartmentArtBaseline,
            "department fixture selected the requested reception mesh");
        Expect(HeroCanWalk(s.At(-11.92f,6.35f))&&HeroCanWalk(s.At(-7.12f,6.42f)),
            "existing approach remains open past both ends of the reception counter");
        mallShot="02-obchodni-hala";yield return default;
        Orbit(180,0,false);
        foreach(var c in Idle(.74f))yield return c;
        mallShot="02b-informace-z-opacne-strany";yield return default;
        Orbit(0,0,true);
        foreach(var c in MallWalk(new V(-9.8f,3.18f),turn,new V(MallStairX,3.18f),start))yield return c;
        var onSteps=new V(MallStairX,(MallStairLow+MallStairHigh)*.5f);
        float y=HeroFooting(foot);bool smooth=true;
        foreach(var c in MallWalk(onSteps)){
            float next=HeroFooting(foot);smooth&=Abs(y-next)<.05f;y=next;yield return c;
        }
        Expect(smooth&&department.layer==1&&Abs(HeroFooting(foot)-s.deck-MallRise*.5f)<.14f&&SaveRestriction()!=null,
            "physical treads provide continuous raised local support");
        Expect(!HeroCanWalk(s.At(MallStairX+MallStairHalf+.12f,onSteps.y)),"stair handrails disallow sideways falls");
        mallShot="03-schody";yield return default;
        foreach(var c in MallWalk(landing,new V(2.4f,landing.y),new V(MallViewPoint.x,landing.y),MallViewPoint))yield return c;
        foreach(var c in Idle(.76f))yield return c;
        Expect(department.layer==2&&AtDepartmentView&&department.upper.gameObject.activeSelf&&
            Abs(HeroFooting(foot)-s.deck-MallRise)<.06f&&s.cover.Contains(P(foot,HeroFooting(foot)+1)),
            "separate gallery floor physically reached and sheltered (even in rain)");
        Expect(!HeroCanWalk(s.At(0,7.15f))&&!HeroCanWalk(s.At(16.42f,13.4f))&&
            !HeroCanWalk(s.At(7.46f,14.84f)), "atrium rail, outer rail and non-playable upstairs are solid");
        yield return new Controls{use=true};
        Expect(towerCard==4,"gallery information encounter on E");
        mallShot="04-ochoz-nad-halou";yield return default;towerCard=0;
        Orbit(169,0,false);
        foreach(var c in Idle(.72f))yield return c;
        mallShot="05-druhe-podlazi";yield return default;
        Orbit(0,0,true);
        foreach(var c in MallWalk(new V(MallViewPoint.x,landing.y),new V(6.18f,landing.y),new V(6.18f,3.58f),new V(8.48f,3.58f)))yield return c;
        Expect(department.layer==2&&D(s.Local(foot),new V(8.48f,3.58f))<.17f&&!HeroCanWalk(s.At(8.48f,2.26f)),
            "east landing reaches second retail front and blocks through its counter");
        foreach(var c in MallWalk(new V(6.18f,3.58f),new V(6.18f,landing.y),landing,start))yield return c;
        Expect(!DepartmentRaised&&InLandmarkRoom&&Abs(HeroFooting(foot)-s.deck)<.13f,
            "same stairs descend to ground without a scene change");
        foreach(var c in MallWalk(new V(MallStairX,3.18f),turn,new V(0,-5.22f)))yield return c;
        foreach(var c in Idle(.85f))yield return c;
        Expect(!InLandmarkRoom&&!DepartmentRaised&&s.hull.enabled&&SaveRestriction()==null,
            "walk back to Tržnice and restore street camera and saves");
        mallShot="06-navrat";yield return default;

        foreach(var c in MallWalk(turn,new V(MallStairX,3.18f),start,landing))yield return c;
        Expect(department.layer==2,"return to second floor before exercising delivery retry");
        BeginJob(true); // the same pause-menu command used during a delivery
        yield return default;
        Expect(!DepartmentRaised&&Inside&&D(foot,counter)<.22f&&HeroCanWalk(foot)==CanWalk(foot),
            "delivery retry respawns back in the café, not on a stale gallery floor");
    }

    void DepartmentFrames(){
        if(department==null){
            Debug.LogError("DEPARTMENT FAIL: surveyed venue missing.");
            Application.Quit(2);enabled=false;return;
        }
        if(delay-->0)return;
        if(mallShotHold-->0){Draw(0);return;}
        shopping??=ShoppingScript().GetEnumerator();
        int frames=0;
        for(;frames<7;frames++){
            if(!shopping.MoveNext()){
                Debug.Log(failures==0?"ROUTE PASS – department ground, stairs, mezzanine and north exit":$"DEPARTMENT FAIL {failures}");
                Application.Quit(failures==0?0:2);enabled=false;return;
            }
            Sim(shopping.Current);
            if(mallShot!=null){frames++;break;}
        }
        Draw(frames*Step);
        if(mallShot!=null){
            Debug.Log($"DEPARTMENT {mallShot} floor={department.layer} y={HeroFooting(foot):F3}");
            CaptureFrame(Path.Combine(folder,mallShot+".png"));mallShot=null;mallShotHold=4;
        }
    }
}
