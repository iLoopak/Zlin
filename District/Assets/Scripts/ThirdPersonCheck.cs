using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    // ./check.command ThirdPerson 1440 833 -thirdPersonCheck -batchmode
    // Drives the existing simulation, game rig and screenshot path, not a
    // separate studio camera. No checkpoint, preference or cursor writes.
    int shoulderFailures;
    void ShoulderNeed(bool good,string message){
        if(!good)shoulderFailures++;
        Debug.Log($"SHOULDER {(good?"ok":"FAIL")} {message}");
    }
    void ShoulderFrames(){
        if(delay-->0)return;
        switch(stage){
        case 0:{
            Draw(1);
            var head=cam.WorldToViewportPoint(P(foot,HeroFooting(foot)+1.85f));
            var boot=cam.WorldToViewportPoint(P(foot,HeroFooting(foot)));
            ShoulderNeed(ShoulderView&&shoulderLive&&cam.nearClipPlane<.1f&&
                V.Dot(OnPlan(cam.transform.position)-foot,F(facing))< -2.7f&&
                head.x<.49f&&head.x>.12f&&head.y<.92f&&boot.y>.035f&&head.y-boot.y>.36f,
                $"behind player, head {head.x:F2}/{head.y:F2} boot {boot.y:F2}");
            Checkpoint("00-shoulder");return;
        }
        case 1:{
            float turnFrom=facing;
            V start=foot;
            V forward=ShoulderAxes(V.up,new(90/.14f,35),0,0,false);
            var c=new Controls{axes=V.up,walkAxes=forward,shift=true};
            for(int i=0;i<30;i++)Sim(c);
            Draw(30*Step);
            ShoulderNeed(Abs(DeltaAngle(bearing,turnFrom+90))<.05f&&
                V.Dot((foot-start).normalized,F(bearing))>.99f&&
                Abs(DeltaAngle(facing,bearing))<.05f&&Abs(velocity.magnitude-6.4f)<.01f,
                "quarter turn, forward sprint and body steering");
            ShoulderNeed(V.Dot(ShoulderAxes(V.right,V.zero,0,0,false),Right(F(bearing)))>.999f,
                "lateral movement uses the same camera heading");
            Checkpoint("01-sprint");return;
        }
        case 2:{
            foot=new(-13.4f,39.27f);velocity=walkMotion=V.zero;facing=180;
            ShoulderAxes(V.zero,V.zero,0,0,true);Draw(Step);
            ShoulderNeed(shoulderReach<.4f&&cam.transform.position.z<39.65f&&nearBody.Count>0,
                $"solid cafe front clipped arm immediately to {shoulderReach:F3}m");
            Checkpoint("02-wall");return;
        }
        case 3:{
            foot=new(-7.7f,36.1f);facing=0;
            V f=ShoulderAxes(V.up,V.zero,0,0,true);
            Draw(Step);
            ShoulderNeed(shoulderReach<1,"no snap on arm recovery");
            for(int i=0;i<145;i++)Sim(new Controls{axes=V.up,walkAxes=f});
            Draw(1);
            ShoulderNeed(Inside&&shoulderReach>1&&nearBody.Count==0&&
                Abs(DeltaAngle(bearing,0))<.01f,"walked through open door, body and arm restored");
            Checkpoint("03-cafe");return;
        }
        default:
            // Stage at the normal first car door. Use the same input frame
            // that would otherwise feed a rotated W into the steering code.
            ride=rides[0];velocity=walkMotion=V.zero;
            foot=ride.p-Right(F(yaw))*(ride.width+.55f)+F(yaw)*.29f;
            Sim(new Controls{axes=V.up,walkAxes=V.left,use=true});Draw(Step);
            ShoulderNeed(driving&&input.axes==V.up&&!shoulderLive&&cam.nearClipPlane==.5f,
                "normal car camera and unrotated throttle on entry");
            for(int i=0;i<60;i++)Sim(default);
            Sim(new Controls{use=true});Draw(Step);
            ShoulderNeed(!driving&&!shoulderLive,"normal door transfer on exit");
            for(int i=0;i<55;i++)Sim(default);
            Draw(55*Step);
            ShoulderNeed(shoulderLive&&Abs(DeltaAngle(bearing,facing))<.05f,"back on foot after door settles");
            gallery.active=true;Follow(Step);
            ShoulderNeed(!shoulderLive&&Abs(cam.nearClipPlane-.5f)<.001f,"activity restores original near plane");
            gallery.active=false;
            if(shoulderFailures>0){Debug.LogError($"SHOULDER {shoulderFailures} errors");Application.Quit(2);}
            else {Debug.Log("ROUTE PASS – third-person free roam");Application.Quit();}
            return;
        }
    }
}
