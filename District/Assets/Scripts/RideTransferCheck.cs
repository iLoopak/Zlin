using UnityEngine;
using static UnityEngine.Mathf;
using System.IO;
using V=UnityEngine.Vector2;

public partial class District {
    bool rideTransferCheck,rideTransferBase;
    int rideFailures,rideFrame;
    readonly float[] rideCadence={1/30f,1/144f,.083f,1/60f,1/240f,1/45f};
    const int RideExitTick=61;
    struct RideTrial {
        public int trace;
        public float lag,door,final;
        public bool entered,moved,exited,cleared;
    }
    void RideNeed(bool ok,string detail){
        Debug.Log($"RIDE {(ok?"ok":"FAIL")} {detail}");
        if(!ok)rideFailures++;
    }
    void RideFixture(Ride r,int side= -1){
        // Original vehicles and site, only a fixture staging the player beside
        // a real door. Actions and clearance after this point use normal Sim.
        if(carDoor)carDoor.gameObject.SetActive(false);
        handoff=default;doorStart=-10;scriptedDoor=false;
        ride=r;Repair(r);clock=60;below=driving=paused=reduceShake=false;
        foot=r.p+Right(F(yaw))*side*(r.width+.55f)+F(yaw)*.29f;
        facing=Angle(car-foot);velocity=walkMotion=V.zero;
        hero.ready=false;hero.phase=.245f;hero.left=hero.right=default;
        input=default;
        overhead=shake=vehicle=orbit=desiredOrbit=0;
        magnification=1;SnapView();Board(Step);
    }
    RideTrial RunRideTrial(bool old,int cadence){
        RideFixture(rides[0]);rideTransferBase=old;
        var result=new RideTrial{trace=17,cleared=true};
        int tick=0,frame=0;
        double due=0;
        while(tick<113){
            float dt=cadence==0?1/30f:cadence==1?1/60f:cadence==2?1/144f:rideCadence[frame%rideCadence.Length];
            frame++;due+=dt;
            while(due+1e-8>=Step&&tick<113){
                tick++;due-=Step;
                var c=new Controls{use=tick==1||tick==RideExitTick,axes=tick>=RideExitTick?V.up:V.zero,shift=tick>=RideExitTick};
                Sim(c);
                if(tick==1)result.entered=driving&&ride==rides[0];
                if(tick==RideExitTick)result.exited=!driving&&CanWalk(foot,.32f);
                if(tick==RideExitTick+2)result.moved=walkMotion.sqrMagnitude>.1f;
                if(tick>=RideExitTick&&!CanWalk(foot,.31f))result.cleared=false;
                result.trace=unchecked(result.trace*16777619^RoundToInt(foot.x*10000)^RoundToInt(foot.y*10000)^
                    RoundToInt(car.x*10000)^RoundToInt(car.y*10000)^(driving?1:0));
            }
            var active=ReadRideTransfer();
            result.door=Max(result.door,active.door);
            Board(dt);
            float offset=D(foot,new V(human.position.x,human.position.z));
            if(!driving&&tick>=RideExitTick){result.lag=Max(result.lag,offset);result.final=offset;}
        }
        rideTransferBase=false;
        return result;
    }
    void AuditRideTransfer(){
        // Hold ambient traffic outside this A/B parking pocket. The real city
        // collision surfaces, eligible cars, motor, mission and input path remain.
        var agents=crowd.ToArray();crowd.Clear();
        var car0=rides[0];
        var old=RunRideTrial(true,2);
        foreach(int i in new[]{0,1,2,3}){
            var current=RunRideTrial(false,i);
            RideNeed(current.entered&&current.exited&&current.moved&&current.cleared&&current.trace==old.trace,
                $"display cadence {i}: same 90 Hz controls, owner, capsule, motion and collision trace");
            RideNeed(old.lag>current.lag+.45f&&current.lag<=.225f&&current.final<.001f&&current.door>=25,
                $"display cadence {i}: sprint exit lag {old.lag:F3} → {current.lag:F3} m; settled {current.final:F3} m; decorative door {current.door:F0}°");
        }

        // Boarding presentation works on either approached flank. Neither
        // option displays a pose at an invented right-hand driver seat.
        foreach(int side in new[]{-1,1}){
            RideFixture(car0,side);
            V start=foot;
            Sim(new Controls{use=true});Board(Step);
            RideNeed(driving&&handoff.owner==car0&&human.gameObject.activeSelf&&
                D(start,new V(human.position.x,human.position.z))<.005f,"immediate boarding and no first-frame teleport");
            bool neverSeated=true,reached=false,stoop=false;
            for(int j=0;j<42;j++){
                Sim(default);
                var pose=ReadRideTransfer();
                if(pose.show){
                    reached|=D(pose.spot,start)>.25f;
                    stoop|=pose.weight>.65f;
                    neverSeated&=Abs(V.Dot(pose.spot-car,Right(F(yaw))))>=profiles[car0.style].w+.025f;
                }
                Board(Step);
            }
            RideNeed(reached&&stoop&&neverSeated&&!human.gameObject.activeSelf&&(!carDoor||!carDoor.gameObject.activeSelf),
                $"flank {side}: visible crouch at the sill, no visible wrong seat, fully closed");
        }

        RideFixture(car0);
        Sim(new Controls{use=true});
        for(int i=0;i<43;i++)Sim(default);
        Sim(new Controls{use=true});
        var startExit=ReadRideTransfer();
        Board(Step);
        bool floor=Abs(human.position.y-PoseFloor(hero,startExit.spot))<.002f;
        V stoppedAt=foot;
        for(int i=0;i<40;i++){Sim(default);Board(Step);}
        RideNeed(!driving&&startExit.show&&startExit.weight>.98f&&floor&&foot==stoppedAt&&
            D(foot,new V(human.position.x,human.position.z))<.001f&&handoff.owner==null,
            "stationary exit plants on its own floor and settles onto the same capsule");

        RideFixture(car0);
        Sim(new Controls{use=true,axes=V.up});
        RideNeed(driving&&ride==car0&&speed>.07f,"throttle accepted on the boarding tick");
        for(int i=0;i<30;i++)Sim(new Controls{axes=V.up});
        Board(Step);
        RideNeed(!human.gameObject.activeSelf&&(!carDoor||!carDoor.gameObject.activeSelf),
            $"immediate launch closes the transfer after {D(car,car0.home):F3} m; no hero dragged beside the car");
        float since=doorStart;
        Sim(new Controls{use=true,brake=true});Board(Step);
        RideNeed(driving&&doorStart==since&&warning=="Nejdřív zabrzdi","moving exit refused without staging a new pose");

        RideFixture(car0);
        Sim(new Controls{use=true});Sim(new Controls{use=true});Board(Step);
        RideNeed(!driving&&CanWalk(foot,.32f)&&handoff.owner==null&&human.gameObject.activeSelf,
            "rapid exit cancels the unsampled pose; no action cooldown");
        Sim(new Controls{use=true});Board(Step);
        RideNeed(driving,"same car accepts the next E; no pending cinematic input");

        RideFixture(car0);
        Sim(new Controls{use=true});
        for(int i=0;i<42;i++)Sim(default);
        Block(car.x,car.y,10,10);
        Rect noExit=walls[^1];since=doorStart;
        Sim(new Controls{use=true});
        RideNeed(driving&&doorStart==since&&warning=="U dveří není místo","blocked exit keeps the player and camera in the car");
        walls.Remove(noExit);

        RideFixture(car0);
        var body=profiles[car0.style];V ahead=F(yaw),outward=-Right(ahead);
        V jamb=car+outward*(body.w-.011f+Sin(15*Deg2Rad)*1.14f)+ahead*(body.cowl-.23f-Cos(15*Deg2Rad)*1.14f);
        Block(jamb.x,jamb.y,.15f,.15f);
        Rect noSwing=walls[^1];
        Sim(new Controls{use=true});Board(Step);
        RideNeed(driving&&(!carDoor||!carDoor.gameObject.activeSelf)&&ReadRideTransfer().door==0,
            "blocked cosmetic swing doesn't overlap obstruction and doesn't gate entry");
        walls.Remove(noSwing);

        RideFixture(car0);
        Sim(new Controls{use=true});
        for(int i=0;i<12;i++)Sim(default);
        var before=ReadRideTransfer();
        PauseShift();float held=clock;
        for(int i=0;i<30;i++)DeskIdle(.035f);
        var during=ReadRideTransfer();
        ResumeShift();
        RideNeed(held==clock&&before.show&&during.spot==before.spot&&during.door==before.door&&driving,
            "pause freezes a partially open door without buffering an interaction");
        reduceShake=true;Board(Step);
        RideNeed(driving&&handoff.owner==null&&!human.gameObject.activeSelf&&(!carDoor||!carDoor.gameObject.activeSelf),
            "still option cancels the pose and leaf without extra camera manipulation");
        Sim(new Controls{use=true});Board(Step);
        RideNeed(!driving&&human.gameObject.activeSelf&&CanWalk(foot)&&handoff.owner==null&&
            D(foot,new V(human.position.x,human.position.z))<.001f,"still option exits directly to the accepted ground pose");

        RideFixture(car0);
        BeginJob(true);
        var delivery=rides[1];
        // Preserve the actual restricted first E and parcel transfer state.
        foot=car0.p-Right(F(car0.yaw))*(car0.width+.55f)+F(car0.yaw)*.29f;
        Sim(new Controls{use=true});
        RideNeed(!driving&&carrying&&warning=="Na rozvoz vezmi auto Ranní","standard delivery refusal unchanged");
        foot=delivery.p+Right(F(delivery.yaw))*(delivery.width+.62f)+F(delivery.yaw)*.29f;
        Sim(new Controls{use=true});
        RideNeed(driving&&ride==delivery&&parcelIn==delivery&&!carrying,"delivery ownership and parcel move on the same E");
        for(int i=0;i<48;i++)Sim(default);
        Sim(new Controls{use=true});Board(Step);
        RideNeed(!driving&&carrying&&parcelIn==null&&CanWalk(foot),"delivery handoff still returns the parcel on the accepted exit");
        AbortJob();
        crowd.AddRange(agents);
    }

