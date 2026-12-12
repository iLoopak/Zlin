using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    sealed class PedReaction {
        public V toward,target;
        public float began,strength,lean;
        public bool down;
        public float Duration=>down?1.34f:.65f;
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
        var p=new PedReaction{toward=direction,target=a.p,began=clock,strength=Ramp(1.6f,7.5f,hit.closing)};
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
        float tilt=Ramp(.04f,.32f,age)*(1-Ramp(.69f,1.31f,age));
        V before=a.p;
        V next=V.MoveTowards(before,p.target,Step*Lerp(1.12f,4.35f,1-Ramp(.09f,.48f,age)));
        float previous=p.lean;
        p.lean=tilt;
        if(WalkerFits(a,next,true))a.p=next;
        else{
            // The pose cannot grow into a moving car, pole, player or another
            // walker. Try a reduced tilt before falling back to an upright pose.
            p.lean=Min(previous,tilt);
            if(WalkerFits(a,next,true))a.p=next;
            else if(!WalkerFits(a,a.p,true))p.lean=0;
        }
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
        var p=a.bump;
        if(p==null&&!a.bumpShown)return;
        a.bumpShown=p!=null;
        float t=p!=null?Clamp01((clock-p.began)/p.Duration):1;
        float down=p!=null&&p.down?p.lean:0;
        if(f.umbrella)f.umbrella.gameObject.SetActive(p==null||t>.9f);
        foreach(var shade in f.shade)shade.gameObject.SetActive(down<.26f);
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
        // Tip about the pelvis, not the feet; lower body plants and braces
        // rather than the whole figure rotating through a pavement edge.
        float incline=Atan2(Footing(a.p+p.toward*.6f)-Footing(a.p-p.toward*.6f),1.2f)*Rad2Deg;
        float heading=Angle(a.d)+DeltaAngle(Angle(a.d),Angle(p.toward))*Ramp(0,.35f,down);
        var rot=Quaternion.Euler(0,heading,0)*Quaternion.Euler((78-incline)*down,0,0);
        float tuck=Ramp(.47f,.83f,t)*(1-Ramp(.84f,1,t));
        Vector3 hip=P(a.p,Footing(a.p)+f.scale*Lerp(.935f,.365f,down)+.13f*tuck);
        f.root.SetPositionAndRotation(hip-rot*(Vector3.up*(.935f*f.scale)),rot);
        f.chest.localPosition=new(0,.935f,0);
        f.chest.localRotation=Quaternion.Euler(-12*down,-8*tuck,-7*down);
        f.head.localRotation=Quaternion.Euler(-17*down,12*down,5*down);
        for(int i=0;i<2;i++){
            int s=i==0?-1:1;
            f.thigh[i].localPosition=new(s*.095f*f.build,.935f,0);
            f.thigh[i].localRotation=Quaternion.Euler(-down*(i==0?37f:22f)-tuck*21,0,s*down*9);
            f.shin[i].localRotation=Quaternion.Euler(down*(i==0?47f:35f)+24*tuck,0,0);
            f.boot[i].localRotation=Quaternion.Euler(-16*down,0,0);
            f.sleeve[i].localRotation=Quaternion.Euler(-down*(i==0?45f:27f),0,s*(8+down*27));
            f.arm[i].localRotation=Quaternion.Euler(-down*(29f+tuck*48),0,0);
        }
    }
}
