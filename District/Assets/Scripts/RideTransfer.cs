using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    // Cosmetic handoff only. The existing Use / LeaveCar action owns the actor,
    // vehicle, doorway choice and input immediately, even during these frames.
    const float RideTransferTime=.42f;
    struct RideHandoff {
        public Ride owner;
        public V source,side,lip,park;
        public float heading,yaw,time,door;
        public bool boarding,lower;
    }
    readonly struct RideTransferFrame {
        public readonly V spot;
        public readonly float heading,weight,door;
        public readonly bool show;
        public RideTransferFrame(V spot,float heading,float weight,float door,bool show){
            this.spot=spot;this.heading=heading;this.weight=weight;this.door=door;this.show=show;
        }
    }
    RideHandoff handoff;

    bool RideArtClear(Ride r,V p,float radius,bool lower){
        // The silhouette never changes the contact geometry or claims an exit.
        if(lower){
            if(!Slot(p)||Abs(Across(p))+radius+.31f>=Bore(p.y)||
                Abs(LowLevel(p.x,p.y)-LaneGround(r.p.x,r.p.y))>.36f)return false;
        }else if(Solid(p,radius)||GhOpen(p)||Mouth(p)&&Slot(p))return false;
        return !HitsRide(p,radius,r,belowStreet:lower)&&!Occupied(p,radius,belowStreet:lower);
    }
    float DoorSweep(Ride r,float side,bool lower){
        var b=profiles[r.style];
        V ahead=F(r.yaw),right=Right(ahead)*side;
        V hinge=r.p+right*(b.w-.011f)+ahead*(b.cowl-.23f);
        // Keep the decorative leaf out of a wall, parked neighbour or kerbside walker.
        // Narrow gaps may still allow the actual game action, with no shown swing.
        for(int angle=9;angle<=45;angle+=9){
            V leaf=right*Sin(angle*Deg2Rad)-ahead*Cos(angle*Deg2Rad);
            for(int j=1;j<=4;j++)
                if(!RideArtClear(r,hinge+leaf*(j*.285f),.15f,lower))return angle-9;
        }
        return 45;
    }
    void BeginRideTransfer(V source,bool suppressed){
        handoff=default;
        if(suppressed||reduceShake||!ride.model)return;
        var body=profiles[ride.style];
        V ahead=F(yaw),right=Right(ahead),rel=source-car;
        float across=V.Dot(rel,right),along=V.Dot(rel,ahead),hinge=body.cowl-.23f;
        bool lower=ride.inPracePassage;
        if(Abs(across)<body.w+.055f||Abs(across)>body.w+1.23f||
            along<hinge-1.32f||along>hinge+.26f||!RideArtClear(ride,source,.22f,lower))return;
        V outward=right*Sign(across);
        // A short weight transfer into the opening, not a render pose in the
        // nearest seat. The driver never appears in the passenger position.
        V lip=driving?source-outward*.22f:
            car+outward*(body.w+.035f)+ahead*Clamp(along,hinge-.92f,hinge-.27f);
        for(int i=1;i<=3;i++)
            if(!RideArtClear(ride,V.Lerp(source,lip,i/3f),.22f,lower))return;
        handoff=new RideHandoff{owner=ride,source=source,lip=lip,park=car,side=outward,heading=facing,
            yaw=yaw,time=clock,boarding=!driving,lower=lower,door=DoorSweep(ride,Sign(across),lower)};
    }
    RideTransferFrame ReadRideTransfer(){
        if(handoff.owner==null)return default;
        float age=clock-handoff.time;
        if(handoff.owner!=ride||!ride.model||handoff.boarding!=driving||handoff.lower!=ride.inPracePassage||
            handoff.time!=doorStart||age>=RideTransferTime||age<0||reduceShake||ServiceActive||
            KilnActive||ArchiveActive||RallyActive||StoryTalking||InOpening){handoff=default;return default;}

        float u=age/RideTransferTime;
        // A quick launch takes precedence over outside body animation. As the
        // door leaves its parked footprint it closes, rather than trailing in space.
        float parked=(1-Ramp(.13f,.425f,D(car,handoff.park)))*
            (1-Ramp(4,17,Abs(DeltaAngle(handoff.yaw,yaw))));
        float angle=handoff.door*Min(Ramp(.02f,.35f,u),1-Ramp(.52f,1,u))*parked;
        if(handoff.boarding){
            float along=Ramp(.04f,.70f,u);
            V q=V.Lerp(handoff.source,handoff.lip,along);
            // The final few centimetres of silhouette are behind the cabin
            // shoulder; do not show somebody seated through opaque glazing.
            bool show=along<.997f&&parked>.27f;
            float face=LerpAngle(handoff.heading,Angle(-handoff.side),Ramp(0,.41f,u));
            return new RideTransferFrame(q,face,Ramp(.06f,.68f,u),angle,show);
        }
        float walking=1-Ramp(.026f,.31f,D(foot,handoff.source));
        float pose=(1-Ramp(.04f,.76f,u))*walking*parked;
        V point=foot+(handoff.lip-handoff.source)*pose;
        // Recheck the offset against actual walking/traffic; never draw the old
        // doorway through an obstacle the actor has already walked around.
        if(pose>0&&!RideArtClear(ride,point,.19f,handoff.lower)){point=foot;pose=0;}
        return new RideTransferFrame(point,facing,pose,angle,pose>0);
    }
    void DrawTransferPose(RideTransferFrame frame)=>DrawTransferPoseFor(hero,frame,driving);
    void DrawTransferPoseFor(Figure f,RideTransferFrame frame,bool boarding){
        if(!frame.show)return;
        float ground=PoseFloor(f,frame.spot),weight=frame.weight;
        f.root.SetPositionAndRotation(P(frame.spot,ground),Quaternion.Euler(0,frame.heading,0));
        V ahead=F(frame.heading),right=Right(ahead);
        float pelvis=.954f-weight*(boarding?.37f:.25f);
        var chest=new Vector3(0,pelvis,0);
        f.chest.localPosition=boarding?chest:Vector3.Lerp(f.chest.localPosition,chest,weight);
        var torso=Quaternion.Euler(4+weight*19,0,0);
        var head=Quaternion.Euler(-2+weight*10,0,0);
        f.chest.localRotation=boarding?torso:Quaternion.Slerp(f.chest.localRotation,torso,weight);
        f.head.localRotation=boarding?head:Quaternion.Slerp(f.head.localRotation,head,weight);
        for(int i=0;i<2;i++){
            int side=i==0?-1:1;
            float z=side*Lerp(.046f,.187f,weight);
            V sole=frame.spot+(ahead*z+right*(side*.113f*f.build))*f.scale;
            float lift=Clamp((PoseFloor(f,sole)-ground)/f.scale,-.09f,.09f);
            var thigh=f.thigh[i].localRotation;var shin=f.shin[i].localRotation;var boot=f.boot[i].localRotation;
            var hip=f.thigh[i].localPosition;var shadow=f.shade[i].localPosition;var shadeScale=f.shade[i].localScale;
            Plant(f,i,pelvis,z,lift,0,across:side*.018f*f.build);
            if(!boarding){
                f.thigh[i].localPosition=Vector3.Lerp(hip,f.thigh[i].localPosition,weight);
                f.thigh[i].localRotation=Quaternion.Slerp(thigh,f.thigh[i].localRotation,weight);
                f.shin[i].localRotation=Quaternion.Slerp(shin,f.shin[i].localRotation,weight);
                f.boot[i].localRotation=Quaternion.Slerp(boot,f.boot[i].localRotation,weight);
                f.shade[i].localPosition=Vector3.Lerp(shadow,f.shade[i].localPosition,weight);
                f.shade[i].localScale=Vector3.Lerp(shadeScale,f.shade[i].localScale,weight);
            }
            var sleeve=Quaternion.Euler(Lerp(12,-34,weight),0,side*(7+weight*6));
            var arm=Quaternion.Euler(Lerp(-25,-51,weight),0,-side*5);
            f.sleeve[i].localRotation=boarding?sleeve:Quaternion.Slerp(f.sleeve[i].localRotation,sleeve,weight);
            f.arm[i].localRotation=boarding?arm:Quaternion.Slerp(f.arm[i].localRotation,arm,weight);
        }
    }
}
