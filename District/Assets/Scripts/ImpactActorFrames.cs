using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

// Only runs when -streetTest -impactCheck -impactActorFrames are passed.
// City geometry, casts, materials and contacts are unchanged.
public partial class District {
    bool impactActorProof;
    int actorImpactFrame,actorFrameWait;
    Agent proofWalker;
    V actorApproach,carProofPark,carProofHeading;
    Rect carProofPost;
    Mesh proofCleanShell;
    Vector3 impactCameraSubject,impactCameraEye;
    float impactCameraSize;

    static readonly V walkerProofArea=new(-11.8f,34);
    static readonly V[] carProofPosts={new(109,-7),new(141,19.2f),new(137.1f,-17.35f),BrezWalkWest.post,new(140,10.3f),BrezWalkEast.post};
    static readonly float[] walkerProofOffsets={0,.18f,-.2f,.48f,-.55f,.81f,-.87f,1.28f,-1.23f};
    static readonly float[] walkerProofHeadings={90,-90,65,-65,114,-114,42,-42};

    bool FindWalkerProof(bool forFling=false){
        var available=crowd.FindAll(a=>a.person&&a.walker!=null&&a.route!=null);
        available.Sort((a,b)=>(a.p-walkerProofArea).sqrMagnitude.CompareTo((b.p-walkerProofArea).sqrMagnitude));
        foreach(var a in available){
            if(D(a.p,walkerProofArea)>50)break;
            float original=a.travel;
            foreach(float offset in walkerProofOffsets){
                a.travel=original+offset;
                a.Place();
                if(!WalkerFits(a,a.p,true))continue;
                foreach(float theta in walkerProofHeadings){
                    V aim=F(Angle(a.d)+theta);
                    var close=BodyShape(ride.style,a.p,aim);
                    float gap=close.half+PedestrianBody(a,a.p).Radius(-aim);
                    V start=a.p-aim*(gap+.014f);
                    float heading=Angle(aim);
                    if(!Free(ride,start,heading)||
                        ContactAt(ride,start+aim*.054f,heading).agent!=a)continue;
                    V side=Right(aim);
                    bool HasRoom(V toward){
                        if(!forFling)return WalkerFits(a,a.p+toward*.62f,true);
                        var before=a.bump;
                        a.bump=new PedReaction{down=true,lean=.83f,toward=toward};
                        bool clear=WalkerFits(a,a.p+toward*.96f,true);
                        a.bump=before;
                        return clear;
                    }
                    if(!HasRoom(side)&&!HasRoom(-side))continue;
                    proofWalker=a;actorApproach=aim;ride.p=start;ride.yaw=heading;
                    return true;
                }
            }
            a.travel=original;
            a.Place();
        }
        return false;
    }

    bool FindCarProof(){
        // Strike a narrow fixed traffic-sign collar, not a second destructible
        // lamp. This lets the two frames retain the same whole background.
        const float side=.67f;
        foreach(V landmark in carProofPosts)
        foreach(var w in walls){
            if(!roundBases.Contains(w)||(w.center-landmark).sqrMagnitude>.0003f)continue;
            for(int i=0;i<24;i++){
                V aim=F(i*15);
                float heading=Angle(aim);
                Footprint shape=BodyShape(ride.style,V.zero,aim);
                V start=w.center+Right(aim)*(shape.width*side)-aim*(shape.half+w.width*.5f+.014f);
                bool clear=true;
                for(int probe=0;probe<=6&&clear;probe++)clear=Free(ride,start-aim*(.15f*probe),heading);
                if(!clear)continue;
                var hit=ContactAt(ride,start+aim*.100f,heading);
                if(hit.wall!=w||V.Dot(hit.normal,-aim)<.91f)continue;
                carProofPost=w;carProofPark=start-aim*.9f;carProofHeading=aim;
                ride.p=carProofPark;ride.yaw=heading;return true;
            }
        }
        return false;
    }

    void SetActorProofLook(double hour){
        if(!atmosphere)return;
        atmosphere.paused=true;
        atmosphere.SetWeather(Zlin.Atmosphere.WeatherKind.Dry,true);
        atmosphere.SetWetness(0);
        atmosphere.SetTime(hour);
    }
    void FixImpactCamera(V center,float objectHeight,V from,float height,float orthoSize){
        impactCameraSubject=P(center,Grade(center.x,center.y)+objectHeight);
        impactCameraEye=impactCameraSubject+P(from,height);
        impactCameraSize=orthoSize;
    }
    void ActorProofFrame(string name){
        Draw(Step);
        cam.orthographic=true;
        cam.orthographicSize=impactCameraSize;
        cam.transform.position=impactCameraEye;
        cam.transform.LookAt(impactCameraSubject);
        Shader.SetGlobalFloat("_Lift",0);
        CaptureFrame(Path.Combine(folder,name));
        actorFrameWait=4;
    }

