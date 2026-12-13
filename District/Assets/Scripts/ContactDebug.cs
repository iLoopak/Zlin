using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly Color32 contactBoundary=Ink(0xffbd36),contactSource=Ink(0x43fce2),
        contactSolid=Ink(0xf4eea8),contactHuman=Ink(0xe98eff),
        contactMiss=Ink(0x55ccff),contactHit=Ink(0xff4b55);
    bool contactOverlay,contactFidelity;
    Mesh contactDebug;
    Material contactDebugMaterial;
    float debugNext;
    readonly List<Vector3> evidencePoints=new();
    readonly List<Color32> evidenceColors=new();
    readonly List<int> evidenceTriangles=new();
    readonly List<(V a,V b,bool hit)> contactProbe=new();
    V reportedContact,reportedNormal;
    float contactAt=-10;

    void ConfigureContactDebug(){
        var args=System.Environment.GetCommandLineArgs();
        contactFidelity=System.Array.IndexOf(args,"-contactFidelity")>=0&&System.Array.IndexOf(args,"-streetTest")>=0;
        contactOverlay=contactFidelity||System.Array.IndexOf(args,"-contactOverlay")>=0;
    }
    void DestroyContactDebug(){
        if(contactDebug)Destroy(contactDebug);
        if(contactDebugMaterial)Destroy(contactDebugMaterial);
    }
    void ReportContact(V point,V normal){
        if(!contactOverlay)return;
        reportedContact=point;reportedNormal=normal;contactAt=clock;
    }
    void ContactLine(V a,V b,Color32 col,float lift=.2f,float width=.044f,bool walkSurface=false){
        if((b-a).sqrMagnitude<1e-8f)return;
        V n=Right((b-a).normalized)*(.5f*width);
        float y=(walkSurface?Footing(a):Grade(a.x,a.y))+lift;
        float z=(walkSurface?Footing(b):Grade(b.x,b.y))+lift;
        int i=evidencePoints.Count;
        evidencePoints.Add(P(a-n,y));evidencePoints.Add(P(a+n,y));
        evidencePoints.Add(P(b+n,z));evidencePoints.Add(P(b-n,z));
        for(int k=0;k<4;k++)evidenceColors.Add(col);
        evidenceTriangles.Add(i);evidenceTriangles.Add(i+1);evidenceTriangles.Add(i+2);
        evidenceTriangles.Add(i);evidenceTriangles.Add(i+2);evidenceTriangles.Add(i+3);
    }
    void ContactRing(V p,float r,Color32 col,float lift=.23f){
        V a=p+V.up*r;
        for(int i=1;i<=16;i++){V b=p+F(i*22.5f)*r;ContactLine(a,b,col,lift);a=b;}
    }
    void ContactRect(V p,V d,float h,float w,Color32 col,float lift=.22f){
        V x=Right(d)*w,z=d*h;
        ContactLine(p-x-z,p+x-z,col,lift);ContactLine(p+x-z,p+x+z,col,lift);
        ContactLine(p+x+z,p-x+z,col,lift);ContactLine(p-x+z,p-x-z,col,lift);
    }
    void ContactHull(Footprint box,Color32 col,float lift=.22f){
        V a=box.Corner(7);
        for(int i=0;i<8;i++){var b=box.Corner(i);ContactLine(a,b,col,lift);a=b;}
    }
    void ContactRoundRect(V p,V d,float half,float width,float corner,Color32 col,float lift=.24f){
        V x=Right(d),first=V.zero,prev=V.zero;
        for(int k=0;k<4;k++){
            V c=p+x*((k<2?1:-1)*(width-corner))+d*((k==0||k==3?1:-1)*(half-corner));
            for(int j=0;j<=4;j++){
                V a=F(k*90+j*22.5f),q=c+(x*a.x+d*a.y)*corner;
                if(k==0&&j==0)first=q;else ContactLine(prev,q,col,lift);
                prev=q;
            }
        }
        ContactLine(prev,first,col,lift);
    }
    void DebugBody(V p,V d,int style){
        var b=profiles[style];
        // Source section from Fleet.Vehicle at the bumper fascia; ornaments,
        // mirrors and tyre-side position are shown by the actual scene.
        ContactRoundRect(p,d,b.l,b.w,b.corner,contactSource,.26f);
    }
    void ContactExtentMesh(Transform subject,float lift){
        if(!subject)return;
        var filter=subject.GetComponent<MeshFilter>();
        if(!filter||!filter.sharedMesh)return;
        var b=filter.sharedMesh.bounds;
        V A(float x,float z){var q=subject.TransformPoint(x,b.center.y,z);return new(q.x,q.z);}
        V a=A(b.min.x,b.min.z),c=A(b.max.x,b.min.z),d=A(b.max.x,b.max.z),e=A(b.min.x,b.max.z);
        ContactLine(a,c,contactSource,lift);ContactLine(c,d,contactSource,lift);
        ContactLine(d,e,contactSource,lift);ContactLine(e,a,contactSource,lift);
    }
    void ContactThreshold(V p,V inwards,float width){
        V x=Right(inwards)*width;
        ContactLine(p-x,p+x,contactSource,.27f,.064f,true);
        ContactLine(p-x-inwards*.45f,p-x+inwards*.45f,contactSource,.27f,.045f,true);
        ContactLine(p+x-inwards*.45f,p+x+inwards*.45f,contactSource,.27f,.045f,true);
    }
    void ContactDebugView(V center,float now,bool force=false){
        if(!contactOverlay||!force&&now<debugNext)return;
        debugNext=now+.084f;
        const float reach=27;
        var view=new Rect(center.x-reach,center.y-reach,2*reach,2*reach);
        if(!contactDebug){
            var obj=new GameObject("Contact evidence · world overlay");
            obj.transform.SetParent(transform,false);
            contactDebug=new Mesh{name="Contact evidence"};contactDebug.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh=contactDebug;
            var renderer=obj.AddComponent<MeshRenderer>();
            contactDebugMaterial=new Material(Resources.Load<Shader>("ContactDebug"));
            renderer.sharedMaterial=contactDebugMaterial;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        evidencePoints.Clear();evidenceColors.Clear();evidenceTriangles.Clear();
        for(int i=0;i<parcels.Count;i++){
            if(!view.Overlaps(ParcelBounds(i)))continue;
            var ring=parcels[i];
            V a=ring[^1];
            foreach(V b in ring){ContactLine(a,b,contactSolid,.33f,.068f,true);a=b;}
        }
        foreach(var b in walls){
            if(!view.Overlaps(b))continue;
            if(parkedBodies.TryGetValue(b,out var car))ContactHull(CarShape(car),contactBoundary);
            else if(looseByWall.TryGetValue(b,out var prop))ContactHull(prop.standing,contactBoundary);
            else if(roundBases.Contains(b))ContactRing(b.center,b.width*.5f,contactBoundary);
            else ContactRect(b.center,V.up,b.height*.5f,b.width*.5f,contactBoundary);
        }
        foreach(var l in brokenLamps)if(view.Contains(l.p)){
            PoseLamp(l);
            if(l.shaft.width>0)ContactHull(l.shaft,contactBoundary);
            if(l.branch.width>0)ContactHull(l.branch,contactBoundary);
            if(l.head.width>0)ContactHull(l.head,contactBoundary);
        }
        foreach(var b in detachedProps)if(view.Overlaps(b.pose.hull.Bounds))ContactHull(b.pose.hull,contactBoundary);
        foreach(var r in streetCars)if(!r.bay.taken&&view.Contains(r.p))DebugBody(r.p,F(r.yaw),r.style);
        foreach(var r in rides)if(view.Contains(r.p)){
            ContactHull(CarShape(r),contactBoundary);
            DebugBody(r.p,F(r.yaw),r.style);
        }
        foreach(var a in crowd)if(view.Contains(a.p)){
            if(a.person){
                ContactHull(PedestrianBody(a,a.p),contactHuman);
                if(a.walker!=null){ContactExtentMesh(a.walker.sleeve[0],.25f);ContactExtentMesh(a.walker.chest,.25f);ContactExtentMesh(a.walker.sleeve[1],.25f);}
            }else{
                int modules=TrafficModules(a,out var front,out var rear);
                ContactHull(front,contactBoundary);
                if(modules==2)ContactHull(rear,contactBoundary);
                if(a.bus){
                    ContactExtentMesh(a.rig?.body,.25f);
                    if(a.rig?.joint)ContactExtentMesh(a.rig.joint.GetChild(0),.26f);
                }else ContactExtentMesh(a.model,.25f);
            }
        }
        if(!driving&&!TowerElevated&&view.Contains(foot))ContactRing(foot,.32f,contactHuman,.3f);
        if(AnotherFidelityFloor(center))DebugElevated(center,view);
        if(view.Contains(new V(-7.7f,39.85f)))ContactThreshold(new(-7.7f,39.85f),V.up,.91f);
        foreach(var room in landmarkRooms)if(view.Contains(room.origin))ContactThreshold(room.origin,room.into,RoomDoorHalf);
        V into=-Right(printAxis);
        V door=printCentre-2.39f*into;
        if(view.Contains(door))ContactThreshold(door,into,1.10f);
        if(view.Contains(new V(31,96)))ContactRing(new(31,96),.424f,contactSource,.26f);
        foreach(var l in lampsByBase.Values)if(!l.broken&&view.Contains(l.p))
            ContactRing(l.p,l.baseRadius,contactSource,.26f);
        if(contactAt>=clock-1.6f){
            ContactRing(reportedContact,.18f,contactHit,.4f);
            ContactLine(reportedContact,reportedContact+reportedNormal*.9f,contactHit,.4f,.063f);
        }
        foreach(var (a,b,hit) in contactProbe){
            ContactLine(a,b,hit?contactHit:contactMiss,.38f,.067f,true);
            if(hit)ContactRing(b,.105f,contactHit,.42f);
        }
        contactDebug.Clear();
        if(evidencePoints.Count>65532)contactDebug.indexFormat=IndexFormat.UInt32;
        contactDebug.SetVertices(evidencePoints);contactDebug.SetColors(evidenceColors);contactDebug.SetTriangles(evidenceTriangles,0);
        contactDebug.RecalculateBounds();
    }
    bool AnotherFidelityFloor(V p)=>TowerElevated&&D(p,foot)<40;
    void DebugElevated(V center,Rect view){
        // Upper floor collision is deliberately not a stack of ground walls.
        // On this layer lift pad / edge examples need the upper Deck query.
        if(!view.Contains(center)||!view.Contains(foot))return;
        float h=HeroFooting(foot)-Grade(foot.x,foot.y);
        ContactRing(foot,.32f,contactHuman,h+.21f);
    }
}
