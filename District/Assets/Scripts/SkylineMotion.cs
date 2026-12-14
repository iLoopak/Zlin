using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    // Existing HillActivity footway and the already swept OkruzniProof path.
    // Two independent starts; only normal Sim()/ShoulderAxes after each start.
    static readonly V[][] skylineMotionPaths={
        new V[]{new(598.01f,989.19f),new(604.96f,992.27f),new(616.04f,985.39f)},
        new V[]{new(778.54f,986.5f),new(788.5f,982.29f),new(805.81f,974.97f)}
    };
    int skyMotionTrial,skyMotionLeg,skyMotionTicks,skyMotionFrame,skyMotionTargetId,skyMotionCameraId;
    int skyMotionMask,skyMotionSignature;
    CameraClearFlags skyMotionClear;
    bool skyMotionPrepared,skyMotionWasVisible,skyMotionEntered,skyMotionCore,skyMotionExitSample,skyMotionLeft;
    float skyMotionLength,skyMotionPassed,skyMotionWeight,skyMotionMaxJump,skyMotionWhenStarted,skyMotionMaxMix;
    V skyMotionParallaxStart;
    StringBuilder skyMotionTrace,skyMotionCaptures;
    string skyMotionPair;
    readonly Vector3 skylineParallaxPoint=new(443,22,405);

    void QueueSkyMotionPair(string role,float weight){
        if(skyMotionPair!=null){SkyProofAbort("an unread A/B capture is still pending");return;}
        skyMotionPair=$"{skyMotionTrial}-{role}-{skyMotionFrame:D4}";
        skyMotionCaptures.AppendLine(FormattableString.Invariant($"{skyMotionPair},{skyMotionTrial},{role},{skyMotionFrame},{weight:F6}"));
    }

    bool StartSkyMotionTrial(V[] path){
        if(skyMotionTrace==null){
            skyMotionTrace=new StringBuilder("trial,frame,time,x,z,yaw,pitch,mix,visible,eye_x,eye_y,eye_z,reference_u,reference_v\n");
            skyMotionCaptures=new StringBuilder("stem,trial,role,frame,mix\n");
        }
        skyMotionLeg=1;skyMotionTicks=skyMotionFrame=0;
        skyMotionPassed=skyMotionLength=skyMotionWeight=skyMotionMaxJump=skyMotionMaxMix=0;
        skyMotionTargetId=skyMotionCameraId=0;
        skyMotionWasVisible=skyMotionEntered=skyMotionCore=skyMotionExitSample=skyMotionLeft=false;
        for(int i=1;i<path.Length;i++){
            float len=D(path[i-1],path[i]);skyMotionLength+=len;
            int samples=CeilToInt(len/.22f);
            for(int j=0;j<=samples;j++){
                V p=V.Lerp(path[i-1],path[i],(float)j/samples);
                if(Solid(p,.34f)){SkyProofAbort($"static sidewalk envelope blocked at {p}");return false;}
            }
        }
        skylineEnabled=false;
        if(!SkyProofPose(path[0],skyMotionTrial==0?202:140,16)){
            SkyProofAbort("safe street shoulder start unavailable");return false;
        }
        skyMotionSignature=SkylineRouteSignature();
        skyMotionClear=cam.clearFlags;skyMotionMask=cam.cullingMask;
        skyMotionWhenStarted=clock;
        var q=cam.WorldToViewportPoint(skylineParallaxPoint);skyMotionParallaxStart=new V(q.x,q.y);
        skylineEnabled=true;FollowSkyline();
        if(skylineVisible){SkyProofAbort("trial must begin fully outside the envelope");return false;}
        QueueSkyMotionPair("outside-start",0);
        return true;
    }

    void SkylineMotionFrames(){
        if(skyProofEnded||delay-->0)return;
        if(!Application.isBatchMode||!checkTarget||skylineCheck){
            SkyProofAbort("motion proof requires a standalone -batchmode graphic run and no other skyline check flag");return;
        }
        // Capture work is in LateUpdate; do not advance the trajectory
        // until its exact on/off pair was written at this one pose.
        if(skyMotionPair!=null)return;
        if(skyMotionTrial>1){
            File.WriteAllText(Path.Combine(folder,"skyline-motion.csv"),skyMotionTrace.ToString());
            File.WriteAllText(Path.Combine(folder,"skyline-motion-captures.csv"),skyMotionCaptures.ToString());
            skyProofEnded=true;SetSkylineVisible(false);
            Debug.Log("ROUTE PASS – skyline spatial and angular handoff; check paired native pixels separately");
            Application.Quit();return;
        }
        var path=skylineMotionPaths[skyMotionTrial];
        if(!skyMotionPrepared){
            skyMotionPrepared=StartSkyMotionTrial(path);
            return;
        }
        for(int j=0;j<3;j++){
            if(++skyMotionTicks>2010){SkyProofAbort("walking route did not finish in 22.4 simulation seconds");return;}
            if(skyMotionLeg<path.Length&&D(foot,path[skyMotionLeg])<.09f){
                skyMotionPassed+=D(path[skyMotionLeg-1],path[skyMotionLeg]);skyMotionLeg++;
            }
            V axis=skyMotionLeg<path.Length?(path[skyMotionLeg]-foot).normalized:V.zero;
            V d=F(shoulderYaw);
            var keys=new V(V.Dot(axis,Right(d)),V.Dot(axis,d));
            var world=ShoulderAxes(keys,V.zero,0,0,false);
            Sim(new Controls{axes=keys,walkAxes=world});
        }
        float progress=1;
        if(skyMotionLeg<path.Length){
            V a=path[skyMotionLeg-1],delta=path[skyMotionLeg]-a;
            progress=(skyMotionPassed+Clamp(V.Dot(foot-a,delta.normalized),0,delta.magnitude))/skyMotionLength;
        }
        float yawGoal=skyMotionTrial==0?202:Lerp(140,278,progress);
        float yaw=MoveTowardsAngle(shoulderYaw,yawGoal,45*Step*3);
        ShoulderAxes(V.zero,V.zero,DeltaAngle(shoulderYaw,yaw),0,false);
        Draw(Step*3);
        skyMotionFrame++;
        float actual=skylineVisible?skylineBackdrop.GetFloat(SkylineMixId):0;
        float expected=SkylineWeight(foot,shoulderYaw);
        float change=Abs(actual-skyMotionWeight);
        skyMotionMaxJump=Max(skyMotionMaxJump,change);skyMotionMaxMix=Max(skyMotionMaxMix,actual);
        var p0=cam.WorldToViewportPoint(skylineParallaxPoint);
        var eye=cam.transform.position;
        if(!shoulderLive||driving||Solid(foot,.30f)||SkylineRouteSignature()!=skyMotionSignature||
           Abs(cam.farClipPlane-170)>.001f||skylineVisible!=(expected>.001f)||Abs(actual-expected)>.0011f||
           change>.06f||(!skylineVisible&&(cam.cullingMask!=skyMotionMask||cam.clearFlags!=skyMotionClear))){
            SkyProofAbort($"lost path or saw an abrupt fade/viewport change at trial {skyMotionTrial}, sample {skyMotionFrame}, mix {actual:F3}/{expected:F3}, jump {change:F4}, foot {foot}");return;
        }
        if(skylineVisible){
            var other=skylineCamera.WorldToViewportPoint(skylineParallaxPoint);
            var probe=new Vector3(.73f,.85f);
            if((cam.transform.position-skylineCamera.transform.position).sqrMagnitude>1e-8f||
               Vector3.Dot(cam.ViewportPointToRay(probe).direction,skylineCamera.ViewportPointToRay(probe).direction)<.999999f||
               Abs(p0.x-other.x)>.00008f||Abs(p0.y-other.y)>.00008f||
               (cam.cullingMask&skylineCamera.cullingMask)!=0){
                SkyProofAbort("scenic and world projections detached");return;
            }
            int target=skylineTarget.GetInstanceID(),otherCamera=skylineCamera.GetInstanceID();
            if(skyMotionTargetId!=0&&(skyMotionTargetId!=target||skyMotionCameraId!=otherCamera)){
                SkyProofAbort("a same-resolution handoff rebuilt its camera or offscreen texture");return;
            }
            skyMotionTargetId=target;skyMotionCameraId=otherCamera;
        }
        skyMotionTrace.AppendLine(FormattableString.Invariant($"{skyMotionTrial},{skyMotionFrame},{clock-skyMotionWhenStarted:F5},{foot.x:F5},{foot.y:F5},{shoulderYaw:F4},{shoulderPitch:F4},{actual:F6},{(skylineVisible?1:0)},{eye.x:F5},{eye.y:F5},{eye.z:F5},{p0.x:F7},{p0.y:F7}"));
        // Test actual raster compositing by paired synchronous snapshots at
        // the edges and center. No readback touches the performance run.
        if(!skyMotionEntered&&actual>=.012f&&actual<=.065f){
            skyMotionEntered=true;QueueSkyMotionPair("entry-weak",actual);
        }else if(!skyMotionCore&&(skyMotionTrial==0?actual>=.32f:actual>.98f&&Abs(DeltaAngle(206,shoulderYaw))<.8f)){
            skyMotionCore=true;QueueSkyMotionPair("inside",actual);
        }else if(skyMotionTrial==1&&skyMotionCore&&!skyMotionExitSample&&actual>.012f&&actual<.065f&&actual<skyMotionWeight){
            skyMotionExitSample=true;QueueSkyMotionPair("exit-weak",actual);
        }else if(skyMotionTrial==1&&skyMotionCore&&!skylineVisible&&skyMotionWasVisible){
            skyMotionLeft=true;QueueSkyMotionPair("outside-end",0);
        }
        skyMotionWeight=actual;skyMotionWasVisible=skylineVisible;
        if(skyMotionLeg<path.Length||Abs(DeltaAngle(yaw,yawGoal))>.05f||velocity.sqrMagnitude>.0001f||skyMotionPair!=null)return;
        float shift=V.Distance(skyMotionParallaxStart,new V(p0.x,p0.y));
        if(!skyMotionEntered||!skyMotionCore||skyMotionTrial==0&&(!skylineVisible||shift<.009f)||
           skyMotionTrial==1&&(!skyMotionExitSample||!skyMotionLeft||skylineVisible||skyMotionMaxMix<.98f)){
            SkyProofAbort("route did not exercise the requested spatial and angular gates/parallax");return;
        }
        Debug.Log(FormattableString.Invariant($"SKYLINE MOTION trial={skyMotionTrial} samples={skyMotionFrame} maxMix={skyMotionMaxMix:F4} maxStep={skyMotionMaxJump:F4} fixed-reference shift UV={shift:F4}"));
        skyMotionTrial++;skyMotionPrepared=false;
    }

    void WriteSkylineMotionPair(){
        string stem=skyMotionPair;skyMotionPair=null;
        if(skyProofEnded)return;
        string original=Path.Combine(folder,stem+"-off.png"),pilot=Path.Combine(folder,stem+"-on.png");
        if(File.Exists(original)||File.Exists(pilot)){
            SkyProofAbort("capture folder must be fresh");return;
        }
        bool show=skylineVisible;
        try {
            SetSkylineVisible(false);
            RenderPipeline.SubmitRenderRequest(cam,checkRequest);WriteCapture(original);
            SetSkylineVisible(show);
            if(!SubmitSkylineCapture())return;
            RenderPipeline.SubmitRenderRequest(cam,checkRequest);WriteCapture(pilot);
            if(!File.Exists(original)||!File.Exists(pilot))SkyProofAbort("failed paired pixel capture");
        } finally {
            if(!skyProofEnded)SetSkylineVisible(show);
        }
    }
}