    void StartActorImpactFrames(){
        driving=true;below=false;
        Repair(ride);
        SetActorProofLook(15.85);
        bool found=FindWalkerProof();
        Expect(found,"URP walker proof found an actual ambient route and a clear resolved contact");
        if(!found){FinishImpactCheck();return;}
        var a=proofWalker;
        float contactTravel=a.travel;
        // A little pre-roll through the normal gait, ending at the already
        // proven contact pose. The actor is not replaced between takes.
        a.travel=contactTravel-.16f;a.Place();a.walker.ready=false;
        for(int i=0;i<15;i++){
            clock+=Step;
            a.travel=MoveTowards(a.travel,contactTravel,.16f/15);a.Place();
            DrawStreetWalker(a,Step);
        }
        a.travel=contactTravel;a.Place();
        V side=Right(actorApproach);
        float cameraSide=Solid(a.p+side*2.7f,.36f)?-1:1;
        V eye=7.6f*actorApproach+side*6.4f*cameraSide;
        FixImpactCamera(a.p-actorApproach*.59f,1.12f,eye,9.3f,3.0f);
        actorImpactFrame=1;actorFrameWait=0;
        Debug.Log($"IMPACT PROOF walker route anchor {a.p} car {ride.p}");
        ActorImpactFrames();
    }

    void ActorImpactFrames(){
        if(actorFrameWait-->0)return;
        switch(actorImpactFrame++){
            case 1:
                ActorProofFrame("11-chodec-chuze.png");break;
            case 2:{
                int before=collisions;float health=ride.health;
                AdvanceRide(ride,actorApproach*5.15f,Angle(actorApproach));
                for(int i=0;i<21;i++){Sim(default);DrawStreetWalker(proofWalker,Step);}
                Expect(proofWalker.bump is {down:false}&&collisions==before&&ride.health==health,
                    "URP walker proof uses a short non-graphic stumble, no scoring or damage");
                ActorProofFrame("12-chodec-zakopnuti.png");break;
            }
            case 3:{
                for(int i=0;i<230;i++){
                    var reverse=i<62?new Controls{axes=V.down}:new Controls{brake=true};
                    Sim(reverse);DrawStreetWalker(proofWalker,Step);
                    if(i>=135&&proofWalker.bump==null&&proofWalker.detour==V.zero){
                        for(int j=0;j<12;j++){Sim(reverse);DrawStreetWalker(proofWalker,Step);}
                        break;
                    }
                }
                Debug.Log($"IMPACT PROOF walker recovered pos {proofWalker.p} home {proofWalker.At(proofWalker.travel)} " +
                    $"detour {proofWalker.detour} player {ride.p} walk {proofWalker.travel:F3}");
                Expect(proofWalker.bump==null&&proofWalker.detour==V.zero&&D(proofWalker.p,proofWalker.At(proofWalker.travel))<.04f,
                    "URP walker proof recovered and rejoined the same route");
                ActorProofFrame("13-chodec-zotaveni.png");break;
            }
            case 4:{
                Repair(ride);
                SetActorProofLook(17.1);
                bool found=FindCarProof();
                Expect(found,"URP vehicle proof found a real fixed collar and a front-quarter approach");
                if(!found){FinishImpactCheck();return;}
                var filter=ride.model.GetComponent<MeshFilter>();
                proofCleanShell=filter?filter.sharedMesh:null;
                V side=Right(carProofHeading);
                FixImpactCamera(carProofPark+carProofHeading*.67f,.83f,carProofHeading*8.9f-side*7.7f,6.6f,2.4f);
                Debug.Log($"IMPACT PROOF vehicle fixed collar {carProofPost.center} car {ride.p} view {impactCameraEye}");
                ActorProofFrame("21-auto-pred.png");break;
            }
            case 5:{
                int before=collisions;
                for(int i=0;i<13&&collisions==before;i++){
                    clock+=Step;
                    AdvanceRide(ride,carProofHeading*9.7f,Angle(carProofHeading));
                }
                Expect(collisions==before+1&&ride.health<100&&
                    impactTouches.Exists(t=>t.ride==ride&&t.face.wall==carProofPost),
                    "URP vehicle proof came from one actual collision rather than edited wear state");
                var filter=ride.model.GetComponent<MeshFilter>();
                if(proofCleanShell&&proofCleanShell.isReadable)
                    Expect(filter&&filter.sharedMesh!=proofCleanShell,"resolved contact updated the actual visible body mesh");
                else
                    Debug.LogWarning("IMPACT PROOF mesh wear not available in this build; no visual damage claim");
                // Match the clean shot's parking pose and lens after the
                // real impact. Health, mesh and lamps are not altered here.
                ride.p=carProofPark;ride.yaw=Angle(carProofHeading);ride.vel=V.zero;
                ride.jolt=ride.roll=ride.pitch=ride.accel=ride.yawRate=0;
                ActorProofFrame("22-auto-po.png");break;
            }
            default:
                actorImpactFrame=0;
                if(failures==0&&impactFlingProof){StartFlingFrames();return;}
                FinishImpactCheck();return;
        }
    }
}
