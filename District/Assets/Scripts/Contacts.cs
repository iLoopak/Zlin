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

    // Oriented body in survey metres. half and width are the actual half-extents,
    // including the small bumper / wheel clearance defined beside each model.
    readonly struct Footprint {
        public readonly V p,d,side,extent;
        public readonly float half,width;
        public Footprint(V p,V d,float half,float width){
            this.p=p;this.d=d;side=Right(d);this.half=half;this.width=width;
            extent=new(Abs(d.x)*half+Abs(d.y)*width,Abs(d.y)*half+Abs(d.x)*width);
        }
        public float Radius(V axis)=>half*Abs(V.Dot(d,axis))+width*Abs(V.Dot(side,axis));
        public bool Near(V point,float margin)=>Abs(p.x-point.x)<extent.x+margin&&Abs(p.y-point.y)<extent.y+margin;
        public bool Near(Rect b)=>p.x+extent.x>b.xMin&&p.x-extent.x<b.xMax&&p.y+extent.y>b.yMin&&p.y-extent.y<b.yMax;

        // A separating axis rejects the pair. Otherwise keep the shallowest
        // penetration, pointing away from the contacted surface.
        static bool AxisTest(V delta,V axis,float reach,ref float depth,ref V n){
            float offset=V.Dot(delta,axis),overlap=reach-Abs(offset);
            if(overlap<=0)return false;
            if(overlap<depth){depth=overlap;n=offset<0?-axis:axis;}
            return true;
        }
        public bool Meets(Footprint b,out V n){
            n=V.zero;
            V v=p-b.p;
            if(Abs(v.x)>=extent.x+b.extent.x||Abs(v.y)>=extent.y+b.extent.y)return false;
            float depth=float.MaxValue;
            return AxisTest(v,d,half+b.Radius(d),ref depth,ref n)
                && AxisTest(v,side,width+b.Radius(side),ref depth,ref n)
                && AxisTest(v,b.d,b.half+Radius(b.d),ref depth,ref n)
                && AxisTest(v,b.side,b.width+Radius(b.side),ref depth,ref n);
        }
        public bool Meets(Rect b,out V n)=>Meets(new Footprint(b.center,V.up,b.height*.5f,b.width*.5f),out n);
        public bool Meets(V center,float radius,out V n){
            V v=p-center;
            float z=V.Dot(v,d),x=V.Dot(v,side);
            V gap=v-Clamp(z,-half,half)*d-Clamp(x,-width,width)*side;
            n=V.zero;
            if(gap.sqrMagnitude>=radius*radius)return false;
            n=gap.sqrMagnitude>1e-8f?gap.normalized:half-Abs(z)<width-Abs(x)?Sign(z)*d:Sign(x)*side;
            return true;
        }

        // Test the actual edges of a (possibly concave) parcel; convexifying
        // the whole outline would block alleys and the entrances to courtyards.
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
                    if(AxisTest(delta,normal,Radius(normal),ref depth,ref n)
                       &&AxisTest(delta,d,half+.5f*Abs(V.Dot(edge,d)),ref depth,ref n)
                       &&AxisTest(delta,side,width+.5f*Abs(V.Dot(edge,side)),ref depth,ref n))return true;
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
        public Contact(int kind,V normal,Agent agent=null){this.kind=kind;this.normal=normal;this.agent=agent;}
        public bool SameFace(Contact b)=>kind==b.kind&&agent==b.agent&&V.Dot(normal,b.normal)>.7f;
    }

    static Footprint CarShape(Ride r)=>new(r.p,F(r.yaw),r.half,r.width);
    static Footprint TrafficShape(Agent a)=>new(a.p,a.d,a.half,a.width);
    static bool DriveLimit(V q)=>Outside(q,0)||(Slot(q)&&Mouth(q))||(Abs(q.x-204.5f)<3&&q.y>60&&q.y<76);

    Contact ContactAt(Ride self,V p,float heading,float margin=0)=>
        ContactFor(self,new Footprint(p,F(heading),self.half+margin,self.width+margin));

    // Read-only footprint query. A null owner excludes no vehicle.
    Contact ContactFor(Ride self,Footprint box){
        V p=box.p;
        for(int i=0;i<4;i++){
            V corner=box.d*((i&1)==0?box.half:-box.half)+box.side*(i<2?box.width:-box.width);
            if(DriveLimit(p+corner))return new(1,-corner.normalized);
        }
        if(box.Meets(cafeRoom,out V n))return new(6,n);
        for(int i=0;i<parcels.Count;i++)if(box.Near(ParcelBounds(i))&&box.Meets(parcels[i],out n))return new(1,n);
        foreach(var b in walls){
            if(!box.Near(b))continue;
            if(roundBases.Contains(b)?box.Meets(b.center,b.width*.5f,out n):box.Meets(b,out n))
                return new(parked.Contains(b)?2:1,n);
        }
        foreach(var a in crowd){
            if(a.person){
                if(box.Near(a.p,.31f)&&box.Meets(a.p,.31f,out n))return new(4,n,a);
            }else if(box.Near(a.p,a.half+a.width)&&box.Meets(TrafficShape(a),out n))return new(3,n,a);
        }
        if(porterOn&&box.Meets(porterAt,.31f,out n))return new(4,n);
        foreach(var r in rides)if(self!=r&&box.Meets(CarShape(r),out n))return new(5,n);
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
        V at=r.p-n*CarShape(r).Radius(n);
        ReportContact(at,n);
        if(SweepRide(r,vel*((1-used)*Step),r.yaw,out _).kind!=0)vel=V.zero;
        r.vel=vel;
        if(impact>.7f&&(touchingRide!=r||!touchingFace.SameFace(hit))){
            touchingRide=r;touchingFace=hit;
            Impact(r,impact,hit.kind,hit.agent,at);
        }
    }

    // Look-ahead handles traffic etiquette. This second check guards the whole
    // footprint, including the tail swinging out in a turn and legs at its side.
    bool AgentClips(Agent a){
        if(a.person)return (!driving&&!below&&D(foot,a.p)<.63f)||HitsRide(a.p,.31f)||Occupied(a.p,.31f,a);
        var box=TrafficShape(a);
        if(!driving&&!below&&box.Meets(foot,.32f,out _))return true;
        if(porterOn&&box.Meets(porterAt,.31f,out _))return true;
        foreach(var r in rides)if(box.Near(r.p,r.half+r.width)&&box.Meets(CarShape(r),out _))return true;
        foreach(var b in crowd)if(b!=a){
            if(b.person){
                if(box.Near(b.p,.31f)&&box.Meets(b.p,.31f,out _))return true;
            }else if(box.Near(b.p,b.half+b.width)&&box.Meets(TrafficShape(b),out _))return true;
        }
        return false;
    }
    void AdvanceAgent(Agent a){
        float travel=a.rate*Pace(a)*Step;
        int steps=Max(1,CeilToInt(Abs(travel)/ContactStep));
        V start=a.p;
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

    void Evade(Agent a,Ride r){
        if(a.detour!=V.zero)return;
        V side=Right(F(r.yaw));
        float x=V.Dot(a.p-r.p,side);
        a.detour=side*Sign(x)*Max(.42f,r.width+.55f-Abs(x));
        a.waitUntil=clock+1.05f;
    }
    bool StepAside(Agent a){
        if(a.detour==V.zero){
            if(!driving||ride.vel.sqrMagnitude<2.25f||(a.p-car).sqrMagnitude>49||V.Dot(ride.vel,a.p-car)<=0)return false;
            var predicted=CarShape(ride);
            if(!predicted.Meets(a.p-ride.vel*.18f,.39f,out _))return false;
            Evade(a,ride);
        }
        // Freeze route progress during the detour. Return by walking, never by
        // teleporting to a waypoint or pushing through furniture or other people.
        V home=a.At(a.travel);
        bool returning=clock>=a.waitUntil;
        V target=returning?home:home+a.detour;
        V next=V.MoveTowards(a.p,target,Step*(returning?1.55f:2.9f));
        V prev=a.p;
        if(!Solid(next,.31f)&&!(Slot(next)&&Mouth(next))&&!HitsRide(next,.31f)
           &&!Occupied(next,.31f,a)&&(driving||below||D(foot,next)>=.63f))a.p=next;
        a.motion=(a.p-prev)/Step;
        a.moved=Lerp(a.moved,a.motion.magnitude,.12f);
        if(a.motion.sqrMagnitude>.001f)a.d=a.motion.normalized;
        if(returning&&a.p==home){a.detour=V.zero;a.Place();}
        return true;
    }
}
