using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

// ./drive.command -driveFeelCheck; no camera capture or graphics device required.
// Same fixed ticks, handling profiles, contact and closed-course score in both modes.
public partial class District {
    void CheckDriveFeel(){
        enabled=false;
        ride=new Ride{label="zkušební",style=5,h=compact,home=yardStart};
        rides.Add(ride);
        YardCollisionGeometry();
        DriveFeelFixtures();
        if(failures==0)Debug.Log("DRIVE FEEL PASS");
        else Debug.LogError("DRIVE FEEL FAIL "+failures);
        Application.Quit(failures==0?0:2);
    }

    void DriveFeelFixtures(){
        int Settle(bool old,float next){
            driveFeelLegacy=old;
            float steer=1;
            for(int i=1;i<90;i++){
                steer=DriveSteer(steer,next,estate.steerRate);
                if(steer<=0)return i;
            }
            return 90;
        }
        int prior=Settle(true,0),now=Settle(false,0),reversePrior=Settle(true,-1),reverseNow=Settle(false,-1);
        Debug.Log($"DRIVE FEEL neutral old={prior} new={now} ticks; opposite old={reversePrior} new={reverseNow} ticks");
        Expect(now<prior&&reverseNow<reversePrior&&now>=6,"more immediate neutral and countersteer");
        driveFeelLegacy=false;float startNew=DriveSteer(0,1,compact.steerRate);
        driveFeelLegacy=true;float startOld=DriveSteer(0,1,compact.steerRate);
        Expect(startNew==startOld,"initial bend unchanged");
        driveFeelLegacy=false;
        Expect(DriveSteer(.8f,.3f,compact.steerRate)<.8f&&DriveSteer(.01f,-.2f,compact.steerRate)>=-.2f,"analogue range bounded");

        (float side,V p,float speed) Slide(bool old,bool wet,bool curve){
            driveFeelLegacy=old;yardWet=wet;YardReset();
            ride.vel=V.up*11;
            float side=0;
            for(int i=0;i<24;i++){
                DriveStep(ride,new Controls{axes=new(curve?1:0,curve?0:1),brake=curve});
                side=Max(side,SideLoad(ride));
            }
            return (side,ride.p,ride.vel.magnitude);
        }
        var original=Slide(true,true,true);
        var dry=Slide(false,false,true);
        var wet=Slide(false,true,true);
        var straight=Slide(false,false,false);
        var wetStraight=Slide(false,true,false);
        Debug.Log($"DRIVE FEEL peak slide old={original.side:F3} dry={dry.side:F3} wet={wet.side:F3}");
        Expect(dry.side==original.side&&wet.side>dry.side*1.03f,"wet handbrake arc retains a little more lateral motion");
        Expect(wet.speed<=11-24*compact.handbrake*Step+.001f&&wet.side<3.8f,"handbrake still sheds speed; no runaway slide");
        Expect(straight.p==wetStraight.p&&straight.speed==wetStraight.speed,"dry and wet identical with straight input");
        Expect(collisions==0,"isolated arcs did not use any obstacle");
        ride.vel=V.up*13;ride.yaw=0;ride.yawRate=105;
        driveFeelLegacy=false;V advance=CurveLead(ride);
        driveFeelLegacy=true;V former=CurveLead(ride);
        driveFeelLegacy=false;
        Expect(advance.x>1&&advance.magnitude<2.8f&&former==V.zero,"look-ahead weighted toward curve and capped");
        ride.vel=V.down*6;Expect(CurveLead(ride)==V.zero,"no anticipation in reverse");
        ride.vel=V.up*13;ride.hitAt=clock;Expect(CurveLead(ride)==V.zero,"no anticipation immediately after impact");

        foreach(bool old in new[]{true,false}){
            driveFeelLegacy=old;
            foreach(bool rain in new[]{false,true}){
                yardWet=rain;YardReset();
                Expect(Free(ride,ride.p,ride.yaw),"start clear");
                for(int t=0;t<2700&&yardState!=YardState.Done&&yardState!=YardState.Miss;t++){
                    V goal=yardGate<yardGates.Length?yardGates[yardGate].p+V.up*.37f:yardBox;
                    var c=Drive(goal,7);
                    if(yardGate==yardGates.Length&&D(ride.p,goal)<2.7f)c=new Controls{brake=true};
                    YardStep(c);
                }
                Debug.Log($"DRIVE FEEL course {(old?"old":"new")} {(rain?"wet":"dry")} {yardSeconds:F3}s {yardGate} gates at {ride.p} {yardState} {collisions-yardHits} hits");
                Expect(yardState==YardState.Done&&yardGate==yardGates.Length&&collisions==yardHits&&Free(ride,ride.p,ride.yaw),
                    "both controls finish dry/wet circuit clean");
            }
        }
        YardReset();
        Expect(ride.p==yardStart&&yardState==YardState.Ready&&yardGate==0&&yardBestDry>0&&yardBestWet>0,
            "retry resets course, tracks separate clean bests");
        for(int i=0;i<450&&yardState!=YardState.Miss;i++)YardStep(new Controls{axes=V.up});
        Expect(yardState==YardState.Miss&&yardGate==0&&collisions==yardHits,"missing a gate is legible and fail-safe");
        YardReset();
        var g=yardGates[0];
        ride.p=g.p+new V(g.half,-6);
        for(int i=0;i<350&&collisions==yardHits;i++)YardStep(new Controls{axes=V.up});
        Expect(collisions>yardHits&&Free(ride,ride.p,ride.yaw),"physical gate post remains solid at pace");
    }
}
