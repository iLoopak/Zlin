using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

// ./check.command bench 1440 833 -fast -benchCheck -batchmode
// Add -benchFrames for the same Park Komenského camera before and after.
public partial class District {
    bool benchCheck,benchFrames,benchFast;
    int benchFrame,benchDelay;
    V benchApproach;
    V benchStart;
    LooseProp benchSubject;
    static readonly V parkBenchStart=new(545.71f,67.45f);
    static readonly V parkBenchNext=new(549.05f,66.12f);
    LooseProp FindBench(V p){
        foreach(var b in looseByWall.Values)if(b.profile.kind==LooseKind.ParkBench&&(b.p-p).sqrMagnitude<.0016f)return b;
        return null;
    }
    void CheckBench(){
        if(benchFrame>0){BenchFrame();return;}
        var a=FindBench(parkBenchStart);var neighbor=FindBench(parkBenchNext);
        Expect(a!=null&&neighbor!=null&&a!=neighbor,"the two authored benches off the Komenského footpath are distinct");
        if(a==null||neighbor==null){FinishBenchCheck();return;}
        var r=ride;
        foreach(float heading in new[]{47f,18,0,65,90,180,253,270,330}){
            V aim=F(heading);
            // Use the real swept hull to select a clear start near the
            // occupied bench; the fixture doesn't change map geometry.
            r.yaw=heading;
            V start=a.p-aim*(CarShape(r).half+LooseHull(a).Radius(-aim)+.09f);
            float run=0;
            for(;run<.90f;run+=.035f){
                V p=start+aim*run;
                var hit=ContactAt(r,p,heading);
                if(hit.kind==0)continue;
                if(hit.prop==a&&run>0){benchStart=p-aim*.047f;benchApproach=aim;}
                break;
            }
            if(benchApproach!=V.zero)break;
        }
        Expect(benchApproach!=V.zero,"a clear approach uses the exact park bench collision owner");
        if(benchApproach==V.zero){FinishBenchCheck();return;}
        driving=true;benchSubject=a;r.p=benchStart;r.yaw=Angle(benchApproach);r.vel=V.zero;
        int n=collisions;
        for(int i=0;i<8;i++){clock+=Step;AdvanceRide(r,benchApproach*2.35f,r.yaw);}
        Expect(!a.detached&&walls.Contains(a.upright)&&collisions==n+1&&r.health>99,"a parking bump leaves the bench upright and doesn't wreck the car");
        for(int i=0;i<18;i++){clock+=Step;AdvanceRide(r,benchApproach*2.35f,r.yaw);}
        Expect(collisions==n+1&&!a.detached,"holding the same gentle contact does not stack damage");
        r.p-=benchApproach*.55f;AdvanceRide(r,V.zero,r.yaw);r.p=benchStart;r.vel=V.zero;
        r.health=100;
        Expect(!CarShape(r).Meets(LooseHull(a),out _),"valid separation and original hull before strong contact");
        if(benchFrames){benchFrame=1;BenchFrame();return;}
        StrongBenchContact(a,neighbor);
        BenchResetCheck(a,neighbor);
        FinishBenchCheck();
    }
    void StrongBenchContact(LooseProp a,LooseProp neighbor){
        var r=ride;
        int n=collisions;
        r.p=benchStart;r.yaw=Angle(benchApproach);r.vel=benchApproach*(benchFast?PlayerTop(r.h):14.5f);
        for(int i=0;i<4&&!a.detached;i++){
            clock+=Step;
            DriveStep(r,new Controls{axes=V.up});
            StepLooseProps();
        }
        Expect(a.detached&&!walls.Contains(a.upright)&&!neighbor.detached&&walls.Contains(neighbor.upright),
            "strong contact tips only the one struck bench and retires its old solid");
        Expect(r.health>70&&r.health<100&&r.Alive&&collisions==n+1,
            "healthy crossover takes one bounded hit from the bench, not a write-off");
        bool clipped=false;
        for(int i=0;i<85;i++){
            clock+=Step;
            if(r.vel!=V.zero)DriveStep(r,default);
            StepLooseProps();
            if(a.detached)clipped|=CarShape(r).Meets(a.pose.hull,out _);
        }
        Expect(a.detached&&a.progress>=.99f&&D(a.p,a.pose.origin)>.4f&&D(a.p,a.pose.origin)<1.33f&&Abs(a.pose.tip)>72,
            "seat, legs and contact body move and settle within their bounded arc");
        Expect(!clipped&&!Solid(a.p,.10f)&&Solid(a.pose.hull.p,.12f)&&collisions==n+1,
            "the old spot is walkable, the resting shape is solid, no repeat impact or car overlap");
        Expect(!neighbor.detached&&Solid(neighbor.p,.11f)&&Free(r,r.p,r.yaw),"adjacent bench and car separation survive");
        Note($"BENCH TEST old {a.p} settled {a.pose.hull.p} health {r.health:F1} impacts {collisions-n}");
    }
    void BenchResetCheck(LooseProp a,LooseProp neighbor){
        var old=a.pose.hull.p;
        ResetLooseProps();ResetLooseProps();
        Expect(!a.detached&&!neighbor.detached&&detachedProps.Count==0&&movingProps.Count==0&&
            walls.FindAll(w=>w==a.upright).Count==1&&Solid(a.p,.10f)&&!Solid(old,.08f),
            "retry/reset restores exactly one upright bench and retires fallen collision");
    }
    void BenchFrame(){
        if(benchDelay-->0)return;
        var a=benchSubject;string name;
        switch(benchFrame++){
            case 1:
                if(atmosphere){atmosphere.SetTime(12.6666);atmosphere.Refresh();}
                SnapView();name="01-lavicka-pred.png";break;
            case 2:
                StrongBenchContact(a,FindBench(parkBenchNext));name="02-lavicka-po.png";break;
            case 3:
                BenchResetCheck(a,FindBench(parkBenchNext));name="03-lavicka-znovu.png";break;
            default:FinishBenchCheck();return;
        }
        Draw(0);
        V spot=a.p+new V(1.7f,-.2f);
        Vector3 subject=Ground(spot,.55f);
        cam.fieldOfView=38;
        cam.transform.position=subject+new Vector3(-3.2f,16.9f,-13.1f);
        cam.transform.LookAt(subject);
        CaptureFrame(Path.Combine(folder,name));
        benchDelay=4;
    }
    void FinishBenchCheck(){
        enabled=false;
        if(failures==0)Debug.Log("ROUTE PASS – bench contact");
        else Debug.LogError($"BENCH FAIL {failures}");
        Application.Quit(failures==0?0:2);
    }
}
