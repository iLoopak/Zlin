using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    // One desktop rig follows Vojta and the driven vehicle. Story sequences
    // and purpose-built underground views still own their special cameras.
    // Nothing here enters a checkpoint.
    bool thirdPerson,thirdPersonCheck,threeQuarter,threeQuarterCheck,shoulderLive,ownsPointer,ignoreWarp,previousVisible;
    bool remoteMouse,remoteDragReady;
    V remoteDragPosition;
    CursorLockMode previousLock;
    float shoulderYaw,shoulderPitch,shoulderLength,shoulderReach,shoulderGround,streetNear,lastShoulderLook;
    const float StreetArm=3.35f,StreetPitch=11f,EyeMargin=.185f;
    const float StreetPivot=1.23f,ClosePivot=1.63f;
    // The higher preset looks a little ahead of Vojta instead of down at
    // his shoulders: tilt steers the view, elevation places the arm.
    const float QuarterArm=8.15f,QuarterPitch=30f,QuarterLift=7.5f,QuarterSide=.92f;
    // Building 1's covered span and fascia, including the lowest lamp at
    // world Y=1.183 (GateOne bake). The old fallback span fits inside the
    // same envelope. A near-plane-sized margin is intentionally shared with
    // the parcel cast. This excludes the eye above the ceiling on the ground
    // route; it does not add a wall or change walking collision.
    static readonly Bounds gateOneEyeStop=GateOneEyeStop();
    static Bounds GateOneEyeStop(){
        var lo=new Vector3(202.01f-EyeMargin,1.183f-EyeMargin,61.14f-EyeMargin);
        var hi=new Vector3(206.99f+EyeMargin,4.571f+EyeMargin,74.96f+EyeMargin);
        return new Bounds((lo+hi)*.5f,hi-lo);
    }
    bool ShoulderView=>thirdPerson&&shiftOpen&&desk==DeskPage.Play&&!paused&&
        !below&&!PlayerUnderpass&&!InOpening&&StoryGuideFree;
    bool ShoulderModal=>atlasOpen||atmosphere&&atmosphere.PanelOpen;

    void ConfigureThirdPerson(string[] args){
        bool desktopPlay=!testing&&!Application.isMobilePlatform;
        bool Has(string flag)=>System.Array.IndexOf(args,flag)>=0;
        bool close=Has("-thirdPerson"),legacy=Has("-topDown");
        threeQuarter=threeQuarterCheck||desktopPlay&&!legacy&&(Has("-threeQuarter")||!close);
        thirdPerson=thirdPersonCheck||threeQuarter||desktopPlay&&!legacy&&close;
        remoteMouse=Has("-remoteMouse");
        if(!testing)Debug.Log($"STREET CAMERA {(threeQuarter?"three-quarter":thirdPerson?"shoulder":"original")}");
    }
    void ReleasePointer(){
        if(!ownsPointer)return;
        ownsPointer=false;
        Cursor.lockState=previousLock;Cursor.visible=previousVisible;
    }
    void SyncShoulderPointer(){
        if(testing||!ShoulderView||ShoulderModal||!Application.isFocused||Mouse.current==null){
            remoteDragReady=false;ReleasePointer();return;
        }
        if(remoteMouse){ReleasePointer();return;}
        if(!ownsPointer){
            previousLock=Cursor.lockState;previousVisible=Cursor.visible;ownsPointer=true;ignoreWarp=true;
        }
        if(Cursor.lockState!=CursorLockMode.Locked){
            Cursor.lockState=CursorLockMode.Locked;ignoreWarp=true;
        }
        Cursor.visible=false;
    }
    void OnApplicationFocus(bool focused){if(!focused){remoteDragReady=false;ReleasePointer();}}
    void OnDisable(){remoteDragReady=false;ReleasePointer();LeaveShoulder();SetSkylineVisible(false);}

    void CentreShoulder(){
        shoulderYaw=driving?yaw:facing;shoulderPitch=threeQuarter?QuarterPitch:StreetPitch;
        shoulderLength=threeQuarter?QuarterArm:StreetArm;
    }
    void EnterShoulder(){
        if(shoulderLive)return;
        shoulderLive=true;streetNear=cam.nearClipPlane;lastShoulderLook=clock;
        shoulderGround=driving?Grade(car.x,car.y):HeroFooting(foot);
        CentreShoulder();shoulderReach=shoulderLength;
    }
    void LeaveShoulder(){
        remoteDragReady=false;
        if(!shoulderLive)return;
        shoulderLive=false;
        if(cam)cam.nearClipPlane=streetNear;
        HideCloseBody(false);
    }
    // Raw deltas already cover this frame: only the keyboard rate needs dt.
    // Sample once before fixed steps, using the same basis as the visible view.
    V ShoulderAxes(V keys,V pixels,float keysTurn,float wheel,bool reset){
        EnterShoulder();
        if(reset||pixels.sqrMagnitude>.0001f||Abs(keysTurn)>.001f)lastShoulderLook=clock;
        if(reset)CentreShoulder();
        else {
            shoulderYaw=Repeat(shoulderYaw+keysTurn+pixels.x*.14f,360);
            shoulderPitch=Clamp(shoulderPitch-pixels.y*.115f,threeQuarter?-10:-18,55);
            shoulderLength=Clamp(shoulderLength*Exp(-wheel*.00086f),threeQuarter?6.65f:2.45f,threeQuarter?9.1f:4.6f);
        }
        V forward=F(shoulderYaw);
        return Right(forward)*keys.x+forward*keys.y;
    }
    // Remote control may deliver absolute positions but no locked deltas.
    // Sample only inside the window and re-anchor on each press/re-entry.
    V RemoteDrag(V position,V size,bool held,bool began){
        if(!held||position.x<0||position.y<0||position.x>=size.x||position.y>=size.y){
            remoteDragReady=false;return V.zero;
        }
        V delta=remoteDragReady&&!began?position-remoteDragPosition:V.zero;
        remoteDragPosition=position;remoteDragReady=true;
        return delta;
    }
    void ShoulderInput(ref Controls c,Keyboard k,Mouse mouse,float turn){
        if(ShoulderModal||!Application.isFocused){
            remoteDragReady=false;c=default;interact=false;return;
        }
        bool read=mouse!=null&&ownsPointer&&Cursor.lockState==CursorLockMode.Locked&&!ignoreWarp;
        V pixels=read?mouse.delta.ReadValue():V.zero;
        if(remoteMouse&&mouse!=null)
            pixels=RemoteDrag(mouse.position.ReadValue(),new V(Screen.width,Screen.height),
                mouse.rightButton.isPressed,mouse.rightButton.wasPressedThisFrame);
        c.walkAxes=ShoulderAxes(c.axes,pixels,turn,
            (read||remoteMouse)&&mouse!=null?mouse.scroll.ReadValue().y:0,k.rKey.wasPressedThisFrame);
        ignoreWarp=false;
    }

    // The district uses authored 2-D parcel rings and body shapes, not PhysX
    // colliders. Cast one *continuous* strip, including the shoulder offset.
    // Test actual concavities (doors, passages), not a whole block's AABB.
    // Only candidates intersecting the full strip need the short binary search.
    float ShoulderClearance(V delta,float rise,float floor)=>ShoulderClearance(foot,delta,rise,floor,null);
    float ShoulderClearance(V anchor,V delta,float rise,float floor,Ride carried){
        float full=delta.magnitude,clear=full;
        if(full<.001f)return 0;
        V dir=delta/full;
        Footprint Strip(float run)=>new(anchor+dir*(run*.5f),dir,run*.5f+EyeMargin,EyeMargin);
        var extent=Strip(full);
        void Limit(Footprint body,V[] parcel=null,bool round=false){
            bool HitsStrip(float distance){
                var strip=Strip(distance);
                if(parcel!=null)return strip.Meets(parcel,out _);
                return round?strip.Meets(body.p,body.width,out _):strip.Meets(body,out _);
            }
            if(!HitsStrip(clear))return;
            float lo=0,hi=clear;
            for(int i=0;i<10;i++){
                float mid=(lo+hi)*.5f;
                if(HitsStrip(mid))hi=mid;else lo=mid;
            }
            clear=lo;
        }
        for(int i=0;i<parcels.Count;i++)
            if(extent.Near(ParcelBounds(i)))Limit(default,parcels[i]);
        foreach(var b in walls){
            if(!extent.Near(b))continue;
            if(parkedBodies.TryGetValue(b,out var parkedCar)){
                if(parkedCar!=carried&&!parkedCar.bay.taken)Limit(CarShape(parkedCar));
            }else if(looseByWall.TryGetValue(b,out var prop))Limit(prop.standing);
            else Limit(new Footprint(b.center,V.up,b.height*.5f,b.width*.5f),null,roundBases.Contains(b));
        }
        foreach(var r in rides)
            if(r!=carried&&extent.Near(r.p,r.half+r.width)&&SharesFloor(r,anchor,false))Limit(CarShape(r));
        foreach(var a in crowd){
            if(a.person||!NearTraffic(anchor,a,full+EyeMargin))continue;
            int modules=TrafficModules(a,out var front,out var rear);
            Limit(front);if(modules==2)Limit(rear);
        }
        if(carried!=null){
            // The broad road boom can rise into the canopy even when the
            // trunk is well clear. Sweep the existing tree art envelopes in
            // 3D, not a flat cylinder that would pull in under all foliage.
            foreach(var tree in trees){
                V centre=new(tree.x,tree.z);
                float rx=tree.y*2.85f+.20f,ry=tree.y*2.52f+.20f;
                if(rx<.20f||ry<.20f||!extent.Near(centre,rx))continue;
                V q=(anchor-centre)/rx,d=dir/rx;
                float yy=(floor+StreetPivot-Grade(centre.x,centre.y)-tree.y*5.12f)/ry;
                float dy=rise/(full*ry);
                float a=V.Dot(d,d)+dy*dy,b=V.Dot(q,d)+yy*dy;
                float c=q.sqrMagnitude+yy*yy-1,disc=b*b-a*c;
                if(disc<=0||b>=0&&c>=0)continue;
                float enter=(-b-Sqrt(disc))/a,exit=(-b+Sqrt(disc))/a;
                if(exit>0)clear=Min(clear,Max(0,enter-.14f));
            }
        }
        // A normal parcel cast cannot see an overhead slab. Bound the same
        // physical boom in 3D using the highest possible short-arm pivot.
        // Retract on contact; the existing easing controls the release.
        var arm=P(delta,rise);
        if(gateOneEyeStop.IntersectRay(new Ray(P(anchor,floor+ClosePivot),arm),out float gate))
            clear=Min(clear,full*gate/arm.magnitude);
        // Sample only the local height field, never the entire world at each
        // point. Keep the near plane above uphill ground even when looking up.
        int samples=CeilToInt(clear/.12f);
        for(int i=1;i<=samples;i++){
            float run=clear*i/samples;
            V p=anchor+dir*run;
            float y=floor+StreetPivot+rise*run/full;
            if(y<Footing(p)+.31f||!PassageClear(p,EyeMargin)||
               (cafeRoom.Contains(p)&&y>cafeGroup.position.y+2.65f))return clear*(i-1)/samples;
        }
        return clear;
    }
    // At arm's length against a wall, don't show the inside of Vojta's head.
    // Only hide renderers this rig owns, never disable the actor/animation.
    readonly List<Renderer> nearBody=new();
    void HideCloseBody(bool hide){
        if(hide){
            if(nearBody.Count!=0||!human)return;
            foreach(var part in human.GetComponentsInChildren<Renderer>(true)){
                if(part.forceRenderingOff)continue;
                part.forceRenderingOff=true;nearBody.Add(part);
            }
        }else if(nearBody.Count>0){
            foreach(var part in nearBody)if(part)part.forceRenderingOff=false;
            nearBody.Clear();
        }
    }
    void FollowShoulder(float dt){
        if(!ShoulderView){LeaveShoulder();return;}
        EnterShoulder();
        bool transfer=clock-doorStart<.48f;
        float seat=transfer?Ramp(0,.42f,clock-doorStart):1;
        V anchor=transfer?(driving?V.Lerp(depart,car,seat):V.Lerp(car,foot,seat)):Target;
        float ground=driving||transfer?Grade(anchor.x,anchor.y):HeroFooting(anchor);
        shoulderGround=Abs(ground-shoulderGround)>.45f?ground:Lerp(shoulderGround,ground,1-Exp(-dt*21));
        // In motion the vehicle gently takes over the rear chase direction.
        // At a stop, on reversing and while the player looks, keep the orbit.
        if(driving&&!transfer&&!ShoulderModal&&clock-lastShoulderLook>1.3f&&V.Dot(ride.vel,F(yaw))>3)
            shoulderYaw=Repeat(LerpAngle(shoulderYaw,yaw,1-Exp(-dt*2.35f)),360);
        V forward=F(shoulderYaw);
        float pitch=(shoulderPitch+(threeQuarter?QuarterLift:0))*Deg2Rad;
        // Preserve the orbit, lens and pitch; give a close preset enough
        // arm to see the back of a longer car. The wide preset is unchanged.
        float carBlend=transfer?(driving?seat:1-seat):driving?1:0;
        float arm=Lerp(shoulderLength,Max(shoulderLength,ride.half+2.55f),carBlend);
        V offset=Right(forward)*(threeQuarter?QuarterSide:.59f)-forward*(Cos(pitch)*arm);
        float rise=Sin(pitch)*arm,span=offset.magnitude;
        float allowed=ShoulderClearance(anchor,offset,rise,shoulderGround,driving||transfer?ride:null);
        // Retract on this frame, ease back out only when the view clears.
        shoulderReach=Min(allowed,Lerp(shoulderReach,allowed,1-Exp(-dt*7.5f)));
        float weight=shoulderReach/span;
        float pivot=Lerp(ClosePivot,StreetPivot,Ramp(.48f,1.65f,shoulderReach));
        HideCloseBody(!driving&&shoulderReach<(nearBody.Count==0?.58f:.76f));
        bearing=shoulderYaw;
        cam.nearClipPlane=.075f;cam.fieldOfView=57;
        cam.transform.SetPositionAndRotation(P(anchor+offset*weight,shoulderGround+pivot+rise*weight),
            Quaternion.Euler(shoulderPitch,bearing,0));
        Shader.SetGlobalFloat("_Lift",0);
        // Keep the arcade as a covered space at street level. Follow() still
        // controls the overhead cutaway whenever it owns the rendered view.
        Shader.SetGlobalFloat("_Arch",0);
    }
}