    void RideTransferFrames(){
        if(delay-->0)return;
        if(rideFrame==0){
            AuditRideTransfer();
            if(rideFailures!=0){Application.Quit(2);return;}
        }
        if(rideFrame==4){Debug.Log("ROUTE PASS – ordinary vehicle entry / exit and matching control traces");Application.Quit();return;}
        var r=rides[0];bool old=rideFrame%2==0,exit=rideFrame>=2;
        RideFixture(r);rideTransferBase=old;
        Sim(new Controls{use=true});
        if(exit){
            for(int j=0;j<48;j++)Sim(default);
            Sim(new Controls{use=true,axes=V.up,shift=true});
        }
        for(int j=0;j<(exit?14:16);j++)Sim(exit?new Controls{axes=V.up,shift=true}:default);
        if(atmosphere)atmosphere.SetTime(9.4f);
        hideHud=true;Draw(Step);
        V right=Right(F(yaw))*(exit?1:-1);
        Vector3 aim=P(r.p,Footing(r.p)+.74f),eye=aim+P(right*4.5f-F(yaw)*2.8f,5.1f);
        cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye,Vector3.up));
        cam.fieldOfView=36;
        string file=$"transfer-{rideFrame+1:00}-{(exit?"walk-away":"boarding")}-{(old?"before":"after")}.png";
        CaptureFrame(Path.Combine(folder,file));delay=5;rideFrame++;
        rideTransferBase=false;
    }
}
