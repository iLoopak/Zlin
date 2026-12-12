using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    // Keep poles in the shared street registry (also used by route checks), but
    // collide with the circular foot of the post, never with the light or sign.
    readonly HashSet<Rect> roundBases=new();
    void RoundBase(V p,float radius){
        Block(p.x,p.y,2*radius,2*radius);
        roundBases.Add(walls[^1]);
    }

    // Convex body envelope, with optional clipped noses and tails. A cut
    // of 0.59 r is tangent to the central angle of Fleet's rounded loft.
    // Box, vehicle, walking-disc and parcel tests share the same outline.
    readonly struct Footprint {
        public readonly V p,d,side,extent;
        public readonly float half,width,nose,tail;
        public Footprint(V p,V d,float half,float width,float nose=0,float tail=0){
            this.p=p;this.d=d.sqrMagnitude>.8f?d:V.up;side=Right(this.d);
            this.half=half;this.width=width;this.nose=nose;this.tail=tail;
            extent=new(Abs(this.d.x)*half+Abs(this.d.y)*width,Abs(this.d.y)*half+Abs(this.d.x)*width);
        }
        public float Radius(V axis){
            float along=V.Dot(d,axis),across=Abs(V.Dot(side,axis));
            return half*Abs(along)+width*across-(along>=0?nose:tail)*Min(Abs(along),across);
        }
        public bool Near(V point,float margin)=>Abs(p.x-point.x)<extent.x+margin&&Abs(p.y-point.y)<extent.y+margin;
        public bool Near(Rect b)=>p.x+extent.x>b.xMin&&p.x-extent.x<b.xMax&&p.y+extent.y>b.yMin&&p.y-extent.y<b.yMax;
        public Rect Bounds=>new(p.x-extent.x,p.y-extent.y,2*extent.x,2*extent.y);
        V Vertex(int i)=>i switch{
            0=>new(width-nose,half),1=>new(width,half-nose),2=>new(width,-half+tail),3=>new(width-tail,-half),
            4=>new(-width+tail,-half),5=>new(-width,-half+tail),6=>new(-width,half-nose),_=>new(-width+nose,half)
        };
        public V Corner(int i){V q=Vertex(i);return p+side*q.x+d*q.y;}
        bool Axis(V delta,V axis,float bPlus,float bMinus,ref float depth,ref V n){
            float offset=V.Dot(delta,axis);
            float intoMinus=offset+Radius(axis)+bMinus,intoPlus=-offset+Radius(-axis)+bPlus;
            if(intoMinus<=0||intoPlus<=0)return false;
            float penetration=Min(intoMinus,intoPlus);
            if(penetration<depth){depth=penetration;n=intoPlus<=intoMinus?axis:-axis;}
            return true;
        }
        bool Axis(V delta,V axis,Footprint b,ref float depth,ref V n)
            =>Axis(delta,axis,b.Radius(axis),b.Radius(-axis),ref depth,ref n);
        public bool Meets(Footprint b,out V n){
            n=V.zero;
            V v=p-b.p;
            if(Abs(v.x)>=extent.x+b.extent.x||Abs(v.y)>=extent.y+b.extent.y)return false;
            float depth=float.MaxValue;
            if(!Axis(v,d,b,ref depth,ref n)||!Axis(v,side,b,ref depth,ref n)||
               !Axis(v,b.d,b,ref depth,ref n)||!Axis(v,b.side,b,ref depth,ref n))return false;
            const float sqrtHalf=.70710678118f;
            return ((nose==0&&tail==0)||Axis(v,(d+side)*sqrtHalf,b,ref depth,ref n)&&Axis(v,(d-side)*sqrtHalf,b,ref depth,ref n))
                && ((b.nose==0&&b.tail==0)||Axis(v,(b.d+b.side)*sqrtHalf,b,ref depth,ref n)&&Axis(v,(b.d-b.side)*sqrtHalf,b,ref depth,ref n));
        }
        public bool Meets(Rect b,out V n)=>Meets(new Footprint(b.center,V.up,b.height*.5f,b.width*.5f),out n);
        public bool Meets(V center,float radius,out V n){
            n=V.zero;
            if(!Near(center,radius))return false;
            V v=center-p;
            float z=V.Dot(v,d),x=V.Dot(v,side);
            V q=new(Abs(x),Abs(z)),cap=new(Min(q.x,width),Min(q.y,half));
            float cut=z>=0?nose:tail;
            float diagonal=half+width-cut;
            if(cap.x+cap.y>diagonal){
                // Closest point of the diagonal segment, not a circle grown
                // around the broad box. A real diagonal gap stays open.
                float across=Clamp((q.x-q.y+diagonal)*.5f,width-cut,width);
                cap=new(across,diagonal-across);
            }
            V gap=cap-q;
            if(gap.sqrMagnitude>=radius*radius)return false;
            if(gap.sqrMagnitude>1e-10f){
                n=(gap.x*Sign(x)*side+gap.y*Sign(z)*d).normalized;
            }else{
                float along=half-q.y,lateral=width-q.x,bevel=(diagonal-q.x-q.y)*.70710678f;
                n=cut>0&&bevel<Min(along,lateral)?-(Sign(z)*d+Sign(x)*side)*.70710678f
                    :along<lateral?-Sign(z)*d:-Sign(x)*side;
            }
            return true;
        }
        public V Nearest(V point){
            V offset=point-p;
            float x=V.Dot(offset,side),z=V.Dot(offset,d);
            V q=new(Abs(x),Abs(z)),cap=new(Min(q.x,width),Min(q.y,half));
            float cut=z>=0?nose:tail,diagonal=half+width-cut;
            if(cap.x+cap.y>diagonal){
                float across=Clamp((q.x-q.y+diagonal)*.5f,width-cut,width);
                cap=new(across,diagonal-across);
            }
            return p+Sign(x)*cap.x*side+Sign(z)*cap.y*d;
        }
        bool AxisEdge(V delta,V unit,V edge,ref float depth,ref V n){
            float r=.5f*Abs(V.Dot(edge,unit));
            return Axis(delta,unit,r,r,ref depth,ref n);
        }
        // Test actual edges of a concave parcel; convexifying its outline
        // would close alleys, shop thresholds and the public vestibules.
        public bool Meets(V[] ring,out V n){
            V a=ring[^1];n=V.zero;
            bool inside=false;
            foreach(V b in ring){
                V edge=b-a;
                if((a.y>p.y)!=(b.y>p.y)&&p.x<a.x+edge.x*(p.y-a.y)/edge.y)inside=!inside;
                if(Min(a.x,b.x)<p.x+extent.x&&Max(a.x,b.x)>p.x-extent.x
                   &&Min(a.y,b.y)<p.y+extent.y&&Max(a.y,b.y)>p.y-extent.y&&edge.sqrMagnitude>1e-8f){
                    V delta=p-(a+b)*.5f,normal=Right(edge).normalized;
                    float depth=float.MaxValue;
                    if(AxisEdge(delta,normal,edge,ref depth,ref n)&&AxisEdge(delta,d,edge,ref depth,ref n)&&
                       AxisEdge(delta,side,edge,ref depth,ref n)&&((nose==0&&tail==0)||
                       AxisEdge(delta,(d+side)*.70710678f,edge,ref depth,ref n)&&AxisEdge(delta,(d-side)*.70710678f,edge,ref depth,ref n)))return true;
                }
                a=b;
            }
            n=V.zero;
            return inside;
        }
    }

    readonly struct Contact {
        public readonly int kind;
        public readonly V normal;
        public readonly Agent agent;
        readonly Ride body;
        readonly int feature;
        public Contact(int kind,V normal,Agent agent=null,Ride body=null,int feature=0){
            this.kind=kind;this.normal=normal;this.agent=agent;this.body=body;this.feature=feature;
        }
        public bool SameFace(Contact b)=>kind==b.kind&&agent==b.agent&&body==b.body&&feature==b.feature&&
            (agent!=null||body!=null||feature!=0||V.Dot(normal,b.normal)>.7f);
    }

    readonly Dictionary<Rect,Ride> parkedBodies=new();
    static Footprint BodyShape(int style,V p,V direction,float margin=0){
        var b=profiles[style];
        // Mid-body loft and bumper width, not the roof, livery, shadow, mirrors,
        // door swing or the front of a different vehicle type.
        return new(p,direction,b.l+.056f+margin,b.w+.06f+margin,b.corner*.59f,b.corner*.59f);
    }
    static Footprint CarShape(Ride r)=>BodyShape(r.style,r.p,F(r.yaw));
    static Footprint TrafficShape(Agent a)=>a.trafficStyle<0?new Footprint(a.p,a.d,a.half,a.width):BodyShape(a.trafficStyle,a.p,a.d);
    static V OnPlan(Vector3 v)=>new(v.x,v.z);
    static Footprint BusModule(V p,Vector3 direction,float a,float z,float nose,float tail){
        var projected=OnPlan(direction);
        return new(p+projected*((a+z)*.5f),projected.normalized,(z-a)*.5f*projected.magnitude,1.34f,nose,tail);
    }
    static int TrafficModules(Agent a,out Footprint first,out Footprint second){
        second=default;
        if(!a.bus){first=TrafficShape(a);return 1;}
        BusAxes(a.p,a,a.articulated,out var forward,out var hinge,out var rear);
        // Bumpers / wheel hubs are solid at body height; roof collector poles
        // and the high mirrors do not turn a 2.68 m bus into a 3.3 m blocker.
        if(!a.articulated){first=BusModule(a.p,forward,-6.14f,6.11f,.14f,.155f);return 1;}
        first=BusModule(a.p,forward,BusFrontBack-.015f,BusFrontZ+.11f,.14f,.065f);
        second=BusModule(OnPlan(hinge),rear,BusRearA-.14f,.405f,.115f,.155f);
        return 2;
    }
    static bool NearTraffic(V p,Agent a,float margin){
        float reach=a.half+a.width+margin+(a.articulated?1.5f:.22f);
        return Abs(p.x-a.p.x)<reach&&Abs(p.y-a.p.y)<reach;
    }
    static bool HitsTraffic(V p,float r,Agent a){
        if(!NearTraffic(p,a,r))return false;
        int n=TrafficModules(a,out var front,out var rear);
        return front.Meets(p,r,out _)||n==2&&rear.Meets(p,r,out _);
    }
    static bool MeetsTraffic(Footprint box,Agent a,out V normal){
        normal=V.zero;
        if(!box.Near(a.p,a.half+a.width+(a.articulated?1.5f:.22f)))return false;
        int n=TrafficModules(a,out var front,out var rear);
        return box.Meets(front,out normal)||n==2&&box.Meets(rear,out normal);
    }
    bool BusYieldToHero(Agent bus){
        // Keep the existing queue rule for other traffic. For the player,
        // test a bounded sweep of the real two bodies rather than three
        // inflated circles ahead of the stop. A standing person outside
        // the swept envelope must not halt the entire lane.
        float speed=Clamp(Abs(bus.rate),2.6f,8.5f);
        float horizon=Min(2.9f,.56f+speed*.33f);
        if(!NearTraffic(foot,bus,horizon+2.9f)||!ApproachesHero(foot))return false;
        int n=CeilToInt(horizon/ContactStep);
        float before=bus.travel,sign=Sign(bus.rate);
        V start=bus.p,direction=bus.d;
        bool threat=false;
        for(int i=0;i<=n;i++){
            float delta=horizon*i/n;
            bus.travel=before+sign*delta;bus.Place();
            if(D(start,bus.p)>30)break; // off-map loop should not jump onto the player
            V q=foot+walkMotion*Min(.45f,delta/speed);
            int parts=TrafficModules(bus,out var front,out var rear);
            if(!front.Meets(q,.32f,out _)&&(parts!=2||!rear.Meets(q,.32f,out _)))continue;
            if(ApproachesHero(q)){threat=true;break;}
        }
        bus.travel=before;bus.p=start;bus.d=direction;
        return threat;
    }

    static Footprint PedestrianBody(Agent a,V p){
        // Chest/upper arms in People.cs, scaled with the actual cast; an
        // umbrella, lifted leading shoe or arm swing is not a two-metre wall.
        var f=a.walker;
        float scale=f==null?1:Max(.5f,f.scale),build=f==null?1:f.build;
        return new(p,a.d,.197f*scale,(.205f*build+.078f)*scale,.093f*scale,.093f*scale);
    }
    static float PersonRadius(Agent a)=>PedestrianBody(a,a.p).width+.01f;
    bool ApproachesHero(V p)=>!driving&&!below&&!TowerElevated&&!DepartmentRaised&&
        Abs(HeroFooting(foot)-Footing(p))<1.29f;
    static bool DriveLimit(V q)=>Outside(q,0)||(Slot(q)&&Mouth(q))||(Abs(q.x-204.5f)<3&&q.y>60&&q.y<76);

    Contact ContactAt(Ride self,V p,float heading,float margin=0)=>
        ContactFor(self,BodyShape(self.style,p,F(heading),margin));

    // Read-only footprint query. A null owner excludes no vehicle.
    Contact ContactFor(Ride self,Footprint box){
        V p=box.p;
        for(int i=0;i<8;i++){
            V point=box.Corner(i);
            if(DriveLimit(point))return new(1,(p-point).normalized);
        }
        if(box.Meets(cafeRoom,out V n))return new(6,n);
        for(int i=0;i<parcels.Count;i++)if(box.Near(ParcelBounds(i))&&box.Meets(parcels[i],out n))return new(1,n,feature:~i);
        foreach(var b in walls){
            if(!box.Near(b))continue;
            if(parkedBodies.TryGetValue(b,out var car)){
                if(car!=self&&!car.bay.taken&&box.Meets(CarShape(car),out n))return new(2,n,body:car);
            }else if(roundBases.Contains(b)?box.Meets(b.center,b.width*.5f,out n):box.Meets(b,out n))
                return new(parked.Contains(b)?2:1,n,feature:b.GetHashCode());
        }
        foreach(var a in crowd){
            if(a.person){
                if(box.Near(a.p,.36f)&&box.Meets(PedestrianBody(a,a.p),out n))return new(4,n,a);
            }else if(MeetsTraffic(box,a,out n))return new(3,n,a);
        }
        if(porterOn&&box.Meets(porterAt,.31f,out n))return new(4,n);
        foreach(var r in rides)if(self!=r&&box.Meets(CarShape(r),out n))return new(5,n,body:r);
        return default;
    }

    // Bound corner travel (including yaw) below the narrowest post diameter.
    // Refine only on impact. The reflected remainder takes the same safe path.
    const float ContactStep=.14f;
    Contact SweepRide(Ride r,V delta,float heading,out float used){
        V start=r.p;
        float turn=heading-r.yaw;
        int steps=Max(1,CeilToInt((delta.magnitude+(r.half+r.width)*Abs(turn)*Deg2Rad)/ContactStep));
        for(int i=1;i<=steps;i++){
            float t=(float)i/steps;
            var hit=ContactAt(r,start+delta*t,r.yaw+turn*t);
            if(hit.kind==0)continue;
            float lo=(i-1f)/steps,hi=t;
            for(int j=0;j<4;j++){
                float mid=(lo+hi)*.5f;
                var h=ContactAt(r,start+delta*mid,r.yaw+turn*mid);
                if(h.kind==0)lo=mid;
                else{hi=mid;hit=h;}
            }
            used=lo;r.p=start+delta*lo;r.yaw+=turn*lo;
            return hit;
        }
        used=1;r.p=start+delta;r.yaw=heading;return default;
    }

    Ride touchingRide;
    Contact touchingFace;
    void AdvanceRide(Ride r,V vel,float next){
        var hit=SweepRide(r,vel*Step,next,out float used);
        if(hit.kind==0){
            // No timer rearm: a held throttle or resting contact must not drain
            // health, stack attention or repeatedly trigger sound / camera jolts.
            if(touchingRide==r&&ContactAt(r,r.p,r.yaw,.12f).kind==0)touchingRide=null;
            r.vel=vel;
            return;
        }
        V n=hit.normal==V.zero?-vel.normalized:hit.normal;
        V other=hit.agent!=null?hit.agent.motion:V.zero;
        float impact=Max(0,-V.Dot(vel-other,n));
        if(hit.kind==4){
            // Brake rather than displacing or damaging a person. The courier
            // at the door stays put; ambient walkers make their own safe step.
            vel=(vel-Min(0,V.Dot(vel,n))*n)*.2f;
            if(hit.agent!=null&&impact>.7f)Evade(hit.agent,r);
        }else if(impact>0){
            V rel=vel-other;
            V tangent=rel+impact*n;
            vel=other+impact*r.h.restitution*n+tangent*Lerp(.94f,.55f,Clamp01(impact/9));
        }
        V at=r.p-n*CarShape(r).Radius(-n);
        ReportContact(at,n);
        if(SweepRide(r,vel*((1-used)*Step),r.yaw,out _).kind!=0)vel=V.zero;
        r.vel=vel;
        if(impact>.7f&&(touchingRide!=r||!touchingFace.SameFace(hit))){
            touchingRide=r;touchingFace=hit;
            Impact(r,impact,hit.kind,hit.agent,at);
        }
    }

    // The local projected shape guards the tail in turns. Street, covered
    // passage and elevated floors must not fight over the same X/Z keys.
    bool AgentClips(Agent a){
        if(a.person)return !WalkerFits(a,a.p,false);
        int n=TrafficModules(a,out var front,out var rear);
        return Clips(front,a)||n==2&&Clips(rear,a);
    }
    bool Clips(Footprint box,Agent a){
        if(box.Near(foot,.32f)&&ApproachesHero(a.p)&&box.Meets(foot,.32f,out _))return true;
        if(porterOn&&box.Meets(porterAt,.29f,out _))return true;
        foreach(var r in rides)if(box.Near(r.p,r.half+r.width)&&box.Meets(CarShape(r),out _))return true;
        foreach(var b in crowd)if(b!=a){
            if(b.person){
                if(box.Near(b.p,.36f)&&box.Meets(PedestrianBody(b,b.p),out _))return true;
            }else if(MeetsTraffic(box,b,out _))return true;
        }
        foreach(var r in streetCars)if(!r.bay.taken&&box.Near(r.p,r.width+r.half)&&box.Meets(CarShape(r),out _))return true;
        return false;
    }
    bool WalkerFits(Agent a,V p,bool sidestep){
        var body=PedestrianBody(a,p);
        if(ApproachesHero(p)&&body.Meets(foot,.32f,out _))return false;
        if(sidestep&&(Solid(p,PersonRadius(a))||Slot(p)&&Mouth(p)))return false;
        if(porterOn&&body.Meets(porterAt,.29f,out _))return false;
        foreach(var r in rides)if(body.Near(r.p,r.half+r.width)&&body.Meets(CarShape(r),out _))return false;
        foreach(var b in crowd)if(b!=a){
            if(b.person){
                if(body.Near(b.p,.36f)&&body.Meets(PedestrianBody(b,b.p),out _))return false;
            }else if(MeetsTraffic(body,b,out _))return false;
        }
        return true;
    }
    void AdvanceAgent(Agent a){
        float travel=a.rate*Pace(a)*Step;
        V start=a.p,dir0=a.d;float time0=a.travel;
        // A sharp bend can sweep a long trolleybus tail over a distance
        // quite a bit larger than the movement of the route sample.
        a.travel+=travel;a.Place();
        float turn=D(a.p,start)>30?0:Abs(V.SignedAngle(a.d,dir0))*Deg2Rad;
        a.travel=time0;a.p=start;a.d=dir0;
        int steps=Max(1,CeilToInt((Abs(travel)+(a.person?.32f:a.half+a.width)*turn)/ContactStep));
        for(int i=0;i<steps;i++){
            V prev=a.p,dir=a.d;float was=a.travel;
            a.travel+=travel/steps;a.Place();
            if(AgentClips(a)){
                a.travel=was;a.p=prev;a.d=dir;
                break;
            }
            if(linkTest)CheckCrossing(a,prev);
        }
        // A lane loops off-screen; wrapping is not a 500 m/s collision.
        if(D(a.p,start)<=Abs(travel)*2+.02f)a.motion=(a.p-start)/Step;
    }

    bool TryPedestrianStep(Agent a,V side,float clearance,float wait,bool vehicle=false){
        if(a.detour!=V.zero)return false;
        V home=a.At(a.travel);
        // Pick a real gap: first the side away from the passer, then the
        // other. Do not trap a walker against the planter for a lucky frame.
        for(int pick=0;pick<3;pick++){
            float offset=clearance*(pick==2?.59f:1)*(pick==1?-1:1);
            V q=home+side*offset;
            if(!WalkerFits(a,V.Lerp(a.p,q,.52f),true))continue;
            // Under a front bumper the intended spot must be clear, not
            // merely farther forward than the current pair.
            if(!WalkerFits(a,q,true))continue;
            a.detour=side*offset;a.waitUntil=clock+wait;a.yieldingCar=vehicle;return true;
        }
        return false;
    }
    void Evade(Agent a,Ride r){
        V side=Right(F(r.yaw));
        float x=V.Dot(a.p-r.p,side);
        TryPedestrianStep(a,side*Sign(x),Clamp(r.width+.54f-Abs(x),.46f,1.59f),1.32f,true);
    }
    bool StepAside(Agent a){
        if(a.detour==V.zero){
            if(driving){
                if(ride.vel.sqrMagnitude<2.25f||(a.p-car).sqrMagnitude>49||V.Dot(ride.vel,a.p-car)<=0)return false;
                var predicted=CarShape(ride);
                if(!predicted.Meets(a.p-ride.vel*.22f,PersonRadius(a)+.11f,out _))return false;
                Evade(a,ride);
            }else{
                if(!ApproachesHero(a.p))return false;
                V ahead=foot-a.p;
                if(ahead.sqrMagnitude>1.55f*1.55f || V.Dot(ahead,a.d)<-.15f) return false;
                V relative=velocity-a.d*Abs(a.rate);
                if(V.Dot(relative,ahead)>= -.16f || !PedestrianBody(a,a.p).Meets(foot+relative*.28f,.42f,out _))return false;
                V side=Right(a.d);
                TryPedestrianStep(a,-Sign(V.Dot(ahead,side))*side,.68f,.78f);
            }
            if(a.detour==V.zero)return false;
        }
        V home=a.At(a.travel);
        bool returning=clock>=a.waitUntil;
        if(returning&&a.yieldingCar&&driving&&(home-car).sqrMagnitude<25&&
            CarShape(ride).Meets(home+(-ride.vel*.16f),PersonRadius(a)+.12f,out _))returning=false;
        if(returning&&!a.yieldingCar&&ApproachesHero(home)&&(foot-home).sqrMagnitude<.78f*.78f)returning=false;
        V target=returning?home:home+a.detour;
        V next=V.MoveTowards(a.p,target,Step*(returning?1.55f:a.yieldingCar?2.9f:1.75f));
        V prev=a.p;
        var oldFacing=a.d;
        if((next-prev).sqrMagnitude>.000001f){
            a.d=F(MoveTowardsAngle(Angle(a.d),Angle(next-prev),Step*400));
            if(WalkerFits(a,next,true))a.p=next;
            else{
                a.d=oldFacing;
                if(WalkerFits(a,next,true))a.p=next;
            }
        }
        a.motion=(a.p-prev)/Step;
        a.moved=Lerp(a.moved,a.motion.magnitude,.12f);
        if(returning&&a.p==home){a.detour=V.zero;a.yieldingCar=false;a.Place();}
        return true;
    }
}
