using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    bool footFeelCheck;
    WalkPose footProofPose;
    int footFeelFailures,footProofCount;

    struct FootTrial {
        public int trace,noStepFrames,poseFrames;
        public float stride,paceLo,paceHi,plantSlide,lockedSlide,restLean;
        public V stop,last,enteredAt;
        public bool entered,exited,restarted,clear,footLock;
    }
    static readonly float[] footCadence={1/30f,1/144f,1/60f,.083f,1/48f,1/240f,1/75f};
    const int FootHold=65;
    static float DisplayStep(int cadence,int frame)=>cadence==0?1/30f:cadence==1?1/60f:cadence==2?1/144f:footCadence[frame%footCadence.Length];

    // Start outside; enter through the ordinary café door with real movement,
    // release, walk out the same way, turn right, release again. Collision
    // queries, velocity and stride are identical on both sides of the comparison.
    FootTrial RunFootTrial(bool run,int cadence,bool old,bool photograph=false){
        const int corner=43;
        int approach=run?120:212,exit=run?145:253;
        int last=approach+FootHold+exit+corner+FootHold;
        int j=0,frame=0;
        float rate=run?6.4f:3.35f;
        double due=0;
        probeLegacyFoot=old;
        driving=below=false;foot=new(-7.7f,36.1f);facing=0;clock=100;
        velocity=walkMotion=V.zero;stride=0;interact=false;
        hero.ready=false;hero.phase=.317f;hero.left=hero.right=default;ResetHeroGait();
        StepPose(hero,foot,facing,Step);
        var result=new FootTrial{trace=17,paceLo=100,clear=true};
        bool havePose=false,settled=false;
        V a0=V.zero,b0=V.zero,lockStart=V.zero;
        float leftY=0,rightY=0;
        int lockSide=0;
        int arrest=approach+CeilToInt(rate/(32f*Step))+1;
        int still=approach+FootHold;
        int cap=arrest+10;
        while(j<(photograph?cap:last)){
            int was=j;
            float dt=DisplayStep(cadence,frame++);
            due+=dt;
            while(due+1e-8>=Step&&j<(photograph?cap:last)){
                clock+=Step;j++;
                V axis=j<=approach?V.up:j<=still?V.zero:j<=still+exit?V.down:
                    j<=still+exit+corner?V.right:V.zero;
                float limit=run&&j<=35?3.35f:rate; // shift after a few real walking strides
                MoveOnFoot(new Controls{axes=axis,shift=limit>3.35f},limit);
                if(j<=approach&&Inside&&!result.entered){result.enteredAt=foot;result.entered=true;}
                if(j>still&&!Inside)result.exited=true;
                if(j==still+2)result.restarted=foot.y<result.stop.y-.004f&&(!heroSampled||!heelStop.active);
                if(j==arrest)result.stop=foot;
                if(j>arrest&&j<still&&D(foot,result.stop)>.001f)result.clear=false;
                if(Solid(foot,.31f))result.clear=false;
                result.trace=unchecked((result.trace*16777619)^RoundToInt(foot.x*10000)^RoundToInt(foot.y*10000));
                due-=Step;
            }
            if(j==was)result.noStepFrames++;
            DrawHeroGait(dt);
            if(j>76&&j<=approach&&D(velocity,V.up*rate)<.005f){
                result.poseFrames++;result.paceLo=Min(result.paceLo,hero.pace);result.paceHi=Max(result.paceHi,hero.pace);
            }
            if(j>=arrest&&j<=still){
                // Use solved ankle targets, not a mark on the ground or a
                // frame-count guess; grounded intervals only for slide.
                var pose=footProofPose;
                V a=SoleAt(pose,pose.left,hero,-1),b=SoleAt(pose,pose.right,hero,1);
                float y=hero.left.lift-hero.left.slope,z=hero.right.lift-hero.right.slope;
                if(havePose){
                    if(y<.016f&&leftY<.016f)result.plantSlide+=D(a0,a);
                    if(z<.016f&&rightY<.016f)result.plantSlide+=D(b0,b);
                }
                havePose=true;a0=a;b0=b;leftY=y;rightY=z;
                if(!settled&&heelStop.active&&clock-heelStop.start<heelStop.duration*.40f){
                    settled=true;lockSide=heelStop.support!=0?heelStop.support:-heelStop.first;lockStart=lockSide<0?a:b;
                }
                if(settled&&(heelStop.support!=0||clock-heelStop.start<heelStop.duration*.50f)){
                    result.footLock=true;
                    result.lockedSlide=Max(result.lockedSlide,D(lockStart,lockSide<0?a:b));
                }
                result.restLean=Abs(hero.lean);
            }
        }
        result.last=foot;result.stride=stride;
        probeLegacyFoot=false;
        return result;
    }

    void FootNeed(bool ok,string what){
        Debug.Log($"FOOT {(ok?"ok":"FAIL")} {what}");
        if(!ok)footFeelFailures++;
    }
    void AuditFeet(){
        if(footFeelLegacy){FootNeed(false,"run A/B without forcing -footFeelLegacy");return;}
        foreach(bool sprint in new[]{false,true}){
            string gait=sprint?"sprint":"walk";
            FootTrial at30=RunFootTrial(sprint,0,false);
            var results=new[]{at30,RunFootTrial(sprint,1,false),RunFootTrial(sprint,2,false),RunFootTrial(sprint,3,false)};
            FootTrial old=RunFootTrial(sprint,2,true);
            foreach(var p in results){
                FootNeed(p.clear&&p.entered&&p.exited&&p.restarted&&p.trace==at30.trace&&Abs(p.stride-at30.stride)<.0001f,
                    $"{gait}: unaltered step/collision sequence through the door, release and responsive return");
                FootNeed(p.paceHi-p.paceLo<.15f&&p.poseFrames>0&&p.restLean<.04f,
                    $"{gait}: steady cadence {p.paceLo:F3}–{p.paceHi:F3} and decayed torso lean {p.restLean:F3}");
            }
            var hi=results[2];
            FootNeed(old.trace==hi.trace&&old.stop==hi.stop&&old.last==hi.last&&old.stride==hi.stride&&hi.noStepFrames>0,
                $"{gait}: same 90 Hz physical trace even on 144 Hz frames with no step");
            FootNeed(old.paceHi-old.paceLo>(hi.paceHi-hi.paceLo)+.20f,
                $"{gait}: legacy 144 Hz pace {old.paceLo:F3}–{old.paceHi:F3} vs fixed {hi.paceLo:F3}–{hi.paceHi:F3} m/s");
            FootNeed(hi.plantSlide<=old.plantSlide+.002f&&hi.footLock&&hi.lockedSlide<.002f,
                $"{gait}: grounded ankle motion {old.plantSlide*100:F2} → {hi.plantSlide*100:F2} cm; supported shoe slip {hi.lockedSlide*100:F2} cm (locked {hi.footLock})");
        }
        // Hold sprint against a real closed bay beside the open doorway.
        // The motor still commands north; the pose sees accepted motion.
        probeLegacyFoot=false;ResetHeroGait();hero.ready=false;
        foot=new(-11.8f,37.42f);facing=0;velocity=walkMotion=V.zero;
        for(int i=0;i<164;i++){
            clock+=Step;MoveOnFoot(new Controls{axes=V.up,shift=true},6.4f);
            if(i%3==2)DrawHeroGait(3*Step);
        }
        FootNeed(!Inside&&foot.y>39.26f&&foot.y<39.55f&&velocity.y>6&&walkMotion.sqrMagnitude<.00001f
            &&hero.pace<.01f&&!Solid(foot,.31f),"closed frontage blocks the capsule and stops the stance without eating input");
    }
    void FootFeelFrames(){
        if(delay-->0)return;
        if(footProofCount==0){
            AuditFeet();
            if(footFeelFailures!=0){Application.Quit(2);return;}
        }
        if(footProofCount==4){Debug.Log("ROUTE PASS – Vojta foot plant, frame cadence and unchanged café movement");Application.Quit();return;}
        bool run=footProofCount>=2,old=footProofCount%2==0;
        var sample=RunFootTrial(run,2,old,true);
        // Same player, frame index, location, lighting, and camera for each
        // pair. The native crop is only a close view of the existing scene.
        SnapView();Draw(0);
        Vector3 aim=P(sample.last,PoseFloor(hero,sample.last)+.76f),eye=aim+new Vector3(3.1f,4.7f,3.3f);
        cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye,Vector3.up));
        cam.fieldOfView=33;
        string gait=run?"sprint":"walk";
        Checkpoint($"{footProofCount+1:00}-{gait}-{(old?"legacy":"fixed")}");
        footProofCount++;
    }
}
