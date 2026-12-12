using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    bool impactProof;
    int impactProofStage,impactWait;
    StreetLamp proofLamp;
    V proofApproach;
    void StartImpactFrames(StreetLamp l){
        // Select an unobstructed approach to an existing road lamp, using
        // its true collar and the current car hull rather than a test mesh.
        var r=ride;
        for(int i=0;i<16;i++){
            V aim=F(i*22.5f);
            V start=l.p-aim*(CarShape(r).half+l.baseRadius+.018f);
            float heading=Angle(aim);
            if(!Free(r,start,heading)||ContactAt(r,start+aim*.10f,heading).lamp!=l)continue;
            r.p=start;r.yaw=heading;proofLamp=l;proofApproach=aim;break;
        }
        Expect(proofLamp!=null,"real authored lamp has a clean approach for URP before/after");
        if(proofLamp==null){FinishImpactCheck();return;}
        if(atmosphere){atmosphere.SetTime(21.3);atmosphere.Refresh();}
        driving=true;impactProofStage=1;impactWait=0;
        ImpactFrames();
    }
    void ImpactFrames(){
        if(impactWait-->0)return;
        string name;
        switch(impactProofStage++){
            case 1:name="01-lampa-pred.png";break;
            case 2:
                AdvanceRide(ride,proofApproach*10.4f,Angle(proofApproach));
                clock+=1.02f;PoseLamp(proofLamp);
                Expect(proofLamp.broken&&proofLamp.settled,"authored lamp falls in real city after a resolved impact");
                name="02-lampa-po.png";
                break;
            case 3:ResetStreetLamps();name="03-lampa-obnovena.png";break;
            default:
                impactProofStage=0;
                if(failures==0&&impactActorProof){StartActorImpactFrames();return;}
                if(failures==0&&impactFlingProof){StartFlingFrames();return;}
                FinishImpactCheck();return;
        }
        Draw(Step);
        cam.orthographic=true;cam.orthographicSize=7.6f;
        Vector3 subject=P(proofLamp.p,Grade(proofLamp.p.x,proofLamp.p.y)+1.55f);
        cam.transform.position=subject+new Vector3(7.5f,14,-15);
        cam.transform.LookAt(subject);
        CaptureFrame(Path.Combine(folder,name));
        impactWait=4;
    }
}
