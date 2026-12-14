using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    const float Upper=.448f,Lower=.447f;
    float Footing(V p){
        if(SportStairFloor(p,out float raised))return raised;
        var visit=LandmarkAccessAt(p);
        if(visit!=null)return visit.Surface(p)+.004f;
        float cafe=Min(Min(p.x+19.7f,-4.7f-p.x),Min(p.y-39.5f,48.85f-p.y));
        return Grade(p.x,p.y)+Lerp(.104f,.146f,Ramp(-.45f,.13f,cafe));
    }
    float PoseFloor(Figure f,V p)=>f!=hero?Footing(p):below?LowLevel(p.x,p.y)+.11f:HeroFooting(p);

    // Per-foot contact lives only in the pose. Never correct the character
    // root, its heading or the phase shared with the footstep sounds.
    struct Sole {
        public V anchor;
        public bool planted;
        public float phase,z,across,lift,pitch,slope;
    }

    void TargetSole(ref Sole shoe,Figure f,int side,V position,V ahead,float ground,
                     float cycle,float stance,float run,float hip,bool reset,float deck){
        float u=Repeat(f.phase+(side<0?0:.5f),1);
        float contact=Clamp01(u/stance);
        float swing=Clamp01((u-stance)/(1-stance));
        float arc=Sin(PI*swing);
        float reach=cycle*stance*.5f;
        float footZ=u<stance?reach-u*cycle:
            Lerp(-reach,reach,SmoothStep(0,1,swing))-.073f*Sin(2*PI*swing);
        float z=Lerp(side*.046f,footZ,f.weight);
        float x=side*.117f*f.build;
        V right=Right(ahead);
        V point=position+(ahead*z+right*x)*f.scale;
        // Hold the sole through weight transfer. Release near toe-off,
        // when changing direction sharply or coming to a standstill.
        bool support=u<stance&&f.weight>.35f;
        if(!reset&&support&&shoe.planted&&u>=shoe.phase){
            V correction=(shoe.anchor-point)/f.scale;
            float hold=Ramp(.35f,.86f,f.weight)*(1-Ramp(.75f,1,contact));
            hold*=1-Ramp(.0064f,.0225f,correction.sqrMagnitude);
            x+=Clamp(V.Dot(correction,right),-.057f,.057f)*hold;
            z+=Clamp(V.Dot(correction,ahead),-.084f,.084f)*hold;
        }else shoe.anchor=point;
        shoe.phase=u;shoe.planted=support;

        // Rock around the heel at touchdown and the toe on departure.
        // The sole in Limbs is 85 mm below the ankle, -79..180 mm long.
        float heel=1-Ramp(0,.19f,contact)+Ramp(.76f,1,swing);
        float toe=Ramp(.73f,1,contact)*(1-Ramp(0,.24f,swing));
        float pitch=(toe*(13+5*run)-heel*7)*f.weight;
        float pivot=pitch>0?.18f:-.079f;
        float s=Sin(pitch*Deg2Rad),c=Cos(pitch*Deg2Rad);
        float rise=arc*(.126f+run*.173f)*f.weight+pivot*s+.085f*(c-1);
        shoe.z=z+.085f*s+pivot*(1-c);
        shoe.across=x-(side*.095f*f.build+hip);
        V sole=position+(ahead*z+right*x)*f.scale;
        float Floor(V pt)=>PoseFloor(f,pt)+deck;
        shoe.slope=Clamp((Floor(sole)-ground)/f.scale,-.1f,.1f);
        float incline=Atan2(Floor(sole-.138f*ahead)-Floor(sole+.138f*ahead),.276f)*Rad2Deg;
        shoe.lift=rise+shoe.slope;
        shoe.pitch=pitch+arc*(18+22*run)*Cos(PI*swing)*f.weight+incline*(1-arc);
    }

    // Highest reachable hip; both legs still share one pelvis.
    static float SoleReach(Sole shoe){
        const float span=Upper+Lower-.001f;
        return .085f+shoe.lift+Sqrt(Max(.01f,span*span-shoe.z*shoe.z-shoe.across*shoe.across));
    }

    // Old seated poses retain their explicit leg spread; a walking leg
    // rotates its full two-link plane towards the supporting foot instead.
    void Plant(Figure f,int i,float pelvis,float z,float lift,float roll,float sideStep=0,float hip=0,float? across=null){
        float down=pelvis-.085f-lift;
        float bank=0;
        if(across.HasValue){
            float lateral=across.Value;
            bank=Atan2(lateral,down)*Rad2Deg;
            down=Sqrt(down*down+lateral*lateral);
        }
        float reach=Clamp(Sqrt(z*z+down*down),.01f,Upper+Lower-.001f);
        float thigh=Atan2(-z,down)-Acos(Clamp((Upper*Upper+reach*reach-Lower*Lower)/(2*Upper*reach),-1,1));
        float bend=Acos(Clamp((reach*reach-Upper*Upper-Lower*Lower)/(2*Lower*Upper),-1,1));
        int side=i==0?-1:1;
        f.thigh[i].localPosition=new(side*.095f*f.build+hip,pelvis,0);
        f.thigh[i].localRotation=across.HasValue
            ? Quaternion.Euler(0,0,bank)*Quaternion.Euler(thigh*Rad2Deg,0,0)
            : Quaternion.Euler(thigh*Rad2Deg,0,side*(1.6f+sideStep));
        f.shin[i].localRotation=Quaternion.Euler(bend*Rad2Deg,0,0);
        f.boot[i].rotation=f.root.rotation*Quaternion.Euler(roll,side*5,0);
        Vector3 ankle=f.root.InverseTransformPoint(f.boot[i].position);
        f.shade[i].localPosition=new(ankle.x,.016f,ankle.z);
        f.shade[i].localScale=Vector3.one*Lerp(1,.17f,Ramp(.01f,.23f,lift));
    }
    struct WalkPose {
        public V point;
        public float heading,ground,time,walk,run,beat,sway,pelvis,rest,hip,lean,turn;
        public Sole left,right;
        public bool fresh;
    }
    void StepPose(Figure f,V position,float heading,float dt,float localTravel=-1,float deck=0){
        if(dt<=0)return;
        var pose=SolveWalkPose(f,position,heading,dt,localTravel,deck,false);
        DrawWalkPose(f,pose,dt);
    }
    WalkPose SolveWalkPose(Figure f,V position,float heading,float dt,float localTravel,float deck,bool fixedHero){
        float travel=(localTravel>=0?localTravel:D(f.previous,position))/f.scale;
        bool first=!f.ready||travel>1.3f;
        f.ready=true;
        float delta=first?0:DeltaAngle(f.heading,heading);
        if(first){f.pace=f.weight=f.turn=f.lean=0;travel=0;}
        f.previous=position;f.heading=heading;
        float ground=PoseFloor(f,position)+deck;

        float rate=travel/dt,prior=f.pace;
        f.pace=Lerp(f.pace,rate,1-Exp(-dt*17));
        f.lean=Lerp(f.lean,Clamp((f.pace-prior)/dt*.06f,-1,1),1-Exp(-dt*9));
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
        float hip=(-.023f*Cos(beat)+.013f*f.turn)*walk;
        V ahead=F(heading);
        bool reset=first||Abs(delta)>32||dt>.12f||localTravel>=0;
        var oldLeft=f.left;var oldRight=f.right;
        TargetSole(ref f.left,f,-1,position,ahead,ground,cycle,stance,run,hip,reset,deck);
        TargetSole(ref f.right,f,1,position,ahead,ground,cycle,stance,run,hip,reset,deck);
        if(fixedHero)SettleHeroSoles(f,position,ahead,ground,hip,rate,reset,oldLeft,oldRight);
        pelvis=Clamp(Min(SoleReach(f.left),SoleReach(f.right)),pelvis-.064f,pelvis);
        return new WalkPose{point=position,heading=heading,ground=ground,time=t,walk=walk,run=run,beat=beat,sway=sway,
            pelvis=pelvis,rest=rest,hip=hip,lean=f.lean,turn=f.turn,left=f.left,right=f.right,fresh=first};
    }
    void DrawWalkPose(Figure f,in WalkPose pose,float dt){
        if(footFeelCheck&&f==hero)footProofPose=pose;
        f.root.SetPositionAndRotation(P(pose.point,pose.ground),Quaternion.Euler(0,pose.heading,0));
        float t=pose.time,walk=pose.walk,run=pose.run,beat=pose.beat,sway=pose.sway;
        float pelvis=pose.pelvis,rest=pose.rest,hip=pose.hip,lean=pose.lean,turn=pose.turn;
        f.chest.localPosition=new(hip+.008f*rest,pelvis+.004f*Sin(t),0);
        f.chest.localRotation=Quaternion.Euler(2+walk*(4+9*run)+.72f*rest+4*lean,-sway*(6+4*run)+turn*9,1.9f*sway-5*turn);
        f.head.localRotation=Quaternion.Euler(-2-walk*6+Sin(t*.69f)*2-3*lean,Cos(t*.84f)*6*(1-walk)+turn*12+sway*3,-sway*1.5f);
        for(int i=0;i<2;i++){
            int side=i==0?-1:1;
            var shoe=i==0?pose.left:pose.right;
            Plant(f,i,pelvis,shoe.z,shoe.lift,shoe.pitch,hip:hip,across:shoe.across);
            var shade=f.shade[i].localPosition;shade.y=.018f+shoe.slope;f.shade[i].localPosition=shade;
            float pump=side*Sin(beat+.093f*Sin(f.seed))*(20+run*19)*walk;
            float ease=(1-walk)*(i==0?4+Sin(f.seed)*3:1.5f);
            f.sleeve[i].localRotation=Quaternion.Euler(9+pump+run*9+side*rest*1.8f+ease,side*-6,side*(8+run*4));
            f.arm[i].localRotation=Quaternion.Euler(-22-run*39-2*walk-2*rest-Abs(pump)*.3f-ease*2,0,-side*7);
            if(f.style==Look.Rain&&i==1&&!f.outfit.Active){
                f.sleeve[i].localRotation=Quaternion.Euler(-2,0,9);
                f.arm[i].localRotation=Quaternion.Euler(-98,0,0);
                f.umbrella.position=f.arm[i].TransformPoint(-.011f,-.327f,.045f);
            }
        }
        if(f.outfit.Active)PasserbyPose(f,dt,pose.fresh);
        PoseCarriedSvit(f,sway,run);
    }
}
