using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    enum LooseKind { ParkBench, ShelterSeat, LitterBin, EdgeBin, EdgeCrate, EdgeCarton }
    enum LooseSite { Site, North, Centre, Slope, Backdrop, Ranni, Transit, Street, SlunecnaRunout, OkruzniVista, CentreEdge, Miru }
    // A profile describes the same little prop for art, collision, car wear
    // and motion. Hard structural objects never enter this registry.
    sealed class LooseProfile {
        public LooseKind kind;
        public string label;
        public float halfWidth=1,standingHalf=.305f,front=-.26f,back=.343f,sill=.007f,top=1.255f,bevel;
        public float tip=84,turn=68,minHit=5.1f,slide=.76f,slideMax=1.32f,settle=.69f;
        public float hitWeight=.56f,hitCap=6.6f,downWeight=.32f,downCap=3.8f,bounce=.15f,downBounce=.09f;
        public float shadeWidth=3.7f,shadeDepth=1.8f,shadeOpacity=.54f;
        public bool drape;
    }
    static readonly LooseProfile woodenBench=new(){kind=LooseKind.ParkBench,label="Lavička",drape=true};

    sealed class LooseProp {
        public LooseProfile profile;
        public LooseSite site;
        public V p,shift;
        public float heading,halfWidth,swing,tip,progress,blocked;
        public bool reachable,detached,moving;
        public Rect upright;
        public PropCell cell;
        public PropPose pose;
        public Footprint standing;
        public Transform model,shadow;
    }
    sealed class PropCell {
        public readonly List<LooseProp> props=new(),shifted=new();
        public Transform model,shadows;
    }
    readonly struct PropPose {
        public readonly Footprint hull;
        public readonly V origin;
        public readonly float lift,heading,tip;
        public PropPose(Footprint hull,V origin,float lift,float heading,float tip){
            this.hull=hull;this.origin=origin;this.lift=lift;this.heading=heading;this.tip=tip;
        }
    }
    readonly Dictionary<Rect,LooseProp> looseByWall=new();
    readonly Dictionary<Vector2Int,PropCell> looseCells=new();
    readonly HashSet<V> looseAnchors=new();
    readonly List<LooseProp> detachedProps=new(),movingProps=new();
    readonly HashSet<PropCell> dirtyPropCells=new();
    readonly Dictionary<(LooseProfile,float),(Forms body,Forms shadow)> looseTemplates=new();
    static readonly float[] LooseTurns={0,-34,34,-66,66};
    static readonly float[] LooseShiftScale={1,.72f,.55f};
    const float LooseCellSize=48,LooseReach=3.3f;
    static Vector2Int LooseKey(V p)=>new(FloorToInt(p.x/LooseCellSize),FloorToInt(p.y/LooseCellSize));

    LooseProp RegisterLoose(LooseProfile profile,V p,LooseSite site,float heading=0,float halfWidth=0,bool playable=true){
        if(!looseAnchors.Add(p))return null;
        if(halfWidth<=0)halfWidth=profile.halfWidth;
        var standing=new Footprint(p,F(heading),profile.standingHalf,halfWidth,profile.bevel,profile.bevel);
        bool reachable=playable;
        for(int i=0;i<8&&reachable;i++)reachable=!DriveLimit(standing.Corner(i));
        var key=LooseKey(p);
        if(!looseCells.TryGetValue(key,out var cell))looseCells[key]=cell=new();
        var prop=new LooseProp{p=p,profile=profile,site=site,cell=cell,heading=heading,halfWidth=halfWidth,
            standing=standing,upright=standing.Bounds,reachable=reachable};
        if(reachable){
            looseByWall.Add(prop.upright,prop);
            walls.Add(prop.upright);
        }
        cell.props.Add(prop);
        return prop;
    }
    void RegisterBench(V p,LooseSite site=LooseSite.Ranni)=>RegisterLoose(woodenBench,p,site);

    static void BuildWoodenBench(Forms b){
        for(int side=-1;side<=1;side+=2)b.Box(side*.77f,.32f,0,.13f,.61f,.52f,iron);
        for(int i=-1;i<=1;i++){
            b.Box(0,.64f,i*.17f,2,.077f,.15f,0x9b5432,Wood);
            b.Box(0,.96f+i*.16f,.26f,2,.13f,.069f,0x945336,Wood);
        }
        for(int side=-1;side<=1;side+=2){
            float u=side*.81f;
            b.Rod(new(u,.27f,.22f),new(u,1.23f,.32f),.038f,iron);
            b.Rod(new(u,.61f,-.19f),new(u,.884f,-.19f),.037f,iron);
            b.Rod(new(u,.884f,-.19f),new(u,.884f,.235f),.046f,iron);
        }
    }
    (Forms body,Forms shadow) LooseTemplate(LooseProp p){
        var key=(p.profile,p.halfWidth);
        if(looseTemplates.TryGetValue(key,out var template))return template;
        var b=new Forms();var shadow=new Forms();
        switch(p.profile.kind){
            case LooseKind.ShelterSeat:BuildTransitSeat(b,p.halfWidth);break;
            case LooseKind.LitterBin:
                if(p.site==LooseSite.Miru)BuildMiruBin(b,p.halfWidth);
                else BuildLitterBin(b,p.halfWidth);
                break;
            default:BuildWoodenBench(b);break;
        }
        var f=p.profile;
        shadow.Spot(0,.166f,0,f.shadeWidth*p.halfWidth/f.halfWidth,f.shadeDepth,0x110e15,f.shadeOpacity);
        return looseTemplates[key]=(b,shadow);
    }
    static Quaternion PropRotation(float heading,float tilt=0)=>Quaternion.Euler(0,heading,0)*Quaternion.Euler(tilt,0,0);
    static Vector3 PropCenter(V p,float lift=0)=>P(p,Grade(p.x,p.y)+lift);
    void BuildPropCell(PropCell cell){
        RetireStreetProp(cell.model);RetireStreetProp(cell.shadows);
        cell.model=cell.shadows=null;
        Forms body=null,shade=null;
        foreach(var p in cell.props){
            if(p.moving)continue;
            body??=new();shade??=new();
            var model=LooseTemplate(p);
            if(p.detached){
                var pose=p.pose;
                body.AppendFixture(model.body,PropCenter(pose.origin,pose.lift),PropRotation(pose.heading,pose.tip));
                shade.AppendFixture(model.shadow,P(pose.hull.p),PropRotation(pose.heading),Grade);
            }else{
                var rot=PropRotation(p.heading);
                if(p.profile.drape)body.AppendFixture(model.body,P(p.p),rot,Grade);
                else body.AppendFixture(model.body,PropCenter(p.p),rot);
                shade.AppendFixture(model.shadow,P(p.p),rot,Grade);
            }
        }
        if(body==null)return;
        cell.model=body.Finish("Mobiliář • ulice");
        cell.shadows=shade.Finish("Mobiliář • stíny",null,true);
    }
    void FinishLooseProps(){
        BuildLooseWalkway();
        BuildCentreEdges();
        foreach(var cell in looseCells.Values)BuildPropCell(cell);
    }
    readonly Dictionary<Vector2Int,List<Footprint>> looseWalkway=new();
    void BuildLooseWalkway(){
        looseWalkway.Clear();
        var seen=new HashSet<V[]>();
        var legs=new HashSet<(V from,V to)>();
        foreach(var a in crowd){
            if(!a.person||a.route==null||!seen.Add(a.route))continue;
            for(int i=1;i<a.route.Length;i++){
                // Reserve the ordinary pedestrian loop, not a zone around
                // the car or a route for approaching a real object.
                V from=a.route[i-1],to=a.route[i];
                if((to-from).sqrMagnitude<.000001f||legs.Contains((to,from))||!legs.Add((from,to)))continue;
                var seam=PoleSegment(from,to,.34f);
                var b=seam.Bounds;var lo=LooseKey(b.min);var hi=LooseKey(b.max);
                for(int x=lo.x;x<=hi.x;x++)for(int z=lo.y;z<=hi.y;z++){
                    var k=new Vector2Int(x,z);
                    if(!looseWalkway.TryGetValue(k,out var lane))looseWalkway[k]=lane=new();
                    lane.Add(seam);
                }
            }
        }
    }
    bool LooseKeepsWalkway(Footprint shape){
        var b=shape.Bounds;var lo=LooseKey(b.min);var hi=LooseKey(b.max);
        for(int x=lo.x;x<=hi.x;x++)for(int z=lo.y;z<=hi.y;z++)
            if(looseWalkway.TryGetValue(new(x,z),out var lane))
                foreach(var seam in lane)if(shape.Meets(seam,out _))return false;
        return true;
    }

    // Transform the tight local profile into a projected, rotated collider
    // and rest the lowest edge on the survey floor. Art uses this same pose.
    static PropPose LooseAt(LooseProp p,float progress){
        if(progress<=0)return new(p.standing,p.p,0,p.heading,0);
        float slide=1-Pow(1-progress,3);
        float fall=SmoothStep(0,1,progress);
        float heading=p.heading+p.swing*fall,angle=p.tip*fall;
        V origin=p.p+p.shift*slide,d=F(heading);
        float sin=Sin(angle*Deg2Rad),cos=Cos(angle*Deg2Rad);
        var f=p.profile;
        float start=f.front*cos+Min(f.sill*sin,f.top*sin);
        float end=f.back*cos+Max(f.sill*sin,f.top*sin);
        float floor=f.sill*cos-Max(f.front*sin,f.back*sin);
        float half=(end-start)*.5f,corner=Min(f.bevel,half*.48f);
        var shape=new Footprint(origin+d*((start+end)*.5f),d,half,p.halfWidth,corner,corner);
        return new(shape,origin,Max(0,-floor),heading,angle);
    }
    static Footprint LooseHull(LooseProp p)=>p.detached?p.pose.hull:p.standing;

    // Retain the home cell as the broad phase: the maximum shift + length
    // of any approved profile is less than LooseReach. No map-wide scan of
    // wrecked furniture on every car, person or route sweep.
    bool HitsLooseProp(V p,float r){
        if(detachedProps.Count==0)return false;
        int x0=FloorToInt((p.x-r-LooseReach)/LooseCellSize),z0=FloorToInt((p.y-r-LooseReach)/LooseCellSize);
        int x1=FloorToInt((p.x+r+LooseReach)/LooseCellSize),z1=FloorToInt((p.y+r+LooseReach)/LooseCellSize);
        for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++)
            if(looseCells.TryGetValue(new(x,z),out var cell))
                foreach(var q in cell.shifted)if(q.pose.hull.Meets(p,r,out _))return true;
        return false;
    }
    bool HitsLooseProp(Footprint hull,out LooseProp prop,out V n,LooseProp omit=null){
        if(detachedProps.Count>0){
            var bounds=hull.Bounds;
            int x0=FloorToInt((bounds.xMin-LooseReach)/LooseCellSize),z0=FloorToInt((bounds.yMin-LooseReach)/LooseCellSize);
            int x1=FloorToInt((bounds.xMax+LooseReach)/LooseCellSize),z1=FloorToInt((bounds.yMax+LooseReach)/LooseCellSize);
            for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++)
                if(looseCells.TryGetValue(new(x,z),out var cell))
                    foreach(var q in cell.shifted)if(q!=omit&&hull.Meets(q.pose.hull,out n)){prop=q;return true;}
        }
        prop=null;n=V.zero;return false;
    }
    bool LoosePoseFree(LooseProp p,PropPose pose){
        if(p.site==LooseSite.CentreEdge&&!CentreEdgePoseAllowed(p,pose.hull))return false;
        if(!driving&&ApproachesHero(pose.hull.p)&&pose.hull.Meets(foot,.34f,out _))return false;
        return ContactFor(null,pose.hull,p).kind==0;
    }
    bool TipLooseProp(LooseProp p,V away,float force){
        var f=p.profile;
        if(!p.reachable||p.detached||force<f.minHit)return false;
        if(away.sqrMagnitude<.8f)away=V.up;
        float distance=Lerp(f.slide,f.slideMax,InverseLerp(f.minHit,19,force));
        foreach(float scale in LooseShiftScale)
        foreach(float turn in LooseTurns){
            V d=Turn(away,turn*Deg2Rad);
            float sign=V.Dot(d,F(p.heading))>=0?1:-1;
            p.swing=Clamp(DeltaAngle(p.heading+(sign>0?0:180),Angle(d)),-f.turn,f.turn);
            p.shift=d*(distance*scale);p.tip=sign*f.tip;
            bool clear=true;
            for(int i=1;i<=8;i++){
                var pose=LooseAt(p,i/8f);
                if(!LooseKeepsWalkway(pose.hull)||!LoosePoseFree(p,pose)){clear=false;break;}
            }
            if(!clear)continue;
            p.detached=p.moving=true;p.progress=p.blocked=0;
            p.pose=LooseAt(p,0);
            walls.Remove(p.upright);
            detachedProps.Add(p);movingProps.Add(p);p.cell.shifted.Add(p);dirtyPropCells.Add(p.cell);
            Note($"PROP {f.kind} shifted at {p.p} offset {p.shift} heading {p.heading+p.swing:F1}");
            return true;
        }
        return false;
    }

    void RetireMovingPropView(LooseProp p){
        RetireStreetProp(p.model);RetireStreetProp(p.shadow);p.model=p.shadow=null;
    }
    void StepLooseProps(){
        for(int i=movingProps.Count-1;i>=0;i--){
            var p=movingProps[i];
            float next=Min(1,p.progress+Step/p.profile.settle);
            var pose=LooseAt(p,next);
            if(LooseKeepsWalkway(pose.hull)&&LoosePoseFree(p,pose)){
                p.progress=next;p.pose=pose;p.blocked=0;
                if(next<1)continue;
            }else if((p.blocked+=Step)<=.22f)continue;
            // Another actor entering the path preserves the last clear rest.
            // Finished props go back into the chunk, not another renderer.
            p.moving=false;movingProps.RemoveAt(i);RetireMovingPropView(p);dirtyPropCells.Add(p.cell);
        }
    }
    void DrawLooseProps(){
        if(dirtyPropCells.Count>0){
            foreach(var cell in dirtyPropCells)BuildPropCell(cell);
            dirtyPropCells.Clear();
        }
        foreach(var p in movingProps){
            if(!p.model){
                var m=LooseTemplate(p);
                p.model=m.body.Finish(p.profile.label+" • v pohybu");
                p.shadow=m.shadow.Finish("Přesunutý stín",null,true);
            }
            var pose=p.pose;
            p.model.SetPositionAndRotation(PropCenter(pose.origin,pose.lift),PropRotation(pose.heading,pose.tip));
            p.shadow.SetPositionAndRotation(PropCenter(pose.hull.p),PropRotation(pose.heading));
        }
    }
    void ResetLooseProps(){
        foreach(var p in detachedProps){
            walls.Add(p.upright);p.detached=p.moving=false;
            RetireMovingPropView(p);dirtyPropCells.Add(p.cell);p.cell.shifted.Clear();
        }
        impactTouches.RemoveAll(t=>t.face.prop!=null);
        movingProps.Clear();detachedProps.Clear();
    }
    static float LooseDamage(LooseProp p,float speed){
        var f=p.profile;
        return p.detached?Min(f.downCap,speed*f.downWeight):Min(f.hitCap,speed*f.hitWeight);
    }
    static float LooseBounce(LooseProp p)=>p.detached?p.profile.downBounce:p.profile.bounce;
}

// Append a local template to a spatial chunk without leaving a renderer per
// standing or settled object. Normals and material vertex codes travel with it.
sealed partial class Forms {
    public void AppendFixture(Forms source,Vector3 origin,Quaternion rotation,System.Func<float,float,float> drape=null){
        int first=pos.Count;
        for(int i=0;i<source.pos.Count;i++){
            var p=origin+rotation*source.pos[i];
            if(drape!=null)p.y+=drape(p.x,p.z);
            pos.Add(p);norm.Add(rotation*source.norm[i]);colors.Add(source.colors[i]);props.Add(source.props[i]);
        }
        foreach(int i in source.indices)indices.Add(first+i);
    }
}
