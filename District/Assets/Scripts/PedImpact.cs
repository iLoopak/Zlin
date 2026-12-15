using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    sealed class PedReaction {
        public V toward,from,target;
        public float began,strength,lean,lift;
        public bool down;
        public float Duration=>down?1.34f:.65f;
    }

    readonly struct FlingPose {
        public readonly float throwAlong,tilt,air,landing,brace;
        public FlingPose(float t){
            // Authored game pose, not a ballistic simulation. Move early
            // under the lifted silhouette, then carry some energy along the
            // ground before bracing to stand. Keep the existing total delay.
            throwAlong=.56f*Ramp(0,.27f,t)+.30f*Ramp(.07f,.385f,t)+.14f*Ramp(.30f,.59f,t);
            tilt=Ramp(.014f,.335f,t)*(1-Ramp(.60f,1.30f,t));
            air=Ramp(.021f,.139f,t)*(1-Ramp(.159f,.328f,t));
            landing=Ramp(.235f,.376f,t)*(1-Ramp(.55f,.81f,t));
            brace=Ramp(.62f,.93f,t)*(1-Ramp(.93f,1.28f,t));
        }
    }

    // Only ambient characters take this short non-graphic reaction. Mission
    // actors/porters keep their existing safe exclusion volume and dialogue.
    void ReactWalker(ResolvedContact hit){
        var a=hit.face.agent;
        if(a==null||!a.person||a.bump!=null||hit.closing<1.6f)return;
        var away=-hit.normal;
        if(away.sqrMagnitude<.8f)away=a.d;
        V direction=a.detour.sqrMagnitude>.12f?a.detour.normalized:away;
        if(V.Dot(away,direction)<-.15f)direction=away;
        var p=new PedReaction{toward=direction,from=a.p,target=a.p,began=clock,strength=Ramp(1.6f,7.5f,hit.closing)};
        // A genuine incident in open space can sit the walker down briefly.
        // Narrow paths use the same stagger instead of pushing anyone through
        // a wall; authored routes remain unchanged.
        if(hit.closing>=6.8f){
            for(int i=0;i<2;i++){
                p.toward=i==0?direction:away;
                float room=Clamp(.63f+.108f*(hit.closing-6.8f),.63f,1.27f);
                p.target=a.p+p.toward*room;
                p.down=true;p.lean=.76f;
                a.bump=p;
                if(!WalkerFits(a,p.target,true))continue;
                p.lean=0;
                V home=a.At(a.travel);
                a.detour=p.target-home;
                a.waitUntil=clock+p.Duration+.18f;
                a.yieldingCar=true;
                return;
            }
        }
        p.down=false;p.lean=0;
        p.toward=direction;
        a.bump=p;
    }
    bool StepWalkerImpact(Agent a){
        var p=a.bump;
        if(p==null)return false;
        float age=clock-p.began;
        if(age>=p.Duration){
            a.bump=null;
            return false;
        }
        if(!p.down)return false; // existing safe sidestep provides a real step under the stagger
        var pose=new FlingPose(age);
        V before=a.p;
        V intended=V.Lerp(p.from,p.target,pose.throwAlong);
        // Keep substep travel small and every pose inside the previous
        // lawful envelope; being visibly off-balance never removes contact.
        V next=V.MoveTowards(before,intended,Step*5.2f);
        float previous=p.lean;
        p.lean=pose.tilt;
        if(WalkerFits(a,next,true))a.p=next;
        else{
            // The pose cannot grow into a moving car, pole, player or another
            // walker. Try a reduced tilt before falling back to an upright pose.
            p.lean=Min(previous,pose.tilt);
            if(WalkerFits(a,next,true))a.p=next;
            else if(!WalkerFits(a,a.p,true))p.lean=0;
        }
        float travel=Ramp(.036f,.23f,D(a.p,p.from));
        float posture=pose.tilt>.001f?Clamp01(p.lean/pose.tilt):0;
        p.lift=.36f*pose.air*travel*posture;
        a.motion=(a.p-before)/Step;
        a.moved=Lerp(a.moved,a.motion.magnitude,.12f);
        return true;
    }
    void ResetWalkerImpacts(){
        foreach(var a in crowd)if(a.bump!=null){
            a.bump=null;
            a.waitUntil=clock;
            // Do not teleport an off-path character into another car/walker.
            // Existing StepAside walks back when their original path is clear.
        }
    }

    void DrawStreetWalker(Agent a,float dt){
        var f=a.walker;
        if(f==null||dt<=0)return;
        StepPose(f,a.p,Angle(a.d),dt);
        DrawTrafficDriverExit(a);
        var p=a.bump;
        if(p==null&&!a.bumpShown)return;
        a.bumpShown=p!=null;
        float t=p!=null?Clamp01((clock-p.began)/p.Duration):1;
        float down=p!=null&&p.down?p.lean:0;
        if(f.umbrella)f.umbrella.gameObject.SetActive(p==null||t>.9f);
        foreach(var shade in f.shade)shade.gameObject.SetActive(down<.23f&&(p==null||p.lift<.018f));
        if(f.contactShade){
            f.contactShade.localPosition=Vector3.zero;
            f.contactShade.localRotation=Quaternion.identity;
            f.contactShade.localScale=Vector3.one;
        }
        if(p==null)return;
        if(!p.down){
            float j=Sin(PI*Clamp01(t*1.14f))*(.32f+.68f*p.strength);
            float lateral=V.Dot(p.toward,Right(a.d)),forward=V.Dot(p.toward,a.d);
            f.chest.localRotation*=Quaternion.Euler(8*j*forward,-16*j*lateral,-20*j*lateral);
            for(int i=0;i<2;i++){
                int s=i==0?-1:1;
                f.sleeve[i].localRotation*=Quaternion.Euler(-19*j,s*6*j,s*32*j);
                f.arm[i].localRotation*=Quaternion.Euler(-34*j,0,0);
            }
            return;
        }
        if(down<.001f)return;
        var pose=new FlingPose(clock-p.began);
        float air=p.lift/.36f;
        float settle=pose.landing*down;
        float brace=pose.brace*down;
        float fallSide=Sign(V.Dot(p.toward,Right(a.d)));
        // Tip around the hips: one hip leads and the legs trail at different
        // angles. The small visual gap above a fixed shadow sells the brief
        // lift even with the gameplay lens high above the road.
        float incline=Atan2(Footing(a.p+p.toward*.6f)-Footing(a.p-p.toward*.6f),1.2f)*Rad2Deg;
        float heading=Angle(a.d)+DeltaAngle(Angle(a.d),Angle(p.toward))*Ramp(0,.55f,down);
        var rot=Quaternion.Euler(0,heading,0)*Quaternion.Euler((84-incline)*down,0,fallSide*(12*air-6*settle));
        float hipHeight=.935f-.624f*down+p.lift+.065f*brace;
        Vector3 hip=P(a.p,Footing(a.p)+f.scale*hipHeight);
        f.root.SetPositionAndRotation(hip-rot*(Vector3.up*(.935f*f.scale)),rot);
        f.chest.localPosition=new(0,.935f,0);
        f.chest.localRotation=Quaternion.Euler(-7*down+8*air,-fallSide*(12*air+8*brace),fallSide*(6*air-9*settle));
        f.head.localRotation=Quaternion.Euler(-13*down+5*air,fallSide*(11*down-9*air),-fallSide*5*air);
        for(int i=0;i<2;i++){
            int side=i==0?-1:1;
            bool leads=side*fallSide>0;
            f.thigh[i].localPosition=new(side*.095f*f.build,.935f,0);
            f.thigh[i].localRotation=Quaternion.Euler(-down*(leads?31:22)-air*(leads?31:9)-brace*25,0,
                side*(down*7+air*(leads?6:11)));
            f.shin[i].localRotation=Quaternion.Euler(down*(leads?42:36)+air*(leads?30:14)+29*brace,0,0);
            f.boot[i].localRotation=Quaternion.Euler(-7*down+5*air,side*3*air,0);
            f.sleeve[i].localRotation=Quaternion.Euler(down*(leads?-42:-24)+air*(leads?-9:33)-brace*30,
                side*10*air,side*(8+down*21+air*(leads?19:31)));
            f.arm[i].localRotation=Quaternion.Euler(-down*(leads?23:35)-air*(leads?4:20)-brace*36,0,-side*7*air);
        }
        // A toe rotates below the ankle as the root tips. Fit the low
        // shoes to the local walk surface, without moving the collision root
        // or turning the visible lift into an unbounded physics bounce.
        float clear=0;
        foreach(var boot in f.boot){
            float Below(float x,float z){
                Vector3 sole=boot.TransformPoint(x,-.084f,z);
                return Footing(OnPlan(sole))+.012f-sole.y;
            }
            clear=Max(clear,Max(Max(Below(.043f,-.076f),Below(-.043f,-.076f)),
                Max(Below(.043f,.172f),Below(-.043f,.172f))));
        }
        f.root.position+=Vector3.up*Clamp(clear,0,.148f);
        if(f.contactShade){
            V shadePoint=a.p+.052f*down*p.toward;
            var shadeForward=P(p.toward,Tan(incline*Deg2Rad));
            f.contactShade.SetPositionAndRotation(P(shadePoint,Footing(shadePoint)+.008f),
                Quaternion.LookRotation(shadeForward,Vector3.up));
            f.contactShade.localScale=new(Lerp(1,.75f,down),1,1+down*.35f+air*.12f);
        }
    }
}
