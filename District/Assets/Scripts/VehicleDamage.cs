using UnityEngine;
using V=UnityEngine.Vector2;
using Zlin.Vehicles;

public partial class District {
    sealed class RideWear {
        public readonly BodyWear body=new();
        public float lastTick=-1;
        public V lastPoint;
    }

    // The collision owner calls this after accepting a new impact. No new
    // cooldown, health, contact response or damage to pedestrians lives here.
    partial void NoteBodyImpact(Ride r,float impact,int kind,V at){
        if(!BodyWear.Qualifies(impact,kind))return;
        V offset=at-r.p,forward=F(r.yaw);
        var f=profiles[r.style];
        r.wear??=new();
        var wear=r.wear;
        if(wear.lastTick==clock&&(wear.lastPoint-at).sqrMagnitude<.0081f)return;
        if(!wear.body.Apply(impact,kind,V.Dot(offset,Right(forward)),V.Dot(offset,forward),f.w,f.l))return;
        wear.lastTick=clock;wear.lastPoint=at;
        PaintBodyWear(r);
    }

    void PaintBodyWear(Ride r){
        if(r.wear!=null&&r.model&&r.model.TryGetComponent(out CarWearMesh mesh))mesh.Paint(r.wear.body);
    }
    void ClearBodyWear(Ride r){
        if(r.wear==null)return;
        r.wear=null;
        if(r.model&&r.model.TryGetComponent(out CarWearMesh mesh))mesh.Restore();
    }

    Vector4 PlayerLamps(){
        var body=ride.wear?.body;
        return new Vector4(body!=null&&body.Out(BodyWear.LeftHead)?1:0,body!=null&&body.Out(BodyWear.RightHead)?1:0,0,0);
    }
}
