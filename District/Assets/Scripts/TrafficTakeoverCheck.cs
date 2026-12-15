using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    // ./mission.command TrafficTakeover 1440 833 -trafficTakeoverCheck -batchmode
    // Select ordinary actors from the real map and stage repeatable traffic
    // positions. Interactions, vehicle motion and dispatch all enter via Sim.
    IEnumerable<Controls> TrafficTakeoverScript(){
        int fleet=rides.Count;
        var staged=crowd.FindAll(x=>x.trafficRide!=null&&x.boulevard&&x.row==0);
        var bus=crowd.Find(x=>x.bus);
        Expect(staged.Count>=2&&bus!=null&&bus.trafficRide==null&&!SlowTrafficCar(bus),"only ordinary map traffic has an occupied car");
        if(staged.Count<2||bus==null)yield break;
        foreach(var actor in crowd){
            var model=actor.person?actor.walker?.root:actor.model;
            if(model)model.gameObject.SetActive(false);
        }
        crowd.Clear();

        void StopAt(Agent a,float x){
            a.travel=x+154;a.rate=0;a.motion=V.zero;a.moved=0;a.Place();
            a.model.gameObject.SetActive(true);
            if(!crowd.Contains(a))crowd.Add(a);
            var body=TrafficShape(a);
            float door=profiles[a.trafficStyle].cowl-.23f-.61f;
            foot=body.p-body.side*(body.width+.65f)+body.d*door;
            velocity=walkMotion=V.zero;facing=Angle(a.p-foot);
            SnapView();Draw(1);
        }
        bool ParkDoor(Ride r){
            if(r==null)return false;
            V d=F(r.yaw);
            foreach(var p in new[]{Right(d)*(r.width+.75f),-Right(d)*(r.width+.75f),d*(r.half+.8f),-d*(r.half+.8f)}){
                foot=r.p+p;velocity=walkMotion=V.zero;
                if(CanWalk(foot)&&!NearCar&&NearbyTakeover()==r){SnapView();return true;}
            }
            return false;
        }
        Agent PutWitness(){
            Agent witness=null;
            foreach(var d in new[]{V.up,V.right,V.left,V.down}){
                var p=foot+4*d;
                if(!CanWalk(p,.4f)||Solid(V.Lerp(foot,p,.5f),.2f)||Abs(Footing(p)-Footing(foot))>.7f)continue;
                witness=new Agent{person=true,route=new[]{p+2*d,p-2*d},length=4,travel=2,walker=Pedestrian(417,street:true)};
                witness.Place();crowd.Add(witness);
                if(TakeoverWitness())break;
                DropWitness(witness);witness=null;
            }
            return witness;
        }
        void DropWitness(Agent witness){
            if(witness==null)return;
            crowd.Remove(witness);witness.walker.root.gameObject.SetActive(false);
            Destroy(witness.walker.root.gameObject);
        }
        var parkedCar=streetCars.Find(r=>r.style==1);
        Expect(ParkDoor(parkedCar)&&!TakeoverWitness(),"isolated parking bay, no witness");
        if(parkedCar==null||NearbyTakeover()!=parkedCar)yield break;
        foreach(var c in Press())yield return c;
        Expect(!driving&&offer==parkedCar&&Level==0,"first E only proposes parked takeover");
        foreach(var c in Press())yield return c;
        Expect(driving&&ride==parkedCar&&parkedCar.bay.taken&&rides.Count==fleet+1&&Level==0&&
            !WaitingForPatrol&&parkedCar.trafficDriver==null,"unoccupied unseen car: same parked transfer, no driver or alert");
        if(!driving)yield break;
        foreach(var c in Leave())yield return c;
        Expect(!driving&&NearRide()==parkedCar,"parked claim has a valid exit and belongs to player");
        RestoreStreetCars();ride=rides[0];

        Expect(ParkDoor(parkedCar),"restored bay still offers the same civilian car");
        var parkedWitness=PutWitness();
        Expect(parkedWitness!=null,"separate witness also covers the parked case");
        if(parkedWitness==null)yield break;
        foreach(var c in Press())yield return c;
        foreach(var c in Press())yield return c;
        Expect(driving&&ride==parkedCar&&Level==1&&!WaitingForPatrol&&parkedCar.trafficDriver==null,
            "witnessed parked car raises notice without a driver or immediate patrol report");
        if(!driving)yield break;
        foreach(var c in Leave())yield return c;
        DropWitness(parkedWitness);CalmDown(true);
        RestoreStreetCars();ride=rides[0];

        var a=staged[0];var retained=a.trafficRide;
        Transform original=a.model;
        StopAt(a,57);
        Expect(CanWalk(foot)&&NearbyTakeover()==retained&&ContactAt(retained,a.p,Angle(a.d),omitTraffic:a).kind==0&&
            PlanTrafficExit(a,TrafficShape(a),out _,out _),"authored road pose and driver-side opening are clear");
        if(NearbyTakeover()!=retained)yield break;
        var driverSide=foot;
        foot=a.p+Right(a.d)*(retained.width+.64f)+a.d*.27f;
        Expect(NearbyTakeover()==null,"passenger side cannot confirm an occupied takeover");
        foot=driverSide;atlasOpen=true;
        foreach(var c in Press())yield return c;
        atlasOpen=false;Expect(!driving&&offer==null,"atlas blocks ordinary traffic offers");
        job=Job.Active;
        foreach(var c in Press())yield return c;
        job=Job.None;Expect(!driving&&offer==null,"story delivery blocks ordinary traffic offers");
        a.patrol=true;
        Expect(NearbyTakeover()==null,"patrol type is excluded even if given the fixture's civilian model");
        a.patrol=false;
        a.rate=7.6f;a.motion=a.d*a.rate;a.moved=a.rate;
        foreach(var c in Press())yield return c;
        Expect(offer==null&&!driving&&crowd.Contains(a),"normal-speed traffic cannot be boarded");

        StopAt(a,57);
        foreach(var c in Press())yield return c;
        Expect(offer==retained&&!driving&&crowd.Contains(a),"first E proposes the actual occupied car");
        a.rate=6.4f;a.motion=a.d*a.rate;a.moved=a.rate;
        foreach(var c in Press())yield return c;
        Expect(offer==null&&!driving&&rides.Count==fleet,"pull-away cancels the offer on confirmation");

        StopAt(a,57);
        var side=-Right(a.d);
        Block(a.p.x,a.p.y+side.y*(retained.width+1.11f),6.4f,.19f);
        Rect noEgress=walls[^1];
        Expect(ContactAt(retained,a.p,Angle(a.d),omitTraffic:a).kind==0&&
            !PlanTrafficExit(a,TrafficShape(a),out _,out _),"blocked driver exit with chassis still free");
        foreach(var c in Press())yield return c;
        foreach(var c in Press())yield return c;
        Expect(!driving&&crowd.Contains(a)&&rides.Count==fleet&&!WaitingForPatrol&&Level==0,
            "unsafe takeover leaves the original driver, body and attention unchanged");
        walls.Remove(noEgress);

        // Hit the same live ambient body before claiming it. Like ordinary
        // contacts this installs wear on the model, not an anonymous new car.
        Impact(new ResolvedContact(rides[0],new Contact(3,-a.d,a),a.p+a.d*retained.half, -a.d,4.4f,0));
        CalmDown(true);
        var wear=retained.wear;float health=retained.health;
        Expect(wear!=null&&health<100&&health>0,"traffic contact records visible wear on the ambient shell");
        // A real creep step is accepted, not just an artificially stationary car.
        a.rate=.82f;
        yield return default;
        Expect(a.motion.magnitude>.3f&&SlowTrafficCar(a),"actual low-speed traffic can be approached");
        thirdPerson=threeQuarter=true;Draw(1);
        Expect(shoulderLive&&cam.nearClipPlane<.10f,"higher camera active on foot before normal E transfer");
        foreach(var c in Press())yield return c;
        V before=a.p;float oldYaw=Angle(a.d);
        yield return new Controls{use=true,axes=V.up,walkAxes=V.left};
        Draw(Step);
        Expect(driving&&ride==retained&&retained.model==original&&rides.Count==fleet+1&&
            !crowd.Contains(a)&&original.gameObject.activeSelf&&D(before,car)<.08f&&Abs(DeltaAngle(oldYaw,yaw))<.05f,
            "one authority, original model and pose transferred from the live AI");
        if(!driving||ride!=retained)yield break;
        Expect(retained.wear==wear&&retained.health==health&&input.axes==V.up&&speed>0&&
            !shoulderLive&&cam.nearClipPlane>.49f,"kept damage and ordinary throttle/camera on the handoff");
        Expect(retained.trafficDriver!=null&&WalkerFits(retained.trafficDriver,retained.trafficDriver.p,true)&&
            Level==1&&!WaitingForPatrol,"safe driver egress; no third-party report in an empty scene");
        Expect(ContactAt(rides[0],car,yaw).body==retained&&ContactAt(rides[0],car,yaw).kind==5,
            "new controllable car is one collision hull, not the old traffic hull");
        Snap("01-occupied-driver");
        foreach(var c in Idle(.65f,true))yield return c;
        a.rate=7.6f; // restore the underlying route's ordinary pace on return
        Block(car.x,car.y,8.5f,8.5f);Rect noPlayerExit=walls[^1];
        foreach(var c in Press())yield return c;
        Expect(driving&&ride==retained,"blocked player exit leaves ownership and controls intact");
        walls.Remove(noPlayerExit);
        foreach(var c in Leave())yield return c;
        Draw(1);
        Expect(!driving&&CanWalk(foot)&&NearRide()==retained&&shoulderLive&&Abs(shoulderPitch-QuarterPitch)<.01f,
            "safe exit restores the higher walk camera");
        foreach(var c in Press())yield return c;
        Expect(driving&&ride==retained&&rides.Count==fleet+1&&Level==1&&!WaitingForPatrol,
            "re-entry uses one E and cannot create a second driver, vehicle or report");
        foreach(var c in Leave())yield return c;
        for(int i=0;i<3;i++)ReportTakeover(retained,true,false);
        Expect(Level==1&&!WaitingForPatrol,"isolated notices cannot accumulate into a false witnessed dispatch");
        CalmDown(true);

        var b=staged[1];var witnessed=b.trafficRide;
        StopAt(b,82);
        Agent witness=PutWitness();
        Expect(witness!=null,"separate nearby pedestrian has an open sightline");
        if(witness==null)yield break;
        V mask=V.Lerp(foot,witness.p,.5f);
        Block(mask.x,mask.y,.8f,.8f);Rect occluder=walls[^1];
        Expect(!TakeoverWitness(),"solid prop breaks the same witness sightline");
        walls.Remove(occluder);
        foreach(var c in Press())yield return c;
        foreach(var c in Press())yield return c;
        Expect(driving&&ride==witnessed&&Level==2&&WaitingForPatrol&&patrol==null&&
            dispatchAt-clock>=patrolDelay-.035f,"witnessed takeover schedules, rather than spawns, existing patrol");
        if(!driving||ride!=witnessed)yield break;
        float due=dispatchAt;
        Snap("02-report");
        Reckless(alarmAt);
        Expect(dispatchAt==due&&patrol==null,"another incident does not postpone or duplicate the response");
        while(clock+Step<due)yield return new Controls{brake=true};
        Expect(patrol==null,"no patrol before the simulation timer");
        for(float t=0;t<3&&patrol==null;t+=Step)yield return new Controls{brake=true};
        Expect(patrol!=null&&patrolsThisRun==1&&patrol.trafficRide==null,"one protected patrol from the existing dispatch");
        Snap("03-patrol");
        foreach(var c in Idle(calmAlarm+.15f,true))yield return c;
        Expect(Level==1,"ordinary clear step drops the witnessed alert");
        foreach(var c in Idle(calmNotice+.15f,true))yield return c;
        Expect(Level==0&&!WaitingForPatrol,"ordinary clear step eventually ends notice");

        b.rate=7.6f;
        float laneX=a.travel-154;
        Block(laneX,ThroughCarZ(laneX),39,4);Rect blockedReturn=walls[^1];
        BeginJob(true);
        foreach(var c in Idle(.55f))yield return c;
        Expect(rides.Count==fleet&&capturedTraffic.Count==0&&returningTraffic.Contains(a)&&
            !original.gameObject.activeSelf&&!crowd.Contains(a)&&patrol==null&&retained.trafficDriver==null,
            "mission reset retires temporary driver; a blocked AI return remains deferred");
        walls.Remove(blockedReturn);
        foreach(var c in Idle(1.1f))yield return c;
        Expect(returningTraffic.Count==0&&crowd.FindAll(x=>x==a).Count==1&&crowd.FindAll(x=>x==b).Count==1&&
            a.model==original&&original.gameObject.activeSelf&&retained.wear==null&&!rides.Contains(retained),
            "unblocked reset returns each original shell to exactly one AI owner");
    }
}
