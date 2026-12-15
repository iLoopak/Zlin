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
    bool GateHeroInFrame(){
        var head=cam.WorldToViewportPoint(P(foot,HeroFooting(foot)+1.85f));
        var sole=cam.WorldToViewportPoint(P(foot,HeroFooting(foot)));
        return nearBody.Count==0&&head.z>cam.nearClipPlane&&sole.z>cam.nearClipPlane&&
            head.x>.06f&&head.x<.94f&&sole.x>.06f&&sole.x<.94f&&head.y<.98f&&sole.y>.02f;
    }
    void ShoulderGate(){
        void Place(float z,bool north){
            foot=new(204.5f,z);velocity=walkMotion=V.zero;facing=north?0:180;
            if(thirdPerson)ShoulderAxes(V.zero,V.zero,0,0,true);
            Draw(1);
        }
        void Look(float pitch,float wheel){
            ShoulderAxes(V.zero,new(0,(shoulderPitch-pitch)/.115f),0,wheel,false);
            Draw(1);
        }
        void WalkGate(bool north){
            Place(north?60.1f:77f,north);
            Look(55,-10000);
            V direction=F(shoulderYaw);
            var input=new Controls{axes=V.up,walkAxes=direction};
            float highestEye=-100,maxExtension=0;
            int samples=0;bool framed=true,entered=false,emerged=false;
            for(int i=0;i<690;i++){
                Sim(input);
                if(i%3!=2)continue;
                float before=shoulderReach;
                Draw(3*Step);
                maxExtension=Max(maxExtension,shoulderReach-before);
                var p=cam.transform.position;
                if(p.x>202.05f&&p.x<206.95f&&p.z>61.74f&&p.z<74.46f){
                    // Geometry readback: inner brick span, not the cast box.
                    entered=true;samples++;highestEye=Max(highestEye,p.y);
                    framed&=GateHeroInFrame()&&Shader.GetGlobalFloat("_Arch")<.5f;
                }
                if(north?foot.y>81.5f:foot.y<55){
                    emerged=true;break;
                }
            }
            ShoulderNeed(entered&&samples>30&&highestEye<1.10f&&framed,
                $"arcade {(north?"north":"south")}: no roof cutaway, highest eye {highestEye:F3}m in {samples} frames");
            ShoulderNeed(emerged&&maxExtension<.27f&&shoulderReach>2.65f,
                $"arcade {(north?"north":"south")}: exit extends smoothly to {shoulderReach:F3}m, max {maxExtension:F3}m/frame");
        }

        Place(68.1f,true);
        ShoulderNeed(shoulderLive&&Shader.GetGlobalFloat("_Arch")<.5f&&GateHeroInFrame(),
            "arcade: standing avatar and covered span at street eye level");
        Look(-18,-10000);
        ShoulderNeed(shoulderReach>2.30f&&GateHeroInFrame()&&cam.transform.position.y<1.10f,
            $"arcade: low eye angle retains the full avatar at {shoulderReach:F3}m");
        WalkGate(true);WalkGate(false);
        // Dispatch and shader match the unflagged player while the test uses
        // the same route. Do not mix the test's state into the car handoff.
        LeaveShoulder();thirdPerson=false;Place(68.1f,true);
        ShoulderNeed(!shoulderLive&&cam.nearClipPlane>.49f&&Shader.GetGlobalFloat("_Arch")>.5f,
            "arcade: original overhead cutaway when opt-in off");
        thirdPerson=true;
        Place(68.1f,true);Look(55,-10000);
        ShoulderNeed(shoulderLive&&GateHeroInFrame()&&cam.transform.position.y<1.10f,
            $"arcade: raised angle safely framed at eye Y={cam.transform.position.y:F3}");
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
        case 4:
            ShoulderGate();
            Checkpoint("04-arcade");return;
        default:
            // Stage at the normal first car door. Use the same input frame
            // that would otherwise feed a rotated W into the steering code.
            ride=rides[0];velocity=walkMotion=V.zero;
            foot=ride.p-Right(F(yaw))*(ride.width+.55f)+F(yaw)*.29f;
            ShoulderAxes(V.zero,V.zero,0,0,true);Draw(1);
            float heading=shoulderYaw;
            Sim(new Controls{axes=V.up,walkAxes=V.left,use=true});Draw(Step);
            ShoulderNeed(driving&&input.axes==V.up&&shoulderLive&&cam.nearClipPlane<.1f&&
                Abs(DeltaAngle(bearing,heading))<.05f,
                "close third-person car camera and unrotated throttle on entry");
            for(int i=0;i<60;i++)Sim(default);
            Sim(new Controls{use=true});Draw(Step);
            ShoulderNeed(!driving&&shoulderLive,"continuous close orbit through the exit handoff");
            for(int i=0;i<55;i++)Sim(default);
            Draw(55*Step);
            ShoulderNeed(shoulderLive&&Abs(DeltaAngle(bearing,heading))<.05f,"back on foot with the same orbit yaw");
            gallery.active=true;Follow(Step);
            ShoulderNeed(!shoulderLive&&Abs(cam.nearClipPlane-.5f)<.001f,"activity restores original near plane");
            gallery.active=false;
            if(shoulderFailures>0){Debug.LogError($"SHOULDER {shoulderFailures} errors");Application.Quit(2);}
            else {Debug.Log("ROUTE PASS – third-person free roam");Application.Quit();}
            return;
        }
    }
}
