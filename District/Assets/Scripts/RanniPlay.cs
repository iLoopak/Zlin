using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
using Zlin.Story;
using Leg=Zlin.Story.Ranni.Leg;

public partial class District {
    readonly Ranni ranni=new();
    Agent lineSix;
    int lastSpillHit;
    static readonly V modulDesk=new(112.6f,99.5f);
    static readonly V modulFront=modulDesk+V.down*1.35f;
    int RanniStop=>ranni.SecondStop?1:0;
    V RanniGoal{
        get{
            if(ranni.Goal==Leg.Site)return modulFront;
            if(ranni.Goal!=Leg.Coffee)return counter;
            // Front door on the 18 m westbound articulated bus, on the kerb side.
            float x=stops[RanniStop]-7.72f;
            return new(x,BusZ(x)+2.65f);
        }
    }
    bool AtRanniGoal=>!driving&&!below&&ranni.Goal switch {
        Leg.Coffee=>D(foot,RanniGoal)<2.35f,
        Leg.Pickup or Leg.Home=>AtCounter,
        Leg.Site=>D(foot,modulFront)<1.9f,
        _=>false
    };

    void StartRanni(){
        if(!AtCounter||ranni.Active||odvoz.Active)return;
        lineSix=crowd.Find(a=>a.bus&&a.articulated);
        bool late=lineSix!=null&&lineSix.p.x<stops[0]&&lineSix.p.x>=stops[1];
        ranni.Start(late);
        StartOpening();
        // Opt-in story dawn only. Don't force rain or override a manual weather setting.
        var sky=Zlin.Atmosphere.AtmosphereDirector.Active;
        if(sky)sky.SetTime(5+46.0/60);
        Cue("cue.start");
        Note("RANNI start");
    }

    void ReleaseSix(){
        if(ranni.DoorsOpen&&lineSix!=null)lineSix.dwell=Min(lineSix.dwell,2.25f);
    }

    // Called before the original parcel / boarding interactions. An off-target E
    // still reaches a vehicle, but can never start a second job in the café.
    bool RanniUse(){
        if(!ranni.Active)return false;
        // While the city map owns M, don't enter a dialogue under it. A dialogue
        // owns E and blocks M, so the two overlays must never open together.
        if(atlasOpen||ranni.Talking)return true;
        if(!AtRanniGoal)return AtCounter;
        switch(ranni.Goal){
            case Leg.Coffee:
                if(!ranni.DoorsOpen)return false;
                ReleaseSix();ranni.HandOver();Play2D("parcel.handoff",.8f);break;
            case Leg.Pickup:
                ranni.PickUp();lastSpillHit=collisions;Play2D("parcel.pickup",.8f);break;
            case Leg.Site:
                ranni.Deliver();Play2D("parcel.handoff",.8f);break;
            case Leg.Home:
                ranni.Settle();Cue("cue.done");break;
            default:return false;
        }
        velocity=V.zero;
        Note($"RANNI {ranni.Goal} coffee={ranni.Coffee} tip={ranni.Tip}");
        return true;
    }

    bool RanniCanCall=>ranni.Goal==Leg.Coffee&&!ranni.DoorsOpen&&ranni.Waiting>=8;
    bool RanniExtra(){
        if(odvoz.Active||ranni.Talking)return false;
        if(!ranni.Active){
            if(!AtCounter)return false;
            StartRanni();
        }else if(!AtRanniGoal)return false;
        else if(RanniCanCall)ranni.MissBus();
        else if(ranni.Goal==Leg.Pickup||ranni.Goal==Leg.Site)ranni.Examine();
        else return false;
        velocity=V.zero;
        return true;
    }

    // No implicit answer, timeout or dialogue advance on held movement keys.
    bool RanniInput(Keyboard k){
        if(atlasOpen)return false;
        if(ranni.Active&&k.backspaceKey.wasPressedThisFrame){
            EndOpening(true);
        }else if(InOpening){
            if(!k.spaceKey.wasPressedThisFrame&&!k.eKey.wasPressedThisFrame&&!k.enterKey.wasPressedThisFrame)return false;
            EndOpening(false);
        }else if(ranni.Choosing){
            bool yes=k.digit1Key.wasPressedThisFrame,no=k.digit2Key.wasPressedThisFrame;
            if(yes!=no)ranni.Answer(yes);
        }else if(ranni.Talking){
            if(k.eKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame)ranni.Next();
            else if(k.spaceKey.wasPressedThisFrame)ranni.Skip();
        }else if(!k.fKey.wasPressedThisFrame||!RanniExtra())return false;
        interact=false;
        return true;
    }

    void RanniStep(Controls c){
        if(ranni.Goal==Leg.Coffee){
            bool open=lineSix!=null&&lineSix.served==RanniStop&&lineSix.doors==1&&lineSix.dwell>0;
            // Extend only after normal doors/chime logic ran; leave other services untouched.
            if(open&&!ranni.DoorsOpen)lineSix.dwell=41.9f;
            ranni.WatchBus(Step,open);
        }else if(ranni.Goal==Leg.Site){
            // Work in seconds, not frames. Smooth travel or a walk always keeps full tips.
            float rate=velocity.magnitude>4?3.5f:0;
            if(driving){
                float slide=Abs(V.Dot(ride.vel,Right(F(yaw))));
                rate=Abs(speed)>3&&(c.brake||ride.accel < -10)?28:0;
                rate+=Min(14,Max(0,slide-1)*5);
            }
            ranni.Spill(rate*Step+(collisions>lastSpillHit?22:0));
            lastSpillHit=collisions;
        }
    }
}
