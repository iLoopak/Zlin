using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

// ./check.command impact 1280 720 -fast -impactCheck -batchmode
// Uses the same fixed-step hull solver, authored light registry and texture
// replay as play. Fixtures never enter a normal shift or touch its save slots.
public partial class District {
    bool impactCheck;
    void CheckImpact(){
        if(flingFrame!=0){FlingFrames();return;}
        if(actorImpactFrame!=0){ActorImpactFrames();return;}
        if(impactProofStage!=0){ImpactFrames();return;}
        var road=FindAuthoredLamp(new(5.65f,10.04f));
        var pavement=FindAuthoredLamp(new(-18.53f,32.19f));
        Expect(road is {road:true}&&pavement is {road:false}&&lampsByBase.Count>50,
            "authored road and pavement lamps share the destructible registry");
        if(road!=null)CheckLampPatch(road);
        var fixture=new GameObject("Impact fixture");
        var d=fixture.AddComponent<District>();d.enabled=false;
        d.ImpactFixtures();
        failures+=d.failures;
        Destroy(fixture);
        if(failures==0&&impactProof&&road!=null){StartImpactFrames(road);return;}
        if(failures==0&&impactActorProof){StartActorImpactFrames();return;}
        if(failures==0&&impactFlingProof){StartFlingFrames();return;}
        FinishImpactCheck();
    }
    void FinishImpactCheck(){
        impactCheck=false;enabled=false;
        if(failures==0)Debug.Log("ROUTE PASS – impact");
        else Debug.LogError($"IMPACT FAIL {failures}");
        Application.Quit(failures==0?0:2);
    }

    StreetLamp FindAuthoredLamp(V position){
        foreach(var l in lampsByBase.Values)if((l.p-position).sqrMagnitude<.0004f)return l;
        return null;
    }
    void CheckLampPatch(StreetLamp l){
        if(l.patch==null){Expect(false,"lamp has a patch in both street atlases");return;}
        var p=l.patch;var before=(Color32[])p.values.Clone();var dirs=(Color32[])p.dirs.Clone();
        l.broken=true;p.Repaint();
        bool dimmer=false,correct=true,fixedLight=false;
        for(int i=0;i<before.Length;i++){
            dimmer|=p.values[i].g<before[i].g;
            fixedLight|=p.values[i].g>0;
            correct&=p.values[i].r==before[i].r&&p.values[i].b==before[i].b&&p.values[i].a==before[i].a&&p.dirs[i].a==dirs[i].a;
        }
        Expect(dimmer&&correct&&fixedLight,"extinguishing lamp removes its field, keeping other emitters and terrain");
        l.broken=false;p.Repaint();
        for(int i=0;i<before.Length;i++)correct&=before[i].Equals(p.values[i])&&dirs[i].Equals(p.dirs[i]);
        Expect(correct,"restoring lamp yields byte-identical complete atlas pixels");
    }

