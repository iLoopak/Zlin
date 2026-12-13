using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    sealed class StreetLamp {
        public V p,arm,fall;
        public float reach,baseRadius,started,drop,length,armScale,twist,poseAt=float.NaN;
        public Rect upright;
        public bool road,broken;
        public LampChunk chunk;
        public LampPatch patch;
        public Transform fallen;
        public Footprint shaft,branch,head;
        public Vector3 pivot;
        public Quaternion rotation;
        public bool settled;
        public V Head=>p+arm*reach;
        public float Height=>road?RoadHead:4.96f;
    }
    sealed class LampChunk {
        public readonly List<StreetLamp> lights=new();
        public Transform bodies,halos;
    }
    readonly Dictionary<Rect,StreetLamp> lampsByBase=new();
    readonly Dictionary<Vector2Int,LampChunk> lampChunks=new();
    readonly List<StreetLamp> brokenLamps=new();
    readonly HashSet<LampChunk> dirtyLampChunks=new();
    readonly HashSet<StreetLamp> dirtyLampLight=new();

    void RegisterLamp(V p,bool road,V arm,float reach){
        float collar=PostRadius(road)*1.65f;
        RoundBase(p,collar);
        var upright=walls[^1];
        // Some authored light lists meet exactly at a survey boundary.
        // Do not let a duplicate visual survive the original's collapse.
        if(lampsByBase.ContainsKey(upright)){walls.RemoveAt(walls.Count-1);return;}
        var key=new Vector2Int(FloorToInt(p.x/48),FloorToInt(p.y/48));
        if(!lampChunks.TryGetValue(key,out var cell))lampChunks[key]=cell=new();
        var lamp=new StreetLamp{p=upright.center,arm=arm,reach=reach,road=road,upright=upright,baseRadius=collar,chunk=cell};
        lampsByBase.Add(upright,lamp);cell.lights.Add(lamp);
        Dab(lamp.Head,LampReach(road),1,LampIntensity(road),lamp);
    }
    static void LampModel(Forms forms,StreetLamp lamp,V p,float reach,bool lit){
        if(lamp.road)RoadLampModel(forms,p,lamp.arm,reach,false,lit);
        else PedLampModel(forms,p,lit);
    }
    static void RetireStreetProp(Transform model){
        if(!model)return;
        model.gameObject.SetActive(false);
        var filter=model.GetComponent<MeshFilter>();
        if(filter&&filter.sharedMesh)Destroy(filter.sharedMesh);
        Destroy(model.gameObject);
    }
    void BuildLampChunk(LampChunk cell){
        var model=new Forms();var halos=new Forms();bool present=false;
        foreach(var l in cell.lights)if(!l.broken){
            LampModel(model,l,l.p,l.reach,true);LampHalo(halos,l.Head,l.road);present=true;
        }
        RetireStreetProp(cell.bodies);RetireStreetProp(cell.halos);
        if(!present){cell.bodies=cell.halos=null;return;}
        model.Drape(Grade);halos.Drape(Grade);
        cell.bodies=model.Finish("Lampy • ulice");
        cell.halos=halos.Finish("Lampy • světelný opar",null,true);
    }
    void FinishLampChunks(){foreach(var cell in lampChunks.Values)BuildLampChunk(cell);}

    // Prefer a clear sweep away from the contact. If the street is very
    // tight, the detached mast folds shorter instead of crossing a facade
    // or a bystander. No unrestricted rigidbody or lasting impulse chain.
    void FindLampFall(StreetLamp lamp,V away){
        if(away.sqrMagnitude<.8f)away=V.up;
        float best=-1;
        V bestD=away;
        float len=.24f,twist=0,armLength=.22f;
        foreach(float turn in lampFallTurns){
            V d=Turn(away,turn*Deg2Rad);
            float max=lamp.Height;
            for(float q=.38f;q<lamp.Height+.24f;q+=.32f){
                V p=lamp.p+d*q;
                if(Solid(p,.20f)||HitsRide(p,.21f)||Occupied(p,.22f)){
                    max=Max(.32f,q-.38f);break;
                }
            }
            float shortened=Clamp(max/lamp.Height,.085f,1);
            V head=lamp.p+d*lamp.Height*shortened;
            V side=Right(d);
            float localArm=1;
            if(lamp.road){
                float Clearance(V facing){
                    for(float q=.35f;q<lamp.reach+.66f;q+=.32f)
                        if(Solid(head+facing*q,.26f)||HitsRide(head+facing*q,.26f)||Occupied(head+facing*q,.24f))
                            return Clamp((q-.50f)/lamp.reach,.19f,1);
                    return 1;
                }
                float a=Clearance(side),b=Clearance(-side);
                if(b>a||a==b&&V.Dot(lamp.arm,side)<0){side=-side;localArm=b;}else localArm=a;
            }
            float merit=shortened+(lamp.road?localArm*.16f:0)-Abs(turn)*.0015f;
            if(merit<=best)continue;
            best=merit;bestD=d;len=shortened;armLength=localArm;
            twist=lamp.road?DeltaAngle(Angle(lamp.arm),Angle(side)):0;
            if(turn==0&&len>=1&&armLength>=1)break;
        }
        lamp.fall=bestD;lamp.length=len;lamp.armScale=armLength;lamp.twist=twist;
        V end=lamp.p+bestD*(lamp.Height*len);
        float slope=Atan2(Grade(end.x,end.y)-Grade(lamp.p.x,lamp.p.y),lamp.Height*len)*Rad2Deg;
        lamp.drop=88-Clamp(slope,-26,26);
    }
    static readonly float[] lampFallTurns={0,-27,27,-54,54,-83,83,-121,121,180};
    void ToppleLamp(ResolvedContact hit){
        var lamp=hit.face.lamp;
        if(lamp.broken||hit.closing<(lamp.road?7.25f:5.25f))return;
        lamp.broken=true;lamp.started=clock;lamp.poseAt=float.NaN;lamp.settled=false;
        walls.Remove(lamp.upright);roundBases.Remove(lamp.upright);
        FindLampFall(lamp,-hit.normal);
        brokenLamps.Add(lamp);dirtyLampChunks.Add(lamp.chunk);dirtyLampLight.Add(lamp);
        Note($"LAMP down at {lamp.p} direction {lamp.fall} length {lamp.length:F2}");
    }

    static Footprint PoleSegment(V a,V b,float radius){
        V delta=b-a;
        return new((a+b)*.5f,delta.sqrMagnitude>1e-8f?delta.normalized:V.up,delta.magnitude*.5f+radius,radius);
    }
    // Project the same rendered mast and head to ground, retaining only their
    // low portion. Upright light heads and high swan neck are still passable.
    void PoseLamp(StreetLamp lamp){
        if(lamp.poseAt==clock||lamp.settled)return;
        lamp.poseAt=clock;
        float t=Clamp01((clock-lamp.started)/.92f);
        float arc=lamp.drop*t*t*(3-2*t)+Sin(Ramp(.63f,1,t)*PI*2)*(1-t)*7;
        float scale=Lerp(1,lamp.length,Ramp(.1f,.77f,t));
        var rot=Quaternion.AngleAxis(arc,P(Right(lamp.fall)))*Quaternion.AngleAxis(lamp.twist*Ramp(.06f,.91f,t),Vector3.up);
        var origin=P(lamp.p,Grade(lamp.p.x,lamp.p.y)+Lerp(0,lamp.road?.26f:.30f,Ramp(.28f,.84f,t)));
        lamp.pivot=origin;lamp.rotation=rot;
        Vector3 Project(V x,float y)=>origin+rot*P(x,y*scale);
        float HeightAbove(Vector3 v)=>v.y-Grade(v.x,v.z);
        Footprint Segment(V a,float ya,V b,float yb,float r){
            var x=Project(a,ya);var y=Project(b,yb);
            float hx=HeightAbove(x),hy=HeightAbove(y);
            const float floor=.98f;
            if(hx>floor&&hy>floor)return default;
            if(hx>floor)x=Vector3.Lerp(x,y,(hx-floor)/(hx-hy));
            if(hy>floor)y=Vector3.Lerp(y,x,(hy-floor)/(hy-Min(hx,floor)));
            return PoleSegment(OnPlan(x),OnPlan(y),r);
        }
        float top=lamp.road?6.99f:4.32f;
        lamp.shaft=Segment(V.zero,.1f,V.zero,top,PostRadius(lamp.road)*1.14f);
        V arm=lamp.arm*lamp.reach*lamp.armScale;
        lamp.branch=lamp.road?Segment(V.zero,top,arm,RoadHead,.079f):default;
        lamp.head=lamp.road?Segment(arm-lamp.arm*.5f,7.83f,arm+lamp.arm*.5f,7.94f,.205f):
            Segment(V.zero,4.38f,V.zero,4.95f,.269f);
        if(lamp.fallen){
            lamp.fallen.SetPositionAndRotation(origin,rot);
            lamp.fallen.localScale=new(1,scale,1);
        }
        lamp.settled=t>=1;
    }
    bool LampMeets(StreetLamp lamp,Footprint box,out V n){
        n=V.zero;
        if(!box.Near(lamp.p,lamp.Height+lamp.reach+.75f))return false;
        PoseLamp(lamp);
        return (lamp.shaft.width>0&&box.Meets(lamp.shaft,out n))||
            (lamp.branch.width>0&&box.Meets(lamp.branch,out n))||
            (lamp.head.width>0&&box.Meets(lamp.head,out n));
    }
    static V LampNearest(StreetLamp lamp,V point){
        V nearest=lamp.p;float d=float.MaxValue;
        void Check(Footprint shape){
            if(shape.width==0)return;
            V q=shape.Nearest(point);float gap=(q-point).sqrMagnitude;
            if(gap<d){nearest=q;d=gap;}
        }
        Check(lamp.shaft);Check(lamp.branch);Check(lamp.head);
        return nearest;
    }
    bool HitsFallenLamp(Footprint box,out StreetLamp lamp,out V normal){
        foreach(var l in brokenLamps)if(LampMeets(l,box,out normal)){lamp=l;return true;}
        lamp=null;normal=V.zero;return false;
    }
    bool HitsFallenLamp(V p,float r){
        foreach(var l in brokenLamps){
            float reach=l.Height+l.reach+r+.65f;
            if(Abs(p.x-l.p.x)>reach||Abs(p.y-l.p.y)>reach)continue;
            PoseLamp(l);
            if(l.shaft.width>0&&l.shaft.Meets(p,r,out _)||l.branch.width>0&&l.branch.Meets(p,r,out _)||
               l.head.width>0&&l.head.Meets(p,r,out _))return true;
        }
        return false;
    }
    void DrawFallenLamps(){
        if(dirtyLampChunks.Count>0){
            foreach(var chunk in dirtyLampChunks)BuildLampChunk(chunk);
            dirtyLampChunks.Clear();
        }
        FlushLampLight();
        foreach(var l in brokenLamps){
            if(l.fallen&&l.settled)continue;
            if(!l.fallen){
                var b=new Forms();
                LampModel(b,l,V.zero,l.reach*l.armScale,false);
                l.fallen=b.Finish("Spadlá lampa",null,false,true);l.poseAt=float.NaN;l.settled=false;
            }
            PoseLamp(l);
            // Simulation may have cached the pose earlier in this frame.
            l.fallen.SetPositionAndRotation(l.pivot,l.rotation);
            float t=Clamp01((clock-l.started)/.92f);
            l.fallen.localScale=new(1,Lerp(1,l.length,Ramp(.1f,.77f,t)),1);
        }
    }
    void ResetStreetLamps(){
        impactTouches.Clear();
        foreach(var l in brokenLamps){
            l.broken=l.settled=false;l.poseAt=float.NaN;l.shaft=l.branch=l.head=default;
            walls.Add(l.upright);roundBases.Add(l.upright);
            RetireStreetProp(l.fallen);l.fallen=null;
            dirtyLampChunks.Add(l.chunk);dirtyLampLight.Add(l);
        }
        brokenLamps.Clear();
    }
}
