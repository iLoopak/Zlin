using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    const float Upper=.448f,Lower=.447f;
    static float Footing(V p){
        float cafe=Min(Min(p.x+19.7f,-4.7f-p.x),Min(p.y-39.5f,48.85f-p.y));
        return Grade(p.x,p.y)+Lerp(.104f,.146f,Ramp(-.45f,.13f,cafe));
    }

    // Two-link sagittal solve. Boot pitch is independent of shin pitch.
    void Plant(Figure f,int i,float pelvis,float z,float lift,float roll,float sideStep=0){
        float down=pelvis-.085f-lift;
        float reach=Clamp(Sqrt(z*z+down*down),.01f,Upper+Lower-.001f);
        float thigh=Atan2(-z,down)-Acos(Clamp((Upper*Upper+reach*reach-Lower*Lower)/(2*Upper*reach),-1,1));
        float bend=Acos(Clamp((reach*reach-Upper*Upper-Lower*Lower)/(2*Lower*Upper),-1,1));
        int side=i==0?-1:1;
        f.thigh[i].localPosition=new(side*.095f*f.build,pelvis,0);
        f.thigh[i].localRotation=Quaternion.Euler(thigh*Rad2Deg,0,side*(1.6f+sideStep));
        f.shin[i].localRotation=Quaternion.Euler(bend*Rad2Deg,0,0);
        f.boot[i].rotation=f.root.rotation*Quaternion.Euler(roll,side*5,0);
        Vector3 ankle=f.root.InverseTransformPoint(f.boot[i].position);
        f.shade[i].localPosition=new(ankle.x,.016f,ankle.z);
        f.shade[i].localScale=Vector3.one*Lerp(1,.17f,Ramp(.01f,.23f,lift));
    }
    void StepPose(Figure f,V position,float heading,float dt){
        if(dt<=0)return;
        float travel=D(f.previous,position)/f.scale;
        bool first=!f.ready||travel>1.3f;
        f.ready=true;
        float delta=first?0:DeltaAngle(f.heading,heading);
        if(first){f.pace=f.weight=f.turn=0;travel=0;}
        f.previous=position;f.heading=heading;
        f.root.SetPositionAndRotation(P(position,below&&f==hero?LowLevel(position.x,position.y)+.11f:Footing(position)),Quaternion.Euler(0,heading,0));
        float rate=travel/dt;
        f.pace=Lerp(f.pace,rate,1-Exp(-dt*17));
        f.turn=Lerp(f.turn,Clamp(delta/dt/360,-1,1),1-Exp(-dt*13));
        f.weight=MoveTowards(f.weight,Clamp01(rate*1.6f),dt*(rate>.3f?7:5));
        float t=clock*(1.88f+.22f*Sin(f.seed))+f.seed;
        float walk=f.weight,run=Ramp(2.44f,6.32f,f.pace);
        float cycle=Lerp(1.38f,2.38f,Ramp(.91f,3.35f,f.pace))+.98f*run;
        cycle*=1+.044f*Sin(f.seed);
        f.phase=Repeat(f.phase+(travel+Abs(delta)*.00115f)/cycle,1);
        float stance=Lerp(.542f,.359f,Ramp(1.22f,3.35f,f.pace))-.081f*run;
        float beat=(f.phase-stance*.5f)*2*PI;
        float sway=Sin(beat)*walk;
        float pelvis=.969f-walk*(.048f+.047f*run)+Cos(beat*2)*walk*(.026f+.009f*run);
        float rest=Sin(t)*(1-walk);
        f.chest.localPosition=new(.013f*Cos(beat)*walk+.008f*rest,pelvis+.004f*Sin(t),0);
        f.chest.localRotation=Quaternion.Euler(2+walk*(4+9*run)+.72f*rest,-sway*(6+4*run)+f.turn*9,1.9f*sway-5*f.turn);
        f.head.localRotation=Quaternion.Euler(-2-walk*6+Sin(t*.69f)*2,Cos(t*.84f)*6*(1-walk)+f.turn*12+sway*3,-sway*1.5f);
        for(int i=0;i<2;i++){
            int side=i==0?-1:1;
            float u=Repeat(f.phase+i*.5f,1);
            // During stance the foot travels back at ground speed. Ease through toe-off and swing.
            float swing=Clamp01((u-stance)/(1-stance));
            float arc=Sin(PI*swing);
            float reach=cycle*stance*.5f;
            float footZ=u<stance?reach-u*cycle:
                Lerp(-reach,reach,SmoothStep(0,1,swing))-.073f*Sin(2*PI*swing);
            float lift=arc*(.126f+run*.173f)*walk;
            float pitch=arc*(18+22*run)*Cos(PI*swing)*walk;
            float z=Lerp(side*.046f,footZ,walk);
            V ahead=F(heading);
            V shoe=position+(ahead*z+Right(ahead)*side*.117f*f.build)*f.scale;
            float Floor(V pt)=>below&&f==hero?LowLevel(pt.x,pt.y)+.11f:Footing(pt);
            float slope=Clamp((Floor(shoe)-f.root.position.y)/f.scale,-.1f,.1f);
            float incline=Atan2(Floor(shoe-.138f*ahead)-Floor(shoe+.138f*ahead),.276f)*Rad2Deg;
            Plant(f,i,pelvis,z,lift+slope,pitch+incline*(1-arc));
            var shade=f.shade[i].localPosition;shade.y=.018f+slope;f.shade[i].localPosition=shade;
            float pump=side*Sin(beat+.093f*Sin(f.seed))*(20+run*19)*walk;
            float ease=(1-walk)*(i==0?4+Sin(f.seed)*3:1.5f);
            f.sleeve[i].localRotation=Quaternion.Euler(9+pump+run*9+side*rest*1.8f+ease,side*-6,side*(8+run*4));
            f.arm[i].localRotation=Quaternion.Euler(-22-run*39-2*walk-2*rest-Abs(pump)*.3f-ease*2,0,-side*7);
            if(f.style==Look.Rain&&i==1){
                f.sleeve[i].localRotation=Quaternion.Euler(-2,0,9);
                f.arm[i].localRotation=Quaternion.Euler(-98,0,0);
                f.umbrella.position=f.arm[i].TransformPoint(-.011f,-.327f,.045f);
            }
        }
    }
}
