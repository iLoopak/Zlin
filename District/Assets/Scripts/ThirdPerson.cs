using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    // Desktop street exploration only. The original follow rig keeps tracking
    // under this one, so handing back to a car, a scene or a minigame never
    // drags an old focus across town. Nothing here enters a checkpoint.
    bool thirdPerson,thirdPersonCheck,threeQuarter,threeQuarterCheck,shoulderLive,ownsPointer,ignoreWarp,previousVisible;
    bool remoteMouse,remoteDragReady;
    V remoteDragPosition;
    CursorLockMode previousLock;
    float shoulderYaw,shoulderPitch,shoulderLength,shoulderReach,shoulderGround,streetNear;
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
        !driving&&!below&&!InOpening&&StoryGuideFree&&clock-doorStart>.48f;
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
        shoulderYaw=facing;shoulderPitch=threeQuarter?QuarterPitch:StreetPitch;
        shoulderLength=threeQuarter?QuarterArm:StreetArm;
    }
    void EnterShoulder(){
        if(shoulderLive)return;
        shoulderLive=true;streetNear=cam.nearClipPlane;
        shoulderGround=HeroFooting(foot);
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
    float ShoulderClearance(V delta,float rise,float floor){
        float full=delta.magnitude,clear=full;
        V dir=delta/full;
        Footprint Strip(float run)=>new(foot+dir*(run*.5f),dir,run*.5f+EyeMargin,EyeMargin);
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
                if(!parkedCar.bay.taken)Limit(CarShape(parkedCar));
            }else if(looseByWall.TryGetValue(b,out var prop))Limit(prop.standing);
            else Limit(new Footprint(b.center,V.up,b.height*.5f,b.width*.5f),null,roundBases.Contains(b));
        }
        foreach(var r in rides)
            if(extent.Near(r.p,r.half+r.width)&&SharesFloor(r,foot,false))Limit(CarShape(r));
        foreach(var a in crowd){
            if(a.person||!NearTraffic(foot,a,full+EyeMargin))continue;
            int modules=TrafficModules(a,out var front,out var rear);
            Limit(front);if(modules==2)Limit(rear);
        }
        // A normal parcel cast cannot see an overhead slab. Bound the same
        // physical boom in 3D using the highest possible short-arm pivot.
        // Retract on contact; the existing easing controls the release.
        var arm=P(delta,rise);
        if(gateOneEyeStop.IntersectRay(new Ray(P(foot,floor+ClosePivot),arm),out float gate))
            clear=Min(clear,full*gate/arm.magnitude);
        // Sample only the local height field, never the entire world at each
        // point. Keep the near plane above uphill ground even when looking up.
        int samples=CeilToInt(clear/.12f);
        for(int i=1;i<=samples;i++){
            float run=clear*i/samples;
            V p=foot+dir*run;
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
        float ground=HeroFooting(foot);
        shoulderGround=Abs(ground-shoulderGround)>.45f?ground:Lerp(shoulderGround,ground,1-Exp(-dt*21));
        V forward=F(shoulderYaw);
        float pitch=(shoulderPitch+(threeQuarter?QuarterLift:0))*Deg2Rad;
        V offset=Right(forward)*(threeQuarter?QuarterSide:.59f)-forward*(Cos(pitch)*shoulderLength);
        float rise=Sin(pitch)*shoulderLength,span=offset.magnitude;
        float allowed=ShoulderClearance(offset,rise,shoulderGround);
        // Retract on this frame, ease back out only when the view clears.
        shoulderReach=Min(allowed,Lerp(shoulderReach,allowed,1-Exp(-dt*7.5f)));
        float weight=shoulderReach/span;
        float pivot=Lerp(ClosePivot,StreetPivot,Ramp(.48f,1.65f,shoulderReach));
        HideCloseBody(shoulderReach<(nearBody.Count==0?.58f:.76f));
        bearing=shoulderYaw;
        cam.nearClipPlane=.075f;cam.fieldOfView=57;
        cam.transform.SetPositionAndRotation(P(foot+offset*weight,shoulderGround+pivot+rise*weight),
            Quaternion.Euler(shoulderPitch,bearing,0));
        Shader.SetGlobalFloat("_Lift",0);
        // Keep the arcade as a covered space at street level. Follow() still
        // controls the overhead cutaway whenever it owns the rendered view.
        Shader.SetGlobalFloat("_Arch",0);
    }
}
