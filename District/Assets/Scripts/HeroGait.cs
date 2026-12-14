using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly bool footFeelLegacy=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-footFeelLegacy")>=0;
    WalkPose heroSample;
    float heroSampleAt;
    bool heroSampled,probeLegacyFoot;
    struct HeelStop {
        public bool active;
        public float start,duration;
        public V left,right;
        public float leftHeight,rightHeight,leftExtraPitch,rightExtraPitch;
        // Keep a plant indefinitely only if it ends in a comfortable stance.
        // Otherwise settle in two small steps, with the lead heel held first.
        public int support,first;
    }
    HeelStop heelStop;

    // Draw may see zero, one or several movement steps. Sample the one
    // authoritative 90 Hz motion, never divide metres by a render interval.
    void SampleHeroGait(){
        if(hero==null||footFeelLegacy||probeLegacyFoot)return;
        heroSample=SolveWalkPose(hero,foot,facing,Step,-1,0,true);
        heroSampleAt=clock;heroSampled=true;
    }
    void ResetHeroGait(){
        heroSampled=false;heelStop=default;
    }
    void DrawHeroGait(float dt){
        if(heroSampled&&hero.ready&&heroSampleAt==clock&&heroSample.point==foot&&heroSample.heading==facing&&
            Abs(heroSample.ground-PoseFloor(hero,foot))<.001f){
            DrawWalkPose(hero,heroSample,dt);return;
        }
        // Teleports, independent story poses and vehicle floors have their
        // existing draw-time path, not another copy of this gait or its lock.
        ResetHeroGait();StepPose(hero,foot,facing,dt);
    }
    static V SoleAt(in WalkPose p,Sole shoe,Figure f,int side){
        V d=F(p.heading);
        return p.point+f.scale*(d*shoe.z+Right(d)*(shoe.across+side*.095f*f.build+p.hip));
    }

    void SettleHeroSoles(Figure f,V p,V ahead,float ground,float hip,float speed,bool reset,Sole left,Sole right){
        // No release gate on WASD: unlocking is driven by actual displacement.
        // On a restart the regular distance-based cycle takes over immediately.
        if(reset||!heroSampled||speed>.095f||Abs(DeltaAngle(heroSample.heading,f.heading))>1.3f){
            heelStop=default;return;
        }
        if(!heelStop.active){
            if(heroSample.walk<.18f)return; // initial/no-motion pose needs no extra half-step
            var l=SoleAt(heroSample,left,f,-1);var r=SoleAt(heroSample,right,f,1);
            V side=Right(ahead);
            float lUp=left.lift-left.slope,rUp=right.lift-right.slope;
            bool Fit(V a,int sign){
                var g=(a-p)/f.scale;
                return Abs(V.Dot(g,ahead)-sign*.046f)<=.205f&&Abs(V.Dot(g,side)-sign*.117f*f.build)<=.099f;
            }
            bool lCan=lUp<.037f&&Fit(l,-1),rCan=rUp<.037f&&Fit(r,1);
            int support=lCan&&(!rCan||lUp+(left.planted?0:.016f)<=rUp+(right.planted?0:.016f))?-1:rCan?1:0;
            int first=Abs(lUp-rUp)>.035f?(lUp>rUp?-1:1):V.Dot(r-l,ahead)>=0?-1:1;
            heelStop=new HeelStop{active=true,start=clock,duration=support==0?.23f:.142f,
                left=l,right=r,leftHeight=Max(0,lUp),rightHeight=Max(0,rUp),
                leftExtraPitch=left.pitch-FloorTilt(f,l,ahead),rightExtraPitch=right.pitch-FloorTilt(f,r,ahead),
                support=support,first=first};
        }
        float u=Clamp01((clock-heelStop.start)/heelStop.duration);
        var rightward=Right(ahead);
        void Place(ref Sole shoe,int sign,V from,float lift,float oldPitch){
            bool planted=heelStop.support==sign;
            float gather=heelStop.support!=0?u:sign==heelStop.first?
                InverseLerp(.02f,.49f,u):InverseLerp(.53f,1,u);
            V neutral=p+f.scale*(ahead*(sign*.046f)+rightward*(sign*.117f*f.build));
            // A boot changes X/Z only during its own closing step. Even
            // with a long stride the second ankle waits for the first.
            V world=planted?from:V.Lerp(from,neutral,SmoothStep(0,1,gather));
            var offset=(world-p)/f.scale;
            shoe.z=V.Dot(offset,ahead);
            shoe.across=V.Dot(offset,rightward)-sign*.095f*f.build-hip;
            shoe.slope=Clamp((PoseFloor(f,world)-ground)/f.scale,-.1f,.1f);
            float step=planted?0:(neutral-from).magnitude;
            float soften=1-Ramp(0,.35f,u);
            shoe.lift=shoe.slope+lift*soften+Sin(PI*gather)*Min(.061f,step*.26f);
            shoe.pitch=FloorTilt(f,world,ahead)+oldPitch*soften;
            shoe.anchor=world;shoe.planted=true;
        }
        Place(ref f.left,-1,heelStop.left,heelStop.leftHeight,heelStop.leftExtraPitch);
        Place(ref f.right,1,heelStop.right,heelStop.rightHeight,heelStop.rightExtraPitch);
    }
    float FloorTilt(Figure f,V world,V ahead)=>
        Atan2(PoseFloor(f,world-.138f*ahead)-PoseFloor(f,world+.138f*ahead),.276f)*Rad2Deg;
}
