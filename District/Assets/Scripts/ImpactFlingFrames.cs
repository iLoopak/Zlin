using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

// Visual proof mode only. Uses the same actor, exact gameplay lens (first
// pair) and the existing street fixed-step contact path, not a pose injection.
public partial class District {
    bool impactFlingProof;
    int flingFrame;
    Vector3 flingGameEye;
    Quaternion flingGameLook;
    float flingGameFov,flingGameLift;
    PedReaction proofFling;
    V firstFlingPoint;

    void StartFlingFrames(){
        driving=true;below=false;
        Repair(ride);
        SetActorProofLook(15.85);
        bool found=FindWalkerProof(true);
        Expect(found,"hard-reaction capture found a real route with room to move");
        if(!found){FinishImpactCheck();return;}
        firstFlingPoint=proofWalker.p;
        cam.orthographic=false;
        SnapView();Draw(1);
        flingGameEye=cam.transform.position;flingGameLook=cam.transform.rotation;
        flingGameFov=cam.fieldOfView;flingGameLift=Shader.GetGlobalFloat("_Lift");
        V side=Right(actorApproach);
        float cameraSide=Solid(proofWalker.p+side*2.7f,.36f)?-1:1;
        V eye=7.6f*actorApproach+side*6.4f*cameraSide;
        FixImpactCamera(proofWalker.p-actorApproach*.50f,1.14f,eye,9.3f,3.0f);
        actorFrameWait=0;flingFrame=1;
        FlingFrames();
    }
    void FlingGameFrame(string name){
        Draw(Step);
        cam.orthographic=false;
        cam.fieldOfView=flingGameFov;
        cam.transform.SetPositionAndRotation(flingGameEye,flingGameLook);
        Shader.SetGlobalFloat("_Lift",flingGameLift);
        CaptureFrame(Path.Combine(folder,name));
        actorFrameWait=4;
    }
    void FlingSteps(int ticks,bool reverse=false){
        var input=reverse?new Controls{axes=V.down}:new Controls{brake=true};
        for(int i=0;i<ticks;i++){
            Sim(input);
            DrawStreetWalker(proofWalker,Step);
        }
    }

    void FlingFrames(){
        if(actorFrameWait-->0)return;
        switch(flingFrame++){
            case 1:
                FlingGameFrame("31-chodec-pred-herni-kamera.png");break;
            case 2:{
                int prior=collisions;float health=ride.health;
                AdvanceRide(ride,actorApproach*10.15f,Angle(actorApproach));
                proofFling=proofWalker.bump;
                Expect(proofFling is {down:true}&&collisions==prior&&ride.health==health,
                    "parked capture follows a real strong contact, without injury state or score");
                if(proofFling is not {down:true}){FinishImpactCheck();return;}
                FlingSteps(14);
                Expect(proofFling.lift>.24f&&proofFling.lift<.37f&&D(proofWalker.p,firstFlingPoint)>.19f&&
                    !CarShape(ride).Meets(PedestrianBody(proofWalker,proofWalker.p),out _),
                    "airborne pose and bounded displacement staged at the stock driving lens");
                Debug.Log($"FLING apex {proofWalker.p} lift {proofFling.lift:F2} camera FOV {flingGameFov:F1}");
                FlingGameFrame("32-chodec-odhozeni-herni-kamera.png");break;
            }
            case 3:ActorProofFrame("33-chodec-odhozeni-detail.png");break;
            case 4:{
                V apex=proofWalker.p;
                FlingSteps(25);
                Expect(proofFling.lift<.001f&&proofFling.lean>.87f&&D(apex,proofWalker.p)>.18f,
                    "landing continues into a short low slide, without resetting the actor");
                ActorProofFrame("34-chodec-dopad-detail.png");break;
            }
            case 5:{
                FlingSteps(62,true);
                for(int i=0;i<180;i++){
                    FlingSteps(1);
                    if(i>=50&&proofWalker.bump==null&&proofWalker.detour==V.zero){
                        FlingSteps(13);break;
                    }
                }
                Expect(proofWalker.bump==null&&proofWalker.detour==V.zero&&D(proofWalker.p,proofWalker.At(proofWalker.travel))<.04f,
                    "the same ambient walker stands and rejoins the path after the hard reaction");
                ActorProofFrame("35-chodec-navrat-detail.png");break;
            }
            default:FinishImpactCheck();return;
        }
    }
}
