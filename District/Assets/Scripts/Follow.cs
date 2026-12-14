using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    Renderer roofMesh;
    bool openRoof;
    bool matched;
    float bearing,interior,vehicle;
    V lead;
    readonly System.Collections.Generic.List<Bounds> blocks=new();
    static float Ramp(float a,float b,float value)=>SmoothStep(0,1,InverseLerp(a,b,value));

    // Look down more steeply on the far side of the solid factory slabs.
    // The longer boom keeps the camera outside the tower without changing screen scale.
    float orbit, desiredOrbit, magnification=1;
    void Orbit(float turn,float wheel,bool reset){
        if(reset){desiredOrbit=orbit+DeltaAngle(orbit,0);magnification=1;return;}
        desiredOrbit+=turn;
        magnification=Clamp(magnification*Exp(-wheel*.00086f),.63f,1.35f);
    }
    V Relative(V move)=>Right(F(orbit))*move.x+F(orbit)*move.y;
    float Clearance(V p,float heading){
        float lift=0;
        for(int k=0;k<blocks.Count;k++){
            var b=blocks[k];
            float reveal=viewedRoom!=null&&k>=viewedRoom.firstObstacle&&k<viewedRoom.lastObstacle?1-viewedRoom.open:1;
            if(reveal<.001f)continue;
            V ray=-F(heading);
            float reach=b.size.y*.91f+3;
            if(Abs(b.center.x-p.x)>b.extents.x+reach*1.18f+3 || Abs(b.center.z-p.y)>b.extents.z+reach*1.18f+3)continue;
            // Sample the projected camera ray with a soft border on all four sides.
            for(int i=1;i<=16;i++){
                float along=reach*i/16f;
                V q=p+ray*along;
                float gap=Max(Max(b.min.x-q.x,q.x-b.max.x),Max(b.min.z-q.y,q.y-b.max.z));
                lift=Max(lift,reveal*Ramp(3+along*.18f,0,gap)*Ramp(reach+1,reach*.63f,along));
            }
        }
        return lift;
    }
    readonly System.Collections.Generic.List<Vector3> trees=new();
    float TreeClearance(V origin,float angle,float elevation){
        V d=-F(angle);
        float weight=0;
        foreach(var tree in trees){
            V offset=new V(tree.x,tree.z)-origin;
            float depth=V.Dot(offset,d);
            if(depth<=0||depth>17)continue;
            float radius=tree.y*2.7f;
            float cross=Abs(V.Dot(offset,Right(d)));
            float top=tree.y*6.8f-depth*Tan(elevation*Deg2Rad);
            weight=Max(weight,Ramp(radius+1,.32f*radius,cross)*Ramp(-2,1.3f,top)*Ramp(0,1.8f,depth));
        }
        return weight;
    }
    readonly System.Collections.Generic.List<(V center,V tangent,V half,Renderer sheet)> canopyList=new();
    void TransitRoof(float dt){
        foreach(var c in canopyList){
            V offset=Target-c.center;
            V local=new(Abs(V.Dot(offset,c.tangent)),Abs(V.Dot(offset,Right(c.tangent))));
            float gap=Max(local.x-c.half.x,local.y-c.half.y);
            var m=c.sheet.sharedMaterial;
            float fade=MoveTowards(m.GetFloat("_Opacity"),Ramp(.05f,2.4f,gap),dt*4.6f);
            m.SetFloat("_Opacity",fade);c.sheet.enabled=fade>.003f;
        }
    }
    void Follow(float dt){
        TransitRoof(dt);
        orbit=Lerp(orbit,desiredOrbit,1-Exp(-dt*17));
        float blend=1-Exp(-dt*4.6f);
        float doorway=D(Target,new V(-7.7f,39.85f));
        float distance=D(Target,new V(Clamp(Target.x,-19.7f,-4.7f),Clamp(Target.y,39.85f,48.85f)));
        if(Inside||(!driving&&doorway<6.45f)||distance<1.9f)openRoof=true;
        if(!Inside&&(driving||doorway>7.6f)&&distance>2.65f)openRoof=false;
        opacity=MoveTowards(opacity,openRoof?0:1,dt*3.1f);
        roofMesh.enabled=opacity>.001f;
        roof.SetFloat("_Opacity",SmoothStep(0,1,opacity));
        float signedDepth=Min(Min(Target.y-39.85f,48.85f-Target.y),Min(Target.x+19.7f,-4.7f-Target.x));
        signedDepth=Max(Max(signedDepth,PrintDepth(Target)),LandmarkView(dt));
        TowerVisuals();
        DepartmentVisuals();
        TowerVista();
        interior=Lerp(interior,!driving?Ramp(-1.7f,2.1f,signedDepth):0,blend);
        vehicle=Lerp(vehicle,driving?1:0,blend);
        V motion=driving?ride.vel:velocity;
        bool arch=Abs(Target.x-204.5f)<3&&Target.y>57&&Target.y<79;
        V cameraMotion=driving?V.ClampMagnitude(motion,ride.h.top+3):motion;
        V aim=cameraMotion*(driving?.91f:.34f);
        if(driving&&!reduceShake&&!Application.isMobilePlatform&&!matched&&!StoryTalking&&!paused&&!atlasOpen&&desk==DeskPage.Play
           &&!PlayerUnderpass&&!arch&&viewedRoom==null&&interior<.08f){
            aim+=CurveLead(ride)*Ramp(.34f,.06f,overhead);
        }
        lead=V.Lerp(lead,aim,1-Exp(-dt*4.9f));
        V rest=V.Lerp(Relative(new V(-.76f,2.62f)),new V(-1.3f,.7f),interior);
        focus=V.Lerp(focus,Target+lead+rest*(1-vehicle),1-Exp(-dt*7.8f));
        float z=matched?Lerp(38.1f,22.4f,interior):Lerp(25.9f,20.8f,interior);
        float pace=Abs(speed);
        // Keep the car on screen; the extra forward speed is not extra zoom.
        if(pace>ride.h.top)pace=ride.h.top+(pace-ride.h.top)*.4f;
        zoom=Lerp(zoom,Lerp(z,(matched?44:36)+pace*.98f,vehicle)*magnification,blend);
        float view=orbit+Lerp(13,5,Max(interior,vehicle));
        bool beneath=PlayerUnderpass;
        Shader.SetGlobalFloat("_Under",beneath?1:0);
        Shader.SetGlobalFloat("_Arch",arch?1:0);
        float needed=Max(Clearance(Target,view),Clearance(Target+.29f*motion,view));
        float streetTilt=Lerp(25,44,Ramp(.63f,1.35f,magnification));
        if(!matched){
            float tree=TreeClearance(Target,view,Lerp(streetTilt,54,vehicle));
            needed=Max(needed,.68f*tree);
        }
        if(TowerSky)needed=0;
        else if(beneath||arch)needed=1;
        overhead=Lerp(overhead,needed,1-Exp(-dt*(needed>overhead?8:4)));
        float baseTilt=Lerp(Lerp(matched?49:streetTilt,68,interior),matched?61:54,vehicle);
        if(ServiceAboard)baseTilt=Max(61,baseTilt);
        tilt=Lerp(baseTilt,88,overhead);
        bearing=view;
        cam.transform.rotation=Quaternion.Euler(tilt,bearing,0);
        float boom=zoom+overhead*(matched?55:64);
        Shader.SetGlobalFloat("_Lift",boom-zoom);
        cam.fieldOfView=2*Atan(Tan(19*Deg2Rad)*zoom/boom)*Rad2Deg;
        float eye=below&&!driving?LowLevel(Target.x,Target.y):Grade(focus.x,focus.y);
        if(driving&&beneath)eye=LaneGround(car.x,car.y);
        if(TowerElevated||DepartmentRaised)eye=HeroFooting(Target)-.1f;
        else if(viewedRoom!=null)eye=Lerp(eye,viewedRoom.Surface(Target)-.1f,interior);
        if(atmosphere)atmosphere.RainSurfaceHeight=eye;
        cam.transform.position=P(focus,.4f+eye)-cam.transform.forward*boom;
        // Short, decaying shake on impacts. Scaled with the boom so it reads at any zoom.
        shake=MoveTowards(shake,0,dt*1.9f);
        if(shake>0&&!reduceShake){
            float s=shake*shake*boom*.006f;
            cam.transform.position+=cam.transform.right*(PerlinNoise(clock*31,.3f)-.5f)*s+cam.transform.up*(PerlinNoise(.7f,clock*29)-.5f)*s;
        }
        OpeningCamera();
        ArchiveEntryCamera(dt,boom-zoom);
        KilnCamera(dt,boom-zoom);
        if(thirdPerson)FollowShoulder(dt);
        if(skylineEnabled||skylineVisible)FollowSkyline();
        Ears();
    }
    // Snap the view to the player after a retry instead of panning across the district.
    void SnapView(){
        DepartmentReanchor();
        focus=Target;lead=V.zero;interior=Inside?1:0;openRoof=Inside;opacity=Inside?0:1;cafeMix=Inside?1:0;cabin=driving?1:0;
    }
}