    void ImpactFixtures(){
        alarmAt=100;
        var r=new Ride{label="zkušební",style=5,h=compact,yaw=0};
        ride=r;rides.Add(r);driving=true;
        var l=MakeLamp(V.zero,false);
        V start=V.down*(CarShape(r).half+l.baseRadius+.016f);
        r.p=start;
        AdvanceRide(r,V.up*2.35f,0);
        Expect(collisions==1&&!l.broken&&r.health<100&&walls.Contains(l.upright),
            "parking tap bruises the bumper without toppling the mast");
        float hp=r.health;
        for(int i=0;i<100;i++){clock+=Step;AdvanceRide(r,V.up*2.35f,0);}
        Expect(collisions==1&&!l.broken&&r.health==hp,"sustained lamp contact cannot accumulate damage");
        for(int i=0;i<9;i++){clock+=Step;AdvanceRide(r,V.down*4f,0);}
        for(int i=0;i<15&&!l.broken;i++){clock+=Step;AdvanceRide(r,V.up*10.4f,0);}
        Expect(collisions==2&&l.broken&&!roundBases.Contains(l.upright)&&!walls.Contains(l.upright)&&r.health<hp,
            "separate solid approach breaks the lamp and retires the upright collider");
        Expect(brokenLamps.Count==1&&dirtyLampLight.Contains(l)&&dirtyLampChunks.Count==1,
            "single event invalidates only one lamp and one geometry cell");
        // Both normal and mirrored angles should use the visible shaft, not
        // the octagon corners or its old upright cylinder.
        clock+=1.02f;
        PoseLamp(l);
        V shaft=l.shaft.p;
        Expect(l.settled&&l.shaft.half>1.3f&&Solid(shaft,.12f)&&
            !Solid(shaft+Right(l.fall)*.55f,.15f),"fallen shaft follows the flattened model, not an oversized wall");
        for(int i=0;i<20;i++){clock+=Step;AdvanceRide(r,V.zero,0);}
        Expect(collisions==2&&brokenLamps.Count==1,"stationary debris does not emit a second impact");
        ResetStreetLamps();
        Expect(!l.broken&&brokenLamps.Count==0&&roundBases.Contains(l.upright)&&walls.FindAll(w=>w==l.upright).Count==1&&
            Solid(l.p,.10f)&&!Solid(shaft,.10f),"restart restores one upright collar and removes the fallen collider");
        ResetStreetLamps();
        Expect(walls.FindAll(w=>w==l.upright).Count==1,"double reset never duplicates a lamp foot");

        // Shared trolley supports have their own simple post and no lamp owner.
        var supported=new V(24,-6);
        RoundBase(supported,.122f);RoadLamp(supported,V.right,2.9f,true);
        Expect(FindAuthoredLamp(supported)==null&&Solid(supported,.12f),"shared trolley support is not destructible");
        var city=MakeLamp(new(25,-15),true);
        r.health=100;
        r.p=city.p+V.down*(CarShape(r).half+city.baseRadius+.015f);clock+=.4f;
        AdvanceRide(r,V.up*5.9f,0);
        Expect(!city.broken,"heavier road fixture resists a smaller hit");
        r.p=city.p+V.down*(CarShape(r).half+city.baseRadius+.015f);ReleaseRideContacts(r);
        AdvanceRide(r,V.up*10f,0);clock+=1.1f;
        PoseLamp(city);
        Expect(city.broken&&city.head.width>0&&city.branch.width>0&&l!=city,
            "fallen road fixture has a low shaft, arm and separate head");

        ResetStreetLamps();walls.Clear();roundBases.Clear();
        var other=new Ride{label="parked",style=2,h=estate,yaw=90,p=new(12,-5)};
        rides.Add(other);
        r.p=other.p-V.up*(CarShape(r).half+CarShape(other).width+.02f);
        int last=collisions;hp=r.health;r.health=100;
        AdvanceRide(r,V.up*8.6f,0);
        float otherHp=other.health;
        Expect(collisions==last+1&&r.health<100&&otherHp<100&&otherHp>r.health,"actual car contact affects both bodies once");
        for(int i=0;i<90;i++){clock+=Step;AdvanceRide(r,V.up*8.6f,0);}
        Expect(other.health==otherHp&&collisions==last+1,"both vehicles deduplicate sustained shared contact");
        rides.Remove(other);
        // Distinct contact in the same quarter second must not disappear
        // behind the old per-ride time window. Moving into the real geometry
        // exercises Impact and its ordering, not a direct manual health edit.
        Block(18,-4,4,.28f);
        r.p=new(18,-4-CarShape(r).half-.16f);
        AdvanceRide(r,V.up*5.25f,0);r.vel=V.zero;
        Expect(collisions==last+2,"another real obstacle is a new hit despite the short time gap");
        WalkerImpactFixtures(r);
    }

