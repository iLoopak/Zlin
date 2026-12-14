using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    bool driveFeelLegacy;
    float feelWetness=-1;
    float DriveWetness=>feelWetness>=0?feelWetness:atmosphere?atmosphere.Weather.wetness:0;
    float DriveSteer(float current,float target,float rate){
        float delta=Step*rate;
        if(driveFeelLegacy||current==0||current*target>0)return MoveTowards(current,target,delta);
        // Release and countersteer regain the centre quickly; the new turn still
        // ramps in at the car's own rate. Same path for digital or analogue axes.
        const float settle=1.65f;
        float old=Abs(current);
        if(old>=delta*settle)return MoveTowards(current,0,delta*settle);
        return MoveTowards(0,target,delta-old/settle);
    }
    float DriveGrip(Handling h,bool hand,float forward,float turnCommand){
        float grip=hand?h.handGrip:h.grip;
        if(driveFeelLegacy)return grip;
        float wet=DriveWetness;
        if(wet<=0)return grip;
        // Wetness makes purposeful slides a little more pronounced. It does not
        // alter launch, braking, low-speed manoeuvres, or ordinary straight travel.
        float demand=hand?Ramp(2.4f,5.5f,Abs(forward))*.34f:
            Ramp(.7f,.98f,Abs(forward)/Max(1,h.top))*Ramp(.72f,.98f,Abs(turnCommand))*.16f;
        return grip*(1-demand*wet);
    }
    static float SideLoad(Ride r)=>Abs(V.Dot(r.vel,Right(F(r.yaw))));
    float DriveSkid(Ride r)=>r.vel.sqrMagnitude>4.5f?Ramp(.52f,3.8f,SideLoad(r)):0;

    // Modest camera anticipation in car space (not camera yaw). The regular
    // motion lead remains; this only borrows a few metres toward the next turn.
    V CurveLead(Ride r){
        V f=F(r.yaw);
        float forward=V.Dot(r.vel,f);
        if(driveFeelLegacy||forward<4||clock-r.hitAt<.45f)return V.zero;
        float angle=Clamp(r.yawRate*.27f,-24,24);
        float gain=Min(6.6f,forward*.55f)*Ramp(4,8.5f,forward)*(1-.66f*DriveSkid(r));
        return (F(r.yaw+angle)-f)*gain;
    }

    void DrivingReadout(float w,float h){
        var box=new Rect(w-166,h-88,145,64);
        DispatchCard(box,deskBrass);
        float v=Abs(speed),skid=DriveSkid(ride);
        var col=skid>.14f?alarm:deskBrass;
        Caption(new(box.x+10,box.y+2,61,17),skid>.14f?"SMYK":input.brake?"BRZDA":DriveWetness>.55f?"MOKRO":"SUCHO",10,col,true,TextAnchor.MiddleLeft);
        Caption(new(box.x+9,box.y+17,73,36),RoundToInt(v*3.6f).ToString("00"),34,paper,true,TextAnchor.MiddleRight);
        Caption(new(box.x+87,box.y+22,49,26),"km/h",13,amber,true,TextAnchor.MiddleLeft);
        Fill(new(box.x+10,box.y+55,125,3),new Color32(0x46,0x52,0x5b,0xff));
        Fill(new(box.x+10,box.y+55,125*(skid>.14f?skid:Clamp01(v/PlayerTop(ride.h))),3),col);
    }
}
