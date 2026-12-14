using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    int quarterFailures,quarterRoadBefore;
    float quarterPoseHeading,quarterPoseClock,quarterAvatarBefore,quarterHorizonBefore,quarterDriveFov,quarterDriveYaw;
    V quarterPoseFoot,quarterRideAt;
    Vector3 quarterDriveEye,quarterDriveForward;
    void QuarterNeed(bool ok,string what){
        if(!ok)quarterFailures++;
        Debug.Log($"THREE QUARTER {(ok?"ok":"FAIL")} {what}");
    }
    void QuarterStage(V p,float heading){
        foot=p;facing=heading;velocity=walkMotion=V.zero;
        SnapView();Draw(1);
    }
    void QuarterPreset(bool above,float heading){
        LeaveShoulder();threeQuarter=above;
        // Hold the person and simulation at the identical pose for both takes.
        // Control yaw through the real rig rather than placing a photo camera.
        ShoulderAxes(V.zero,V.zero,0,0,true);
        ShoulderAxes(V.zero,new V(DeltaAngle(shoulderYaw,heading)/.14f,0),0,0,false);
        Follow(1);
    }
    static bool QuarterInFrame(Vector3 v)=>v.z>.08f&&v.x>.03f&&v.x<.97f&&v.y>.015f&&v.y<.985f;
    int QuarterRoadMarks(){
        // Use the ordinary street and inbound lane axes at the Březnická
        // junction. This checks their inclusion in the frustum, not occlusion.
        int n=0;
        for(int x=100;x<=140;x+=2)
            foreach(float z in new[]{Street(x)-2,Street(x),BusZ(x),EastZ(x),EastZ(x)-3})
                if(QuarterInFrame(cam.WorldToViewportPoint(Ground(new V(x,z)))))n++;
        return n;
    }
    int QuarterCornerGround(){
        int n=0;
        for(int x=-8;x<=12;x+=2)for(int z=20;z<=36;z+=2)
            if(QuarterInFrame(cam.WorldToViewportPoint(Ground(new V(x,z)))))n++;
        return n;
    }
    V QuarterDesiredBoom(out float rise){
        V d=F(shoulderYaw);
        float pitch=(shoulderPitch+QuarterLift)*Deg2Rad;
        rise=Sin(pitch)*shoulderLength;
        return Right(d)*QuarterSide-d*(Cos(pitch)*shoulderLength);
    }
    bool QuarterCafePlanter(){
        // Frontage registers the planter's round base in café-local space;
        // Block() maps (8.69,-8.137) to (-5.39,38.987) in the world.
        V expected=new(-5.39f,38.987f);
        foreach(var b in roundBases){
            if(D(b.center,expected)>.01f)continue;
            V delta=QuarterDesiredBoom(out float rise),dir=delta.normalized;
            float clear=ShoulderClearance(delta,rise,shoulderGround);
            float eye=D(OnPlan(cam.transform.position),foot);
            Footprint Strip(float run)=>new(foot+dir*(run*.5f),dir,run*.5f+EyeMargin,EyeMargin);
            // Bracket contact against this single authored circle. The crop
            // must agree with the live cast and not an arbitrary shorter arm.
            bool before=Strip(Max(0,eye-.018f)).Meets(b.center,b.width*.5f,out _);
            bool after=Strip(eye+.018f).Meets(b.center,b.width*.5f,out _);
            Debug.Log($"THREE QUARTER PLANTER center={b.center} radius={b.width*.5f:F3} eye={eye:F3} allowed={clear:F3}/{delta.magnitude:F3} bracket={before}/{after}");
            return Abs(eye-clear)<.018f&&eye<delta.magnitude-.8f&&!before&&after;
        }
        Debug.LogError("THREE QUARTER expected café planter absent from the round-base registry");
        return false;
    }
    void QuarterCornerRecovery(){
        // Turn left without moving Vojta. The wider arm clears this planter
        // down the open sidewalk, then lengthens over several camera updates.
        float blocked=shoulderReach;
        ShoulderAxes(V.zero,new V(DeltaAngle(shoulderYaw,108)/.14f,0),0,0,false);
        V delta=QuarterDesiredBoom(out float rise);
        float clear=ShoulderClearance(delta,rise,shoulderGround);
        Follow(1/60f);
        float first=shoulderReach;
        for(int i=1;i<60;i++)Follow(1/60f);
        QuarterNeed(Abs(delta.magnitude-clear)<.018f&&clear-blocked>.8f&&
            first>blocked+.02f&&first<clear-.30f&&Abs(shoulderReach-clear)<.02f,
            $"corner: clear turn extends from {blocked:F3}m through {first:F3}m to {shoulderReach:F3}/{clear:F3}m");
    }
    void QuarterPair(bool above,float heading,string label,bool junction=false){
        QuarterPreset(above,heading);
        var eye=cam.transform.position;float floor=HeroFooting(foot);
        var head=cam.WorldToViewportPoint(P(foot,floor+1.85f));
        var sole=cam.WorldToViewportPoint(P(foot,floor));
        var horizon=cam.WorldToViewportPoint(eye+1000*P(F(bearing),0)).y;
        float mounted=(eye-P(foot,floor+StreetPivot)).magnitude;
        float middle=(head.y+sole.y)*.5f,height=head.y-sole.y;
        bool corner=label=="corner";
        int marks=junction?QuarterRoadMarks():corner?QuarterCornerGround():0;
        if(!above){
            quarterPoseFoot=foot;quarterPoseHeading=facing;quarterPoseClock=clock;
            quarterAvatarBefore=height;quarterHorizonBefore=horizon;quarterRoadBefore=marks;
            QuarterNeed(Abs(mounted-StreetArm)<.09f&&Abs(shoulderPitch-11)<.01f&&horizon<.72f,
                $"{label}: unaltered shoulder arm {mounted:F2}m, horizon {horizon:F2}");
        }else{
            QuarterNeed(foot==quarterPoseFoot&&facing==quarterPoseHeading&&clock==quarterPoseClock,
                $"{label}: same simulation clock and player pose");
            bool distance=corner?QuarterCafePlanter():mounted>7.5f&&mounted<8.9f;
            QuarterNeed(distance&&Abs(shoulderPitch-30)<.01f&&
                QuarterInFrame(head)&&QuarterInFrame(sole)&&nearBody.Count==0&&middle>.27f&&middle<.41f&&
                height<quarterAvatarBefore*.48f&&horizon>.96f&&horizon-quarterHorizonBefore>.28f,
                $"{label}: arm {mounted:F2}m, player center {middle:F2}, height {height:F2}, horizon {horizon:F2}");
            if(corner)QuarterNeed(marks>quarterRoadBefore,
                $"corner pavement sample points in frustum {quarterRoadBefore} → {marks}/99");
            if(junction)QuarterNeed(marks>quarterRoadBefore,
                $"Březnická road marks in frustum {quarterRoadBefore} → {marks}/105");
        }
        Debug.Log($"THREE QUARTER VIEW {label} clock={clock:F3} foot={foot} bearing={bearing:F1} samplePoints={marks}");
    }
    void QuarterCapture(string name){
        if(atmosphere){
            atmosphere.SetTime(14.5);atmosphere.RainAnimationTime=7.2f;atmosphere.Refresh();
        }
        Checkpoint(name);
    }
    void QuarterFrames(){
        if(delay-->0)return;
        switch(stage){
        case 0:
            var size=new V(1440,833);
            QuarterNeed(RemoteDrag(new V(100,100),size,true,true)==V.zero&&
                RemoteDrag(new V(200,120),size,true,false)==new V(100,20),
                "remote mouse drag uses absolute movement, not locked delta");
            QuarterNeed(RemoteDrag(new V(1440,120),size,true,false)==V.zero&&
                RemoteDrag(new V(900,120),size,true,false)==V.zero&&
                RemoteDrag(new V(950,125),size,true,false)==new V(50,5),
                "remote mouse exit and re-entry re-anchor without a jump");
            QuarterNeed(RemoteDrag(new V(960,130),size,false,false)==V.zero&&
                RemoteDrag(new V(440,230),size,true,true)==V.zero,
                "releasing and pressing again cannot move the camera");
            remoteDragReady=false;
            Draw(1);
            QuarterPair(false,124,"spawn");QuarterCapture("01-spawn-shoulder");return;
        case 1:
            QuarterPair(true,124,"spawn");QuarterCapture("02-spawn-three-quarter");return;
        case 2:{
            QuarterPreset(true,90);
            V start=foot;
            V move=ShoulderAxes(V.up,V.zero,0,0,false);
            var c=new Controls{axes=V.up,walkAxes=move};
            for(int i=0;i<350;i++)Sim(c);
            Draw(1);
            QuarterNeed(foot.x-start.x>12&&Abs(foot.y-start.y)<.10f&&Abs(DeltaAngle(facing,90))<.25f,
                $"walked to the actual café corner using camera-forward W: {foot}");
            QuarterPair(false,124,"corner");QuarterCapture("03-corner-shoulder");return;
        }
        case 3:
            QuarterPair(true,124,"corner");QuarterCapture("04-corner-three-quarter");return;
        case 4:
            QuarterCornerRecovery();
            QuarterStage(new V(111.6f,19.5f),160);
            QuarterPair(false,160,"junction",true);QuarterCapture("05-breznicka-shoulder");return;
        case 5:
            QuarterPair(true,160,"junction",true);QuarterCapture("06-breznicka-three-quarter");return;
        case 6:{
            V start=foot;
            V move=ShoulderAxes(V.up,new(60/.14f,0),0,0,false);
            for(int i=0;i<24;i++)Sim(new Controls{axes=V.up,walkAxes=move,shift=true});
            Draw(Step);
            QuarterNeed(V.Dot((foot-start).normalized,F(bearing))>.95f&&
                Abs(DeltaAngle(bearing,220))<.05f&&Abs(velocity.magnitude-6.4f)<.05f,
                "orbit, sprint and heading motion use the view basis");
            QuarterStage(new V(-13.4f,39.27f),180);QuarterPreset(true,180);
            QuarterNeed(shoulderReach<.4f&&nearBody.Count>0,"same café wall clips the new arm on the first frame");
            QuarterStage(new V(204.5f,68.1f),0);QuarterPreset(true,0);
            ShoulderAxes(V.zero,new(0,-10000),0,-10000,false);Follow(1);
            QuarterNeed(cam.transform.position.y<1.10f&&Shader.GetGlobalFloat("_Arch")<.5f,
                $"raised wide camera still fits under the actual arcade ceiling at {cam.transform.position.y:F3}m");
            ride=rides[0];
            var r=ride;
            QuarterStage(r.p-Right(F(yaw))*(r.width+.55f)+F(yaw)*.29f,yaw);
            threeQuarter=true;
            QuarterPreset(true,yaw);
            Vector3 entryEye=cam.transform.position;
            Sim(new Controls{axes=V.up,walkAxes=V.left,use=true});Draw(Step);
            QuarterNeed(driving&&input.axes==V.up&&shoulderLive&&cam.nearClipPlane<.10f&&
                (cam.transform.position-entryEye).magnitude<.20f,
                $"ordinary steering and continuous camera on vehicle entry (eye travel {(cam.transform.position-entryEye).magnitude:F3}m)");
            for(int i=0;i<45;i++)Sim(default);
            ShoulderAxes(V.zero,new V(24/.14f,0),0,0,false);
            for(int i=0;i<30;i++)Sim(new Controls{axes=V.up,walkAxes=V.left});
            float roadYaw=shoulderYaw;Draw(Step);
            QuarterNeed(input.axes==V.up&&shoulderLive&&Abs(DeltaAngle(bearing,roadYaw))<.05f,
                "moving car retains raw throttle and desired orbit");
            for(int i=0;i<115;i++)Sim(new Controls{brake=true});
            Draw(1);quarterRideAt=car;quarterPoseClock=clock;
            quarterDriveEye=cam.transform.position;quarterDriveForward=cam.transform.forward;
            quarterDriveFov=cam.fieldOfView;quarterDriveYaw=shoulderYaw;
            QuarterNeed(QuarterInFrame(cam.WorldToViewportPoint(P(car,Grade(car.x,car.y)+.65f))),
                "wide driving frame includes the vehicle");
            QuarterCapture("07-auto-treti-osoba");return;
        }
        case 7:
            Follow(0);
            QuarterNeed(driving&&car==quarterRideAt&&clock==quarterPoseClock&&
                (cam.transform.position-quarterDriveEye).magnitude<.003f&&
                (cam.transform.forward-quarterDriveForward).magnitude<.001f&&
                Abs(cam.fieldOfView-quarterDriveFov)<.001f&&shoulderLive,
                "driving camera is stable across a draw without a simulation step");
            QuarterCapture("08-auto-stejny-uhel");return;
        default:
            Sim(new Controls{use=true});Draw(Step);
            QuarterNeed(!driving&&shoulderLive&&cam.nearClipPlane<.10f&&
                Abs(DeltaAngle(bearing,quarterDriveYaw))<.05f,
                "same aim and near plane through vehicle exit");
            for(int i=0;i<55;i++)Sim(default);
            Draw(55*Step);
            QuarterNeed(ShoulderView&&shoulderLive&&Abs(shoulderPitch-30)<.01f&&
                Abs(DeltaAngle(bearing,quarterDriveYaw))<.05f&&cam.nearClipPlane<.10f,
                "returns to the same wide on-foot orbit without recentering");
            if(quarterFailures>0){
                Debug.LogError($"THREE QUARTER {quarterFailures} errors");Application.Quit(2);
            }else{
                Debug.Log("ROUTE PASS – three-quarter framing and continuous on-foot/vehicle camera");Application.Quit();
            }
            return;
        }
    }
}