    void WalkerImpactFixtures(Ride r){
        var a=new Agent{person=true,route=new V[]{new(-6,0),new(6,0)},length=12,travel=6,rate=1.2f};
        a.Place();crowd.Add(a);
        float start=-CarShape(r).half-PedestrianBody(a,a.p).Radius(V.down)-.013f;
        int count=collisions;float health=r.health;
        r.p=new(CarShape(r).width+.58f,start);
        for(int i=0;i<8;i++){clock+=Step;AdvanceRide(r,V.up*10.4f,0);}
        Expect(a.bump==null&&a.detour==V.zero&&r.health==health&&collisions==count,
            "a close pass without hull contact gives no hit or forced reaction");

        r.p=new(0,start);
        AdvanceRide(r,V.up*3.25f,0);
        Expect(a.bump is {down:false}&&a.detour!=V.zero&&r.health==health&&collisions==count,
            "a light bumper contact brakes the car and stumbles the walker, no scoring");
        ReleaseRideContacts(r);
        a.bump=null;a.detour=V.zero;a.waitUntil=clock;a.Place();
        r.p=new(0,start);
        AdvanceRide(r,V.up*10.15f,0);
        var reaction=a.bump;
        Expect(reaction is {down:true}&&r.vel.sqrMagnitude<.02f&&r.health==health,
            "a stronger genuine contact briefly knocks down only the ambient walker");
        if(reaction!=null){
            for(int i=0;i<7;i++)AdvanceRide(r,V.up*10.15f,0);
            Expect(a.bump==reaction,"held contact cannot restart bump motion");
            bool overlap=false;float tilt=0,lift=0,slide=0,largestStep=0;
            V initial=a.p;
            for(int i=0;i<54;i++){
                V last=a.p;
                clock+=Step;StepWalkerImpact(a);
                overlap|=CarShape(r).Meets(PedestrianBody(a,a.p),out _);
                tilt=Max(tilt,reaction.lean);lift=Max(lift,reaction.lift);
                float travelled=D(last,a.p);
                if(clock-reaction.began>.34f&&reaction.lift<.01f)slide+=travelled;
                largestStep=Max(largestStep,travelled);
            }
            Expect(D(initial,a.p)>.56f&&D(initial,a.p)<=1.271f&&largestStep<=.059f&&tilt>.72f&&!overlap&&collisions==count,
                "bounded safe displacement has weight, no overlap, no hit tally");
            Expect(lift>.26f&&lift<=.361f&&reaction.lift<.001f&&slide>.05f,
                "hard reaction has a short lifted silhouette followed by a grounded slide");
        }
        r.p=new(-15,-6);r.vel=V.zero;
        for(int i=0;i<270;i++)Sim(default);
        Expect(a.bump==null&&a.detour==V.zero&&D(a.p,a.At(a.travel))<.015f&&a.travel>6.05f,
            "walker gets up and continues original path without a respawn");
        // Tight wall envelope makes the larger pose unsafe. It falls back to
        // a short upright stagger instead of being clipped through scenery.
        a.travel=6;a.Place();a.bump=null;a.detour=V.zero;
        Block(.67f,.54f,.19f,1.1f);Block(-.67f,.54f,.19f,1.1f);Block(0,.69f,1.6f,.18f);
        r.p=new(0,start);
        AdvanceRide(r,V.up*9.2f,0);
        Expect(a.bump is {down:false},"walls turn off the unsafe knockdown, not the collision");
        ResetWalkerImpacts();
        Expect(a.bump==null&&collisions==count,"a delivery reset drops transient reactions without scoring");

        // A new obstruction during the shove cannot be bypassed by the
        // visual lift, even if the original landing spot was clear.
        walls.Clear();a.travel=6;a.Place();a.detour=V.zero;
        r.p=new(0,start);ReleaseRideContacts(r);
        AdvanceRide(r,V.up*10.15f,0);
        if(a.bump is {down:true} fresh){
            V middle=a.p+fresh.toward*.70f;
            bool vertical=Abs(fresh.toward.x)>.7f;
            Block(middle.x,middle.y,vertical?.10f:2.6f,vertical?2.6f:.10f);
            var barrier=walls[^1];
            float farthest=0;
            bool crossed=false;
            for(int i=0;i<84;i++){
                clock+=Step;StepWalkerImpact(a);
                farthest=Max(farthest,V.Dot(a.p-fresh.from,fresh.toward));
                crossed|=PedestrianBody(a,a.p).Meets(barrier,out _);
            }
            Expect(farthest<.66f&&!crossed&&collisions==count,
                "visible lift never crosses a newly blocked strip or changes score");
        }else Expect(false,"new-obstruction check got a real strong reaction before adding the barrier");
    }

    StreetLamp MakeLamp(V p,bool road){
        if(road)RoadLamp(p,V.right);
        else Lamp(p.x,p.y);
        return FindAuthoredLamp(p);
    }
}
