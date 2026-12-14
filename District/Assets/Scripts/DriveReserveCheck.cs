using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

// ./drive.command -driveReserveCheck. Uses the real player controller and
// swept contacts; empty ground isolates pace from traffic and camera timing.
public partial class District {
    void CheckDriveReserve(){
        enabled=false;
        var profilesForCheck=new (int style,Handling h)[]{(3,crossover),(5,compact),(2,estate),
            (0,hatchback),(1,sedan),(4,deliveryVan)};
        foreach(var (style,h) in profilesForCheck){
            var r=new Ride{label=h.name,style=style,h=h};ride=r;rides.Add(r);driving=true;
            void Stage(V p,float forward=0){r.p=p;r.vel=V.up*forward;r.yaw=r.steer=r.yawRate=0;r.health=100;ReleaseRideContacts(r);}
            float Straight(bool wet,bool story){
                feelWetness=wet?1:0;job=story?Job.Active:Job.None;
                Stage(new V(120,-110));
                for(int i=0;i<650;i++)DriveStep(r,new Controls{axes=V.up});
                return speed;
            }
            float prior=Straight(false,true),dry=Straight(false,false),wet=Straight(true,false);
            Expect(Abs(prior-h.top)<.012f&&dry>prior*1.36f&&Abs(dry-PlayerTop(h))<.05f&&Abs(dry-wet)<.02f,
                $"{h.name}: unchanged story pacing, higher dry and wet free-roam speed");
            job=Job.None;float dryTurn=0;
            foreach(float rain in new[]{0f,1f}){
                feelWetness=rain;
                Stage(new V(120,-55),dry*.9f);
                float side=0;
                for(int i=0;i<32;i++){
                    DriveStep(r,new Controls{axes=new(.86f,1)});
                    side=Max(side,SideLoad(r));
                }
                float bend=Abs(DeltaAngle(0,r.yaw));
                if(rain==0)dryTurn=bend;
                Expect(bend>5&&bend<35&&Abs(bend-dryTurn)<3&&side<2.85f&&Free(r,r.p,r.yaw),
                    $"{h.name}: controlled full-speed bend {(rain==0?"dry":"wet")}");
            }
            float brakeDist=0,handDist=0;
            for(int i=0;i<2;i++){
                Stage(new V(120,-65),dry);
                V start=r.p;
                for(int t=0;t<270&&speed>.025f;t++)
                    DriveStep(r,i==0?new Controls{axes=V.down}:new Controls{brake=true});
                float travel=D(start,r.p);
                if(i==0)brakeDist=travel;else handDist=travel;
                Expect(Abs(speed)<.25f&&travel<34&&Free(r,r.p,r.yaw),$"{h.name}: {(i==0?"brake":"handbrake")} stops a fast car predictably");
            }
            Stage(new V(120,-45));
            for(int i=0;i<310;i++)DriveStep(r,new Controls{axes=V.down});
            Expect(Abs(speed+h.reverse)<.034f,$"{h.name}: reverse limit unchanged");
            Debug.Log($"DRIVE RESERVE {h.name} km/h {prior*3.6f:F1} -> {dry*3.6f:F1}; wet {wet*3.6f:F1}; S {brakeDist:F1} m; space {handDist:F1} m");
            rides.Remove(r);
        }
        // The real impact path looks up a transform even with audio off.
        // Keep this synthetic ride independent of the scene and renderer.
        var fast=new Ride{label="test reserve",style=1,h=sedan,
            model=new GameObject("Drive reserve contact fixture").transform};
        ride=fast;rides.Add(fast);alarmAt=100;
        var light=new V(130,-43);RoundBase(light,.115f);
        void Toward(V p,float gap){
            fast.p=p-V.up*(CarShape(fast).half+gap);fast.yaw=0;fast.health=100;
            fast.vel=V.up*PlayerTop(fast.h);ReleaseRideContacts(fast);
        }
        Toward(light,.31f);int n=collisions;
        DriveStep(fast,new Controls{axes=V.up});
        Expect(collisions==n+1&&Free(fast,fast.p,fast.yaw)&&fast.p.y<light.y-CarShape(fast).half,
            "thin post still resolves at full free-roam speed, without tunnelling");
        var barrier=new V(138,-43);Block(barrier.x,barrier.y,6,.22f);
        Toward(barrier,.31f);n=collisions;
        DriveStep(fast,new Controls{axes=V.up});
        Expect(collisions==n+1&&Free(fast,fast.p,fast.yaw)&&fast.p.y<barrier.y-CarShape(fast).half&&fast.health<40,
            "heavy barrier keeps its existing impact consequence at full speed");
        if(failures==0)Debug.Log("DRIVE RESERVE PASS");
        else Debug.LogError($"DRIVE RESERVE FAIL {failures}");
        Application.Quit(failures==0?0:2);
    }
}
