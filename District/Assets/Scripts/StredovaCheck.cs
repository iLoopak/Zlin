using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    bool stredovaProof;
    V[] stredovaProofRoute;
    readonly System.Collections.Generic.List<Agent> stredovaTraffic=new();
    int stredovaProbeKey,stredovaProofTicks,stredovaCrashStart,stredovaProofZones;
    float stredovaProofDistance,stredovaStall;
    readonly (string name,V p,float heading,float scale)[] stredovaViews={
        ("01-napojeni-okruzni",new V(906.2f,1047.77f),252f,.91f),
        ("02-prechod-z-okruzni",new V(1038.1154f,1143.8068f),251f,1.05f),
        ("03-jednosmerka-stredova",new V(1061.4f,1176.7f),179f,.75f)
    };
    void StredovaProofFail(string why){
        Debug.LogError("STŘEDOVÁ FAIL – "+why);Application.Quit(2);
    }
    void StredovaFrames(){
        if(delay-->0)return;
        bool reference=TrailFlag("-stredovaBase");
        if(stage==0){
            if(reference){
                if(stredovaDrive!=null||CanDrive(new V(924.2f,1053.3f),65.9f)){
                    StredovaProofFail("reference enabled the motor road");return;
                }
                stage=2;return;
            }
            var b=stredovaDrive;
            if(b==null||vrsava==null){StredovaProofFail("missing road or adjacent grade/foot source");return;}
            // The through route is tested with the supplied crossover and the
            // actual eight-point footprint against registered scene colliders.
            stredovaProofRoute=b.route;
            // Do not mistake a frozen moving trolleybus or car for a kerb.
            // Keep every stationary parked-car/collision fixture in place,
            // and restore traffic for the captures. Service is tested separately.
            foreach(var a in crowd)
                if(!a.person&&StredovaDriveEdge(a.p)>-5.8f)stredovaTraffic.Add(a);
            foreach(var a in stredovaTraffic)crowd.Remove(a);
            if(ride.style!=3){StredovaProofFail("expected default crossover");return;}
            for(int i=1;i<b.route.Length;i++){
                V a=b.route[i-1],p=b.route[i],q=b.route[Min(i+1,b.route.Length-1)];
                var hit=ContactAt(ride,p,Angle(q-a));
                float rise=Abs(Grade(p.x,p.y)-Grade(a.x,a.y));
                if(hit.kind!=0||rise>.36f){
                    StredovaProofFail($"chassis contact {hit.kind} at station {i} {p}, grade tick {rise:F3}m, wall {hit.wall}, moving at {hit.agent?.p}");return;
                }
            }
            if(!CanDrive(new V(898.3f,1040.3f),64f)||!CanDrive(new V(899.9f,1047.4f),245f)
                ||!CanDrive(new V(915.3f,1054.9f),245f)){
                StredovaProofFail("old/new seam cannot carry both directions");return;
            }
            foreach(var crossing in b.crossings){
                V along=(crossing.b-crossing.a).normalized;
                V centre=(crossing.a+crossing.b)*.5f;
                for(int i=0;i<13;i++){
                    var p=V.Lerp(crossing.a,crossing.b,(i+.5f)/13f);
                    if(!CanWalk(p,.25f)||Abs(Grade(p.x,p.y)-Grade(centre.x,centre.y))>2.9f){
                        StredovaProofFail($"crossing {crossing.id} fails approach at {p}");return;
                    }
                }
                if(crossing.id==388170103&&(CanDrive(centre,Angle(Right(along)))||StredovaDriveEdge(centre)>=0)){
                    StredovaProofFail("public pedestrian route becomes a motor shortcut");return;
                }
            }
            V one=(b.one[2]+b.one[3])*.5f,good=(b.one[3]-b.one[2]).normalized;
            if(!StredovaWrongWay(one,-good*3)||StredovaWrongWay(one,good*3)
                ||CanDrive(new V(1057.1f,1172.4f),49f)
                ||CanDrive(new V(1080.5f,1188.9f),42f)
                ||CanDrive(new V(2018.2f,1489f),130f)){
                StredovaProofFail("island, one-way, north cap or forest guard");return;
            }
            foot=focus=car=b.route[0];yaw=Angle(b.route[1]-car);
            driving=true;ride.vel=V.zero;ride.steer=0;hideHud=true;
            stredovaCrashStart=collisions;stredovaProbeKey=0;stage++;
            Debug.Log($"STŘEDOVÁ static • {b.route.Length-1} chassis samples, five checked crossings, both seam lanes, legal return, protected island and forest.");
            return;
        }
        if(stage==1){
            var route=stredovaProofRoute;
            for(int i=0;i<224;i++){
                int k=stredovaProbeKey;
                while(k<route.Length-1 && D(car,route[k+1])<D(car,route[k]))k++;
                stredovaProbeKey=k;
                if(car.x>904&&k<route.Length/2)stredovaProofZones|=1;
                if(car.y>1177&&car.x>1043&&car.x<1064)stredovaProofZones|=2;
                if(car.x<899&&k>route.Length*3/4)stredovaProofZones|=4;
                if(k>=route.Length-3&&D(car,route[^1])<1.17f){
                    if(stredovaProofZones!=7||stredovaProofDistance<465||collisions!=stredovaCrashStart){
                        StredovaProofFail("did not legally drive the whole circuit back to S2");return;
                    }
                    Debug.Log($"STŘEDOVÁ drove {stredovaProofDistance:F1} m on the standard car integrator in {stredovaProofTicks*Step:F1}s, no impacts.");
                    driving=false;ride.vel=V.zero;
                    crowd.AddRange(stredovaTraffic);stredovaTraffic.Clear();
                    stage++;return;
                }
                // Speed/heading inputs only; no pose updates after the spawn.
                // Keep pedestrian crossings and static road furniture in
                // the world. The traffic clock remains frozen for this test.
                int target=Min(route.Length-1,k+7);
                V aim=route[target]-car;
                float error=DeltaAngle(yaw,Angle(aim));
                float gas=speed<3.65f?1:speed>4.25f?-.40f:0;
                V was=car;
                float curv=Sin(error*Deg2Rad)*2/Max(1,aim.magnitude);
                float authority=ride.h.yawPerSpeed*Deg2Rad*Lerp(1,ride.h.fastSteer,Clamp01(speed/ride.h.top));
                DriveStep(ride,new Controls{axes=new(Clamp(curv/authority,-1,1),gas)});
                float dx=D(was,car);
                stredovaProofDistance+=dx;
                stredovaStall=dx<.001f?stredovaStall+Step:0;
                if(++stredovaProofTicks>26000||stredovaStall>2.66f||collisions!=stredovaCrashStart||
                    D(car,route[k])>2.8f||StredovaWrongWay(car,ride.vel)){
                    StredovaProofFail($"driver at sample {k}, car {car}, expected {route[k]}, yaw {yaw:F1}, impacts {collisions-stredovaCrashStart}");return;
                }
            }
            return;
        }
        if(stage-2<stredovaViews.Length){
            var shot=stredovaViews[stage-2];
            foot=focus=shot.p;
            magnification=shot.scale;orbit=desiredOrbit=shot.heading;hideHud=true;
            Draw(2);Checkpoint(shot.name);return;
        }
        Debug.Log(reference?"ROUTE PASS – Středová reference; original drive limit intact."
            :"ROUTE PASS – Okružní / Středová, real road, legal continuous return and protected walking route.");
        Application.Quit();
    }
}
