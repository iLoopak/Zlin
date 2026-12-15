using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly string[] platformArgs=Environment.GetCommandLineArgs();
    static bool PlatformSeatFlag(string flag)=>Array.IndexOf(platformArgs,"-streetTest")>=0&&Array.IndexOf(platformArgs,flag)>=0;
    static readonly bool platformSeatBaseline=PlatformSeatFlag("-platformSeatsBase");
    static readonly bool platformSeatProof=PlatformSeatFlag("-platformSeatsCheck");
    readonly List<Rect> platformSeatWalls=new(3);

    // Event furniture is curated, not mapped fixed objects. Use only a
    // level piece of the southern paving, next to 14, not the middle.
    static readonly (V p,int variant,float turn)[] platformSeatPlan={
        (new(164.85f,243.45f),0,0),
        (new(167.33f,243.45f),0,90),
        (new(166.11f,245.71f),1,0)
    };
    static readonly V platformFocus=new(166.02f,244.49f);
    static readonly Rect platformUncluttered=new(108f,247.05f,89f,23f);
    const float PlatformSeatHalf=.50f,PlatformSeatGap=.55f;

    bool PlatformSeatClear(Footprint seat){
        // Keep the approaches to the established level-traverse lane and
        // all moving agents outside the top's outline, before adding walls.
        var area=new Footprint(seat.p,V.up,seat.half+PlatformSeatGap,seat.width+PlatformSeatGap);
        if(area.Meets(platformUncluttered,out _)||ContactFor(null,area).kind!=0)return false;
        foreach(var a in crowd){
            float len=a.bus||a.boulevard?a.Span:a.length;
            float margin=a.person?.55f:a.bus?9.8f:3.3f;
            for(float q=0;q<len;q+=.4f)
                if(area.Meets(a.At(q),margin,out _))return false;
        }
        // Every quarter-metre against the semantic paving and height. Keep
        // the seats rigid, rather than warping the top on a steep stair.
        float grade=Grade(seat.p.x,seat.p.y),lo=grade,hi=grade;
        for(int i=-2;i<=2;i++)
        for(int j=-2;j<=2;j++){
            V q=seat.p+new V(i*.25f,j*.25f);
            if(Surface(q)!=54||DriveLimit(q))return false;
            float h=Grade(q.x,q.y);
            lo=Min(lo,h);hi=Max(hi,h);
        }
        return hi-lo<=.035f;
    }

    void InstallPlatformSeats(){
        if(referenceDistrict||platformSeatBaseline||chartBytes==null)return;
        var plan=new List<Footprint>(platformSeatPlan.Length);
        foreach(var (p,_,_) in platformSeatPlan){
            var seat=new Footprint(p,V.up,PlatformSeatHalf,PlatformSeatHalf);
            var aisle=new Footprint(p,V.up,PlatformSeatHalf+PlatformSeatGap,PlatformSeatHalf+PlatformSeatGap);
            if(!PlatformSeatClear(seat)||plan.Exists(other=>aisle.Meets(other,out _))){
                if(platformSeatProof)Debug.LogWarning($"PLATFORMA outside verified quiet paving at {p}; group left out.");
                return;
            }
            plan.Add(seat);
        }
        var body=new Forms();
        var shade=new Forms();
        var types=new[]{new Forms(),new Forms()};
        if(!Forms.AppendKit("PlatformSeatOchre",types[0])||!Forms.AppendKit("PlatformSeatSmoke",types[1]))return;
        var shadows=new Forms();
        shadows.Spot(0,.141f,0,1.31f,1.30f,0x151b1c,.36f);
        foreach(var (p,variant,turn) in platformSeatPlan){
            body.AppendFixture(types[variant],Ground(p,0),Quaternion.Euler(0,turn,0));
            shade.AppendFixture(shadows,P(p),Quaternion.identity,Grade);
        }
        body.Finish("14|15 • sedáky");
        shade.Finish("14|15 • sedáky • stíny",null,true);
        // As with the bicycle rack, one static contact per object. Movable
        // for event setup, not an interactive physics or seating feature.
        foreach(var (p,variant,turn) in platformSeatPlan){
            Block(p.x,p.y,2*PlatformSeatHalf,2*PlatformSeatHalf);
            platformSeatWalls.Add(walls[^1]);
            if(platformSeatProof)
                Debug.Log(FormattableString.Invariant($"PLATFORMA piece {variant} {p.x:R} {Grade(p.x,p.y):R} {p.y:R} {turn:R}"));
        }
    }

    bool PlatformSeatContacts(){
        if(platformSeatWalls.Count!=(platformSeatBaseline?0:platformSeatPlan.Length))return false;
        foreach(var rect in platformSeatWalls){
            if(walls.FindAll(w=>w==rect).Count!=1||!Solid(rect.center,.04f)||rect.Overlaps(platformUncluttered))return false;
            if(ContactFor(null,new Footprint(rect.center,V.up,.04f,.04f)).kind!=1)return false;
        }
        // The existing museum recess and its stand stay unchanged.
        if(!Solid(new V(160.35f,216.28f),.08f)||
            !CheckLanding("14|15 lávka a průchod",new(97,249.6f),new(207,249.6f))||
            !CheckLanding("14|15 průchod u muzea",new(158,241.45f),new(173,241.45f))||
            !CheckLanding("14|15 přístup ke knihovně",new(151.3f,268.1f),new(151.3f,275.6f))||
            !CheckLanding("14 stojan, nástupní strana",new(157.15f,214.82f),new(164.3f,214.82f))||
            !CheckLanding("nádraží pěší hrana",new(304.7f,263),new(307.6f,263)))return false;
        // A 1.48m aisle between modules stays walkable, including the ends.
        return CheckLanding("14|15 mezi sedáky",new(166.09f,242.0f),new(166.09f,244.37f));
    }

    void PlatformSeatFrames(){
        if(delay-->0)return;
        if(stage==0&&!PlatformSeatContacts()){
            Debug.LogError("PLATFORMA clearance, bicycle stand or physical outline changed.");
            Application.Quit(2);return;
        }
        if(stage>=2){
            Debug.Log("ROUTE PASS – Platforma seating, existing approaches and geometry.");
            Application.Quit();return;
        }
        var (name,eye,aim,h,focusH,fov)=stage==0
            ?("platforma-chodec",new V(171.0f,249.3f),platformFocus,1.90f,.83f,49f)
            :("platforma-ctvrt",new V(176.5f,257.6f),new V(162.8f,246.1f),10.75f,.88f,48f);
        foot=focus=eye;facing=Angle(aim-eye);hideHud=true;velocity=V.zero;
        Draw(2);
        Shader.SetGlobalFloat("_Lift",0);
        Vector3 position=Ground(eye,h),look=Ground(aim,focusH);
        cam.orthographic=false;cam.nearClipPlane=.075f;cam.fieldOfView=fov;
        cam.transform.SetPositionAndRotation(position,Quaternion.LookRotation(look-position));
        Debug.Log(FormattableString.Invariant($"PLATFORMA frame {name} {position.x:R} {position.y:R} {position.z:R} {look.x:R} {look.y:R} {look.z:R} {fov:R}"));
        Checkpoint(name);
    }
}
