using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    const float TrafficTakeoverSpeed=1.25f,ExitBodyRadius=.38f;
    readonly List<Ride> capturedTraffic=new();
    readonly List<Agent> returningTraffic=new();
    int exitDriverCount;

    // Only ordinary cars constructed in the ambient world own one of these.
    // The AI and controllable form share the exact same shell, wheels and wear.
    void RegisterTrafficCar(Agent a,int style,int paint){
        a.trafficStyle=style;a.half=profiles[style].l+.05f;a.width=profiles[style].w+.06f;
        a.model=Vehicle(style,paint,true,damageable:true,ambientLighting:true);
        a.trafficRide=new Ride{label=profiles[style].name,style=style,paint=paint,
            h=CivilianHandling(style),model=a.model,trafficSource=a};
        SyncTrafficRide(a);
    }
    void SyncTrafficRide(Agent a){
        var r=a.trafficRide;
        r.p=a.p;r.yaw=Angle(a.d);r.vel=a.motion;
    }
    bool SlowTrafficCar(Agent a)=>!a.person&&!a.bus&&!a.patrol&&a.trafficRide is {Alive:true}&&a.model&&
        a.d.sqrMagnitude>.8f&&a.moved<=TrafficTakeoverSpeed&&
        a.motion.sqrMagnitude<=TrafficTakeoverSpeed*TrafficTakeoverSpeed;

    bool AtTrafficDoor(Agent a,Footprint body){
        V rel=foot-body.p;
        float side=V.Dot(rel,body.side),along=V.Dot(rel,body.d);
        float hinge=profiles[a.trafficStyle].cowl-.23f;
        // The fictional civilian model has its driver seat on the left.
        return side<=-body.width-.09f&&side>=-body.width-1.24f&&along>hinge-1.32f&&along<hinge+.26f&&
            Abs(Footing(foot)-Footing(a.p))<.55f;
    }
    Ride NearbyTakeover(){
        if(!TakeoversAllowed)return null;
        Ride best=NearStreetCar();
        float nearest=best==null?1.36f*1.36f:(foot-CarShape(best).Nearest(foot)).sqrMagnitude;
        foreach(var a in crowd){
            if((foot-a.p).sqrMagnitude>25||!SlowTrafficCar(a))continue;
            var body=TrafficShape(a);
            if(!AtTrafficDoor(a,body))continue;
            var edge=body.Nearest(foot);
            float d=(foot-edge).sqrMagnitude;
            if(d>=nearest||!CanWalk(V.Lerp(foot,edge,.55f),.16f,a))continue;
            best=a.trafficRide;nearest=d;
        }
        return best;
    }

    bool DriverExitPath(Agent a,Footprint carBody,V start,V end){
        int steps=Max(1,CeilToInt(D(start,end)/.18f));
        float last=Footing(start);
        for(int i=0;i<=steps;i++){
            V q=V.Lerp(start,end,i/(float)steps);
            float ground=Footing(q);
            if(D(foot,q)<.73f||Abs(ground-last)>.18f||Abs(ground-Footing(a.p))>.72f||
                GhOpen(q,ExitBodyRadius)||Slot(q,ExitBodyRadius)&&Mouth(q)||
                carBody.Meets(q,ExitBodyRadius,out _)||!CanWalk(q,ExitBodyRadius,a))return false;
            last=ground;
        }
        return true;
    }
    bool PlanTrafficExit(Agent a,Footprint shape,out V start,out V end){
        V left=-shape.side;
        float hinge=profiles[a.trafficStyle].cowl-.23f;
        float playerAlong=V.Dot(foot-a.p,shape.d);
        foreach(float along in new[]{hinge-1.24f,hinge-.67f,hinge+.12f}){
            start=a.p+left*(shape.width+.52f)+shape.d*along;
            float away=playerAlong>=along?-1:1;
            foreach(float depth in new[]{1.14f,.72f}){
                end=start+left*depth+shape.d*(.95f*away);
                if(DriverExitPath(a,shape,start,end))return true;
            }
        }
        start=end=V.zero;return false;
    }

    Ride TakeTrafficCar(Ride r){
        Agent a=r.trafficSource;
        int index=crowd.IndexOf(a);
        if(index<0||!SlowTrafficCar(a))return null;
        var shape=TrafficShape(a);
        if(!AtTrafficDoor(a,shape))return null;
        SyncTrafficRide(a);
        if(ContactAt(r,r.p,r.yaw,omitTraffic:a).kind!=0||
           !PlanTrafficExit(a,shape,out V start,out V end)){
            Warn("Není místo u dveří");return null;
        }
        bool seen=TakeoverWitness();
        // Allocate only after validation. Simulation has not yet started its
        // crowd iteration; this replaces the AI hull with exactly one Ride.
        var driver=new Agent{person=true,exitDriver=true,exitStartedAt=clock,p=start,d=(end-start).normalized,
            route=new[]{start,end},length=D(start,end),walker=Pedestrian(401+exitDriverCount++,street:true)};
        if(!r.smoke)Smoke(r);
        r.home=r.p;r.homeYaw=r.yaw;r.steer=0;r.trafficDriver=driver;
        impactTouches.RemoveAll(t=>t.face.agent==a);
        crowd[index]=driver;
        rides.Add(r);capturedTraffic.Add(r);
        StepPose(driver.walker,start,Angle(driver.d),0);
        ReportTakeover(r,true,seen);
        return r;
    }
    bool StepTrafficDriver(Agent a){
        if(!a.exitDriver||a.detour!=V.zero)return false;
        V previous=a.p,target=a.route[1];
        V next=V.MoveTowards(previous,target,1.9f*Step);
        if(next!=previous&&WalkerFits(a,next,true)){
            a.p=next;a.travel=Min(a.length-.001f,D(a.route[0],next));
        }
        a.motion=(a.p-previous)/Step;a.moved=Lerp(a.moved,a.motion.magnitude,.12f);
        return true;
    }

    void DrawTrafficDriverExit(Agent a){
        if(!a.exitDriver||a.bump!=null||reduceShake)return;
        float age=clock-a.exitStartedAt;
        if(age<0||age>=RideTransferTime)return;
        // Reuse the ordinary step-out pose at the already accepted walking
        // point. The pose never puts the driver back into the claimed hull.
        float weight=1-Ramp(0,RideTransferTime,age);
        DrawTransferPoseFor(a.walker,new RideTransferFrame(a.p,Angle(a.d),weight,0,true),false);
    }

    // Arcade visibility on the same simulated street floor. The new driver
    // has not yet left the cabin when this query runs, so it only finds a
    // separate passerby who can actually see the interaction.
    bool TakeoverWitness(){
        foreach(var a in crowd){
            if(!a.person||a.exitDriver||a.bump is {down:true}||a.walker==null||!a.walker.root.gameObject.activeSelf)continue;
            V to=foot-a.p;float d=to.magnitude;
            if(d>15||Abs(Footing(foot)-Footing(a.p))>1.45f||d>3&&V.Dot(a.d,to)<-.1f*d)continue;
            int samples=CeilToInt(d/.43f);
            bool clear=true;
            for(int i=1;i<samples;i++){
                if(!Solid(V.Lerp(a.p,foot,(float)i/samples),.095f))continue;
                clear=false;break;
            }
            if(clear)return true;
        }
        return false;
    }
    void ReportTakeover(Ride r,bool occupied,bool seen){
        Warn((occupied?"Řidič ustoupil · ":"Prázdné auto · ")+r.label);
        if(occupied&&seen)Reckless(alarmAt);
        else if(occupied||seen){
            // A notice can refresh the meter, but repeated transfers with
            // no third-party report cannot manufacture a patrol on their own.
            if(attention<noticeAt)Reckless(noticeAt-attention);
            else calm=0;
        }
        Note($"STREETCAR {(occupied?"occupied":"parked")} {(seen?"seen":"unseen")} {r.label} at {r.p}");
    }

    // A mission restart discards free-roam claim state, just as for parking
    // bays. Resume the original path only when its hull is free again.
    void RestoreTrafficCars(){
        foreach(var r in capturedTraffic){
            rides.Remove(r);
            if(r.trafficDriver is Agent driver){
                crowd.Remove(driver);driver.walker.root.gameObject.SetActive(false);
                Destroy(driver.walker.root.gameObject);r.trafficDriver=null;
            }
            Repair(r);
            if(r.door)r.door.gameObject.SetActive(false);
            r.model.gameObject.SetActive(false);
            var a=r.trafficSource;
            a.motion=V.zero;a.moved=0;a.trafficReturnAt=clock;
            returningTraffic.Add(a);
        }
        capturedTraffic.Clear();
    }
    void ReturnTrafficCars(){
        for(int i=returningTraffic.Count-1;i>=0;i--){
            Agent a=returningTraffic[i];
            if(clock<a.trafficReturnAt)continue;
            a.trafficReturnAt=clock+.5f;
            float saved=a.travel;
            for(int j=0;j<7;j++){
                a.travel=saved+(j==0?0:((j+1)/2)*5.5f*(j%2==1?-1:1));a.Place();
                SyncTrafficRide(a);
                var r=a.trafficRide;
                if(D(a.p,Target)<8||ContactAt(r,r.p,r.yaw).kind!=0)continue;
                PlaceCar(a.model,a.p,a.d);a.model.gameObject.SetActive(true);
                crowd.Add(a);returningTraffic.RemoveAt(i);break;
            }
            if(!a.model.gameObject.activeSelf){a.travel=saved;a.Place();}
        }
    }
}
