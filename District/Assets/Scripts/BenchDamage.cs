using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // The survey benches share one bundle of meshes per cell when intact.
    // Only the affected bench gets an animated body and a projected footprint.
    sealed class StreetBench {
        public V p,shift;
        public Rect upright;
        public BenchCell cell;
        public float heading,tip,progress,blocked,shown=-1;
        public BenchPose pose;
        public Transform model,shadow;
        public bool detached;
    }
    sealed class BenchCell {
        public readonly List<StreetBench> benches=new();
        public Transform model,shadows;
    }
    readonly struct BenchPose {
        public readonly Footprint hull;
        public readonly V origin;
        public readonly float lift,heading,tip;
        public BenchPose(Footprint hull,V origin,float lift,float heading,float tip){
            this.hull=hull;this.origin=origin;this.lift=lift;this.heading=heading;this.tip=tip;
        }
    }
    readonly Dictionary<Rect,StreetBench> benchesByWall=new();
    readonly Dictionary<Vector2Int,BenchCell> benchCells=new();
    readonly List<StreetBench> detachedBenches=new(),movingBenches=new();
    readonly HashSet<BenchCell> dirtyBenchCells=new();
    static readonly float[] benchTurns={0,-34,34,-66,66};
    static readonly float[] benchShiftScale={1,.72f,.55f};
    const float BenchTipThreshold=5.1f, BenchMotionTime=.69f;

    void RegisterBench(V p){
        Block(p.x,p.y,2,.61f);
        var bounds=walls[^1];
        if(benchesByWall.ContainsKey(bounds)){walls.RemoveAt(walls.Count-1);return;}
        var key=new Vector2Int(FloorToInt(p.x/48),FloorToInt(p.y/48));
        if(!benchCells.TryGetValue(key,out var cell))benchCells[key]=cell=new();
        var bench=new StreetBench{p=p,upright=bounds,cell=cell};
        benchesByWall.Add(bounds,bench);
        cell.benches.Add(bench);
    }
    static void BenchBody(Forms b,V p){
        float x=p.x,z=p.y;
        for(int side=-1;side<=1;side+=2)b.Box(x+side*.77f,.32f,z,.13f,.61f,.52f,iron);
        for(int i=-1;i<=1;i++){
            b.Box(x,.64f,z+i*.17f,2,.077f,.15f,0x9b5432,Wood);
            b.Box(x,.96f+i*.16f,z+.26f,2,.13f,.069f,0x945336,Wood);
        }
        for(int side=-1;side<=1;side+=2){
            float u=x+side*.81f;
            b.Rod(new(u,.27f,z+.22f),new(u,1.23f,z+.32f),.038f,iron);
            b.Rod(new(u,.61f,z-.19f),new(u,.884f,z-.19f),.037f,iron);
            b.Rod(new(u,.884f,z-.19f),new(u,.884f,z+.235f),.046f,iron);
        }
    }
    static void BenchShadow(Forms b,V p)=>b.Spot(p.x,.166f,p.y,3.7f,1.8f,0x110e15,.54f);
    void BuildBenchCell(BenchCell cell){
        RetireStreetProp(cell.model);RetireStreetProp(cell.shadows);
        cell.model=cell.shadows=null;
        Forms body=null,shade=null;
        foreach(var b in cell.benches){
            if(b.detached)continue;
            body??=new();shade??=new();
            BenchBody(body,b.p);BenchShadow(shade,b.p);
        }
        if(body==null)return;
        body.Drape(Grade);shade.Drape(Grade);
        cell.model=body.Finish("Lavičky • ulice");
        cell.shadows=shade.Finish("Lavičky • stíny",null,true);
    }
    void FinishBenches(){foreach(var cell in benchCells.Values)BuildBenchCell(cell);}

    // The visible pose and XZ collision use the same local bracket/backrest
    // envelope. Lift is just enough to put the lowest end back on the ground.
    static BenchPose BenchAt(V p,V shift,float yaw,float tip,float progress){
        float slide=1-Pow(1-progress,3);
        float fall=SmoothStep(0,1,progress);
        float heading=yaw*fall,angle=tip*fall;
        V origin=p+shift*slide,d=F(heading);
        float sin=Sin(angle*Deg2Rad),cos=Cos(angle*Deg2Rad);
        const float front=-.26f,back=.343f,baseY=.007f,topY=1.255f;
        float start=front*cos+Min(baseY*sin,topY*sin);
        float end=back*cos+Max(baseY*sin,topY*sin);
        float ground=baseY*cos-Max(front*sin,back*sin);
        var shape=new Footprint(origin+d*((start+end)*.5f),d,(end-start)*.5f,1);
        return new(shape,origin,Max(0,-ground),heading,angle);
    }
    Footprint BenchShape(StreetBench b)=>b.detached?b.pose.hull:
        new Footprint(b.upright.center,V.up,b.upright.height*.5f,b.upright.width*.5f);
    bool HitsDetachedBench(V p,float r){
        foreach(var b in detachedBenches)if(b.pose.hull.Meets(p,r,out _))return true;
        return false;
    }
    bool HitsDetachedBench(Footprint box,out StreetBench bench,out V n,StreetBench omit=null){
        foreach(var b in detachedBenches)if(b!=omit&&box.Meets(b.pose.hull,out n)){bench=b;return true;}
        bench=null;n=V.zero;return false;
    }
    bool BenchPoseFree(StreetBench b,BenchPose pose){
        if(!driving&&ApproachesHero(pose.hull.p)&&pose.hull.Meets(foot,.34f,out _))return false;
        return ContactFor(null,pose.hull,b).kind==0;
    }
    bool TipBench(StreetBench b,V away,float force){
        if(b.detached||force<BenchTipThreshold)return false;
        if(away.sqrMagnitude<.8f)away=V.up;
        float distance=Lerp(.76f,1.32f,InverseLerp(BenchTipThreshold,19,force));
        foreach(float scale in benchShiftScale)
        foreach(float turn in benchTurns){
            V d=Turn(away,turn*Deg2Rad);
            float sign=d.y>=0?1:-1;
            float yaw=Clamp(DeltaAngle(sign>0?0:180,Angle(d)),-68,68);
            // At full tilt the displacement + the low backrest leave the
            // previous seat space open. Never reserve a sidewalk user's space.
            V shift=d*(distance*scale);
            float tip=sign*84;
            bool clear=true;
            for(int i=1;i<=8;i++)if(!BenchPoseFree(b,BenchAt(b.p,shift,yaw,tip,i/8f))){clear=false;break;}
            if(!clear)continue;
            b.detached=true;b.shift=shift;b.heading=yaw;b.tip=tip;b.progress=b.blocked=0;
            b.pose=BenchAt(b.p,shift,yaw,tip,0);b.shown=-1;
            walls.Remove(b.upright);
            detachedBenches.Add(b);movingBenches.Add(b);dirtyBenchCells.Add(b.cell);
            Note($"BENCH shifted at {b.p} offset {b.shift} heading {b.heading:F1}");
            return true;
        }
        return false;
    }
    void StepBenches(){
        for(int i=movingBenches.Count-1;i>=0;i--){
            var b=movingBenches[i];
            float next=Min(1,b.progress+Step/BenchMotionTime);
            var pose=BenchAt(b.p,b.shift,b.heading,b.tip,next);
            if(BenchPoseFree(b,pose)){
                b.progress=next;b.pose=pose;b.blocked=0;
                if(next>=1)movingBenches.RemoveAt(i);
            }else if((b.blocked+=Step)>.22f){
                // If someone enters after the planned clearance check, keep
                // the last clear pose. No clipping, impulse or second impact.
                movingBenches.RemoveAt(i);
            }
        }
    }
    void DrawBenches(){
        if(dirtyBenchCells.Count>0){
            foreach(var cell in dirtyBenchCells)BuildBenchCell(cell);
            dirtyBenchCells.Clear();
        }
        foreach(var b in detachedBenches){
            if(b.shown==b.progress)continue;
            b.shown=b.progress;
            if(!b.model){
                var wood=new Forms();var shadow=new Forms();
                BenchBody(wood,V.zero);BenchShadow(shadow,V.zero);
                b.model=wood.Finish("Lavička • vyvrácená");
                b.shadow=shadow.Finish("Lavička • přesunutý stín",null,true);
            }
            var p=b.pose;
            b.model.SetPositionAndRotation(P(p.origin,Grade(p.origin.x,p.origin.y)+p.lift),
                Quaternion.Euler(0,p.heading,0)*Quaternion.Euler(p.tip,0,0));
            V shade=p.hull.p;
            b.shadow.SetPositionAndRotation(P(shade,Grade(shade.x,shade.y)),Quaternion.Euler(0,p.heading,0));
        }
    }
    void ResetBenches(){
        foreach(var b in detachedBenches){
            walls.Add(b.upright);b.detached=false;
            RetireStreetProp(b.model);RetireStreetProp(b.shadow);
            b.model=b.shadow=null;dirtyBenchCells.Add(b.cell);
        }
        movingBenches.Clear();detachedBenches.Clear();
    }

    // Furniture gives instead of acting as a concrete wall. This is purely
    // an arcade damage scale after contact resolution; bystanders, cars,
    // tree trunks, lamps and walls keep their original response.
    static float BenchBodyClosing(StreetBench b,float speed)=>b.detached?Min(3.8f,speed*.32f):Min(6.6f,speed*.56f);
}
