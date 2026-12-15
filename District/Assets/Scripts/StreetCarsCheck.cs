using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector2;

public partial class District {
    // ./mission.command cars 1440 833 -carCheck
    // Stage the pedestrian at two authored parking rows. All boarding, movement,
    // exits and timers use the normal Controls → Sim path, including live traffic.
    IEnumerable<Controls> StreetCarScript(){
        int fleet=rides.Count,wallsBefore=walls.Count,spaces=parked.Count,agents=crowd.Count;
        bool Stage(Ride r){
            if(r==null||driving)return false;
            V d=F(r.yaw);
            foreach(var offset in new[]{Right(d)*(r.width+.75f),-Right(d)*(r.width+.75f),d*(r.half+.8f),-d*(r.half+.8f)}){
                foot=r.p+offset;velocity=V.zero;
                if(!CanWalk(foot))continue;
                if(r.bay==null?NearRide()!=r:NearCar||NearStreetCar()!=r)continue;
                SnapView();return true;
            }
            return false;
        }
        bool Ready(Ride r)=>driving&&ride==r&&r.bay.taken&&!r.bay.scenery.gameObject.activeSelf&&r.model.gameObject.activeSelf;
        bool AxisAligned(Ride r)=>Mathf.Abs(r.yaw-90*Mathf.Round(r.yaw/90f))<.001f;
        Ride first=streetCars.Find(r=>AxisAligned(r)&&r.style==1);
        Ride second=streetCars.Find(r=>!AxisAligned(r)&&r.style==4);
        Expect(first!=null&&second!=null,"civilian sedan and van in two different parking rows");
        if(first==null||second==null)yield break;
        Expect(Stage(rides[0]),"next to original crossover");
        foreach(var c in Enter())yield return c;
        Expect(driving&&ride==rides[0]&&Level==0,"own car boards on first E without attention");
        foreach(var c in Leave())yield return c;
        Expect(Stage(first),"pedestrian next to civilian car");
        ranni.Start();ranni.Skip();
        foreach(var c in Press())yield return c;
        Expect(offer==null&&!driving&&Level==0,"Ranní blocks sandbox takeovers");
        ranni.Cancel();

        foreach(var c in Press())yield return c;
        Expect(!driving&&offer==first&&Level==0,"first E is a preview only");
        foreach(var c in Idle(confirmWindow+.1f))yield return c;
        Expect(offer==null&&!driving,"unconfirmed offer expires");
        foreach(var c in Press())yield return c;
        atlasOpen=true;
        foreach(var c in Press())yield return c;
        atlasOpen=false;
        Expect(!driving&&offer==null,"cannot confirm under city map");

        // An occupied space must roll back without leaving a missing wall.
        Block(first.p.x,first.p.y,.2f,.2f);
        Rect obstruction=walls[^1];
        foreach(var c in Press())yield return c;
        foreach(var c in Press())yield return c;
        Expect(!driving&&Level==0&&walls.Count==wallsBefore+1&&parked.Count==spaces&&!first.bay.taken,"obstructed car rolls back without penalty");
        walls.Remove(obstruction);
        foreach(var c in Press())yield return c;
        foreach(var c in Press())yield return c;
        Expect(Ready(first)&&rides.Count==fleet+1,"civilian sedan promoted once");
        if(!Ready(first))yield break;
        Expect(walls.Count==wallsBefore-1&&parked.Count==spaces-1&&!Solid(car,.2f),"old wall gone");
        Expect(Level<=1&&!WaitingForPatrol&&patrol==null,"one parked takeover never automatically dispatches");
        Snap("cars-01-parked");
        // Preserve the existing queue/repair regression with a separate
        // district incident; the ambient traffic check drives a real report.
        Reckless(alarmAt);
        float due=dispatchAt;
        for(float t=0;t<.55f;t+=Step)yield return new Controls{axes=V.up};
        Expect(D(first.p,first.home)>.5f,"sedan drove out of original space");
        foreach(var c in Leave())yield return c;
        Expect(!driving&&CanWalk(foot)&&NearRide()==first,"safe exit and re-entry point");
        foreach(var c in Press())yield return c;
        Expect(Ready(first)&&rides.Count==fleet+1&&dispatchAt==due,"same car reboards on one E");
        foreach(var c in Leave())yield return c;
        Expect(Stage(second),"next to angled civilian van");
        foreach(var c in Press())yield return c;
        foreach(var c in Press())yield return c;
        Expect(Ready(second)&&rides.Count==fleet+2&&walls.Count==wallsBefore-2&&parked.Count==spaces-2
            &&!Solid(car,.2f),"angled van removes its single parked hull, not the new body");
        if(!Ready(second))yield break;
        Expect(WaitingForPatrol&&dispatchAt==due&&patrol==null,"second parked takeover cannot stack or defer a response");
        while(clock+Step<due)yield return new Controls{brake=true};
        Expect(patrol==null,"no patrol before timer elapses");
        for(float t=0;t<2&&patrol==null;t+=Step)yield return new Controls{brake=true};
        Expect(patrol!=null&&D(patrol.p,Target)>=60&&patrolsThisRun==1&&crowd.Count==agents+1,"one distant patrol for both cars");
        Snap("cars-02-dispatch");
        foreach(var c in Idle(calmAlarm+.1f,true))yield return c;
        Expect(Level==1,"first calm interval lowers attention");
        foreach(var c in Idle(calmNotice+.1f,true))yield return c;
        Expect(Level==0&&!WaitingForPatrol,"second calm interval clears attention");
        foreach(var c in Leave())yield return c;
        Expect(!driving&&CanWalk(foot),"safe exit from van");
        // A delivery restart also has to cancel an already queued response.
        Reckless(alarmAt);
        BeginJob(true);
        foreach(var c in Idle(patrolDelay+.2f))yield return c;
        Expect(ride==rides[0]&&!driving&&rides.Count==fleet&&job==Job.Active&&carrying,"delivery restores the original fleet");
        Expect(!WaitingForPatrol&&patrol==null&&crowd.Count==agents&&Level==0,"restart drops patrol and pending report");
        Expect(streetCars.TrueForAll(r=>!r.bay.taken&&r.bay.scenery.gameObject.activeSelf&&(!r.model||!r.model.gameObject.activeSelf)),"no duplicate models");
        Expect(walls.Count==wallsBefore&&parked.Count==spaces&&Solid(first.home,.2f)&&Solid(second.home,.2f),"all parking footprints restored");
        Expect(!TakeoversAllowed&&Refuse(rides[0])!=null&&Refuse(rides[1])==null&&Refuse(rides[2])==null,"only Ranní cars take the parcel");
    }
}
