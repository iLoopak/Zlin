using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    Renderer roofMesh;
    bool openRoof;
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
        foreach(var b in blocks){
            V ray=-F(heading);
            float reach=b.size.y*.91f+3;
            // Sample the projected camera ray with a soft border on all four sides.
            for(int i=1;i<=16;i++){
                float along=reach*i/16f;
                V q=p+ray*along;
                float gap=Max(Max(b.min.x-q.x,q.x-b.max.x),Max(b.min.z-q.y,q.y-b.max.z));
                lift=Max(lift,Ramp(3+along*.18f,0,gap)*Ramp(reach+1,reach*.63f,along));
            }
        }
        return lift;
    }
    void Follow(float dt){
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
        interior=Lerp(interior,!driving?Ramp(-1.7f,2.1f,signedDepth):0,blend);
        vehicle=Lerp(vehicle,driving?1:0,blend);
        V motion=driving?ride.vel:velocity;
        lead=V.Lerp(lead,motion*(driving?.91f:.34f),1-Exp(-dt*4.9f));
        V rest=V.Lerp(Relative(new V(-.76f,2.62f)),new V(-1.3f,.7f),interior);
        focus=V.Lerp(focus,Target+lead+rest*(1-vehicle),1-Exp(-dt*7.8f));
        float z=Lerp(38.1f,22.4f,interior);
        zoom=Lerp(zoom,Lerp(z,44+Abs(speed)*.98f,vehicle)*magnification,blend);
        float view=orbit+Lerp(13,5,Max(interior,vehicle));
        float needed=Max(Clearance(Target,view),Clearance(Target+.29f*motion,view));
        overhead=Lerp(overhead,needed,1-Exp(-dt*(needed>overhead?8:4)));
        float baseTilt=Lerp(Lerp(49,68,interior),61,vehicle);
        tilt=Lerp(baseTilt,88,overhead);
        bearing=view;
        cam.transform.rotation=Quaternion.Euler(tilt,bearing,0);
        float boom=zoom+overhead*55;
        Shader.SetGlobalFloat("_Lift",boom-zoom);
        cam.fieldOfView=2*Atan(Tan(19*Deg2Rad)*zoom/boom)*Rad2Deg;
        cam.transform.position=Ground(focus,.4f)-cam.transform.forward*boom;
        // Short, decaying shake on impacts. Scaled with the boom so it reads at any zoom.
        shake=MoveTowards(shake,0,dt*1.9f);
        if(shake>0){
            float s=shake*shake*boom*.006f;
            cam.transform.position+=cam.transform.right*(PerlinNoise(clock*31,.3f)-.5f)*s+cam.transform.up*(PerlinNoise(.7f,clock*29)-.5f)*s;
        }
        Ears();
    }
    // Snap the view to the player after a retry instead of panning across the district.
    void SnapView(){focus=Target;lead=V.zero;interior=Inside?1:0;openRoof=Inside;opacity=Inside?0:1;cafeMix=Inside?1:0;cabin=driving?1:0;}
}
