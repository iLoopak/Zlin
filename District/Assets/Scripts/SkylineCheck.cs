using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly (string title,V p,float heading,float pitch,double hour)[] skylineShots={
        ("slunecna-den",new V(641.4f,987.1f),193,30,14.5),
        ("okruzni-den",new V(788.5f,982.29f),202,16,14.5),
        ("okruzni-soumrak",new V(788.5f,982.29f),202,16,20.33),
        ("kontrola-ulice",new V(111.6f,19.5f),161,16,14.5)
    };
    int skylineFails,skylineRouteHash,skylineBeforeMask;
    bool skylineFreeBefore;
    CameraClearFlags skylineClearBefore;
    Matrix4x4 skylineBeforeView,skylineBeforeProjection;
    float skylineBeforeY;
    void SkylineNeed(bool pass,string reason){
        if(!pass)skylineFails++;
        Debug.Log($"SKYLINE {(pass?"ok":"FAIL")} {reason}");
    }
    int SkylineRouteSignature(){
        unchecked{return ((parcels.Count*397+walls.Count)*397+crowd.Count)*397+rides.Count;}
    }
    void SkylineFrames(){
        if(delay-->0)return;
        if(stage>=skylineShots.Length*2){
            SetSkylineVisible(false);
            SkylineNeed(cam.cullingMask==skylineBeforeMask&&cam.clearFlags==skylineClearBefore,
                "original camera clear flags and layers restored");
            if(skylineFails>0){Debug.LogError($"SKYLINE {skylineFails} failures");Application.Quit(2);}
            else{Debug.Log("ROUTE PASS – terrain context only, two angles, dusk and street control");Application.Quit();}
            return;
        }
        var shot=skylineShots[stage/2];
        bool pilot=stage%2==1, expected=pilot&&stage/2<3;
        if(!pilot){
            HoldClock();threeQuarter=thirdPerson=true;shiftOpen=true;desk=DeskPage.Play;
            clock=Max(clock,doorStart+.6f);hideHud=true;
            skylineEnabled=false;SetSkylineVisible(false);LeaveShoulder();
            foot=shot.p;facing=shot.heading;velocity=walkMotion=V.zero;SnapView();
            ShoulderAxes(V.zero,new V(0,(QuarterPitch-shot.pitch)/.115f),0,0,false);
            Draw(2);
            if(atmosphere){atmosphere.SetTime(shot.hour);atmosphere.RainAnimationTime=7.2f;atmosphere.Refresh();}
            skylineBeforeView=cam.worldToCameraMatrix;skylineBeforeProjection=cam.projectionMatrix;
            skylineBeforeMask=cam.cullingMask;skylineClearBefore=cam.clearFlags;
            skylineRouteHash=SkylineRouteSignature();skylineFreeBefore=!Solid(foot,.34f);skylineBeforeY=HeroFooting(foot);
            SkylineNeed(shoulderLive&&skylineFreeBefore,shot.title+" is the real wide street rig on a walkable point");
        }else{
            skylineEnabled=true;FollowSkyline();
            SkylineNeed(cam.worldToCameraMatrix==skylineBeforeView&&cam.projectionMatrix==skylineBeforeProjection&&
                Abs(cam.farClipPlane-170)<.001f&&skylineRouteHash==SkylineRouteSignature()&&
                skylineFreeBefore==!Solid(foot,.34f)&&Abs(HeroFooting(foot)-skylineBeforeY)<.001f,
                shot.title+" same world matrix, projection, clip, footing and route registries");
            SkylineNeed(skylineVisible==expected,shot.title+" expected one hill background, no ground-level effect");
            if(expected&&skylineVisible){
                var ray=cam.ViewportPointToRay(new Vector3(.73f,.85f));
                var scenicRay=skylineCamera.ViewportPointToRay(new Vector3(.73f,.85f));
                var planes=GeometryUtility.CalculateFrustumPlanes(skylineCamera);
                int candidates=0;
                foreach(var renderer in skylineRoot.GetComponentsInChildren<Renderer>())
                    if(GeometryUtility.TestPlanesAABB(planes,renderer.bounds))candidates++;
                Debug.Log($"SKYLINE BUDGET {shot.title}: {candidates}/{skylineMeshes.Count} frustum groups, {skylineTarget.width}x{skylineTarget.height} RT");
                SkylineNeed(Vector3.Dot(ray.direction,scenicRay.direction)>.999999f&&
                    skylineTarget.width*skylineTarget.height<=640*360&&skylineTriangles<=16800&&
                    skylineRoot.GetComponentsInChildren<Collider>().Length==0&&
                    (cam.cullingMask&skylineCamera.cullingMask)==0,
                    shot.title+" same screen ray; bounded no-collision/non-main layer");
            }else if(!expected) SkylineNeed(cam.clearFlags==skylineClearBefore&&cam.cullingMask==skylineBeforeMask,
                shot.title+" main render state bit-identical outside the pilot");
        }
        var p=cam.transform.position;
        Debug.Log(FormattableString.Invariant($"SKYLINE VIEW {shot.title} {(pilot?"on":"off")} eye={p.x:F4},{p.y:F4},{p.z:F4} yaw={bearing:F3} pitch={shoulderPitch:F3} fov={cam.fieldOfView:F3} arm={shoulderReach:F3}"));
        Checkpoint($"{shot.title}-{(pilot?"on":"off")}");
    }
}
