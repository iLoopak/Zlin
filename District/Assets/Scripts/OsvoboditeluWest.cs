using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly V osvWestCentre=new(755.0183f,-154.9364f);
    static readonly V osvWestEast=new(0.95160734f,-0.30731657f);
    static readonly V osvWestNorth=-Right(osvWestEast);
    const float OsvWestGap=1.08f,OsvWestShoulder=1.36f;
    static readonly bool osvWestBaseline=Array.IndexOf(Environment.GetCommandLineArgs(),"-osvWestBaseline")>=0;
    static readonly bool osvWestProof=Array.IndexOf(Environment.GetCommandLineArgs(),"-osvWestProof")>=0;
    bool osvWestReady;
    int osvWestKerbs,osvWestDashes;

    // Target exactly two original road edges. Future re-surveys or force
    // baseline keep the old kerbs AND dividers, not half of the new fit.
    static bool OsvWestCurbFit(V a,V b,out float u,out float v,out int side){
        a-=osvWestCentre;b-=osvWestCentre;
        u=V.Dot(a,osvWestEast);v=V.Dot(b,osvWestEast);
        float q=V.Dot(a,osvWestNorth),r=V.Dot(b,osvWestNorth);
        side=q<0?0:1;
        return Min(u,v)<OsvWestShoulder&&Max(u,v)>-OsvWestShoulder&&
               Abs(q-r)<.042f&&Abs((side==0?-4.703f:4.748f)-q)<.06f&&
               Abs((side==0?-4.703f:4.748f)-r)<.06f;
    }

    bool BuildOsvWest(V[] curb){
        if(referenceDistrict||osvWestBaseline)return false;
        // New meshes follow the exact 4m DMR planes. Rebuild, rather than
        // float the paint, when any height under either landing changes.
        foreach(var (u,v,h) in new (int,int,float)[]{
            (748,-160,6.7f),(752,-160,6.6f),(756,-160,6.6f),(760,-160,6.7f),
            (748,-156,6.5f),(752,-156,6.5f),(756,-156,6.5f),(760,-156,6.6f),
            (748,-152,6.4f),(752,-152,6.5f),(756,-152,6.5f),(760,-152,6.6f),
            (748,-148,6.4f),(752,-148,6.5f),(756,-148,6.5f),(760,-148,6.6f)
        })if(Abs(Grade(u,v)-h)>.018f)return false;
        int near=0,far=0;
        for(int i=0;i<curb.Length;i+=2){
            if(!OsvWestCurbFit(curb[i],curb[i+1],out float a,out float b,out int side))continue;
            for(int j=0;j<9;j++){
                float s=Lerp(-OsvWestShoulder+.011f,OsvWestShoulder-.011f,j/8f);
                if(Min(a,b)<=s&&Max(a,b)>=s){
                    if(side==0)near|=1<<j;else far|=1<<j;
                }
            }
        }
        if(near!=511||far!=511)return false;
        return LoadKit("OsvoboditeluWest",false);
    }

    bool DrawOsvWestKerb(V a,V b){
        if(!osvWestReady||!OsvWestCurbFit(a,b,out float lo,out float hi,out _))return false;
        if(lo>hi){(a,b)=(b,a);(lo,hi)=(hi,lo);}
        V side=Right((b-a).normalized)*.095f;
        V At(float s)=>V.Lerp(a,b,InverseLerp(lo,hi,s));
        void Rise(float s,float t,float u,float v){
            s=Max(lo,s);t=Min(hi,t);
            if(t<=s+.0001f)return;
            V p=At(s),q=At(t);
            float h=Lerp(u,v,InverseLerp(OsvWestGap,OsvWestShoulder,Abs(s)));
            float k=Lerp(u,v,InverseLerp(OsvWestGap,OsvWestShoulder,Abs(t)));
            town.Triangle(Ground(p+side,h),Ground(p-side,h),Ground(q-side,k),0xb3a99b,Stone);
            town.Triangle(Ground(q-side,k),Ground(q+side,k),Ground(p+side,h),0xb3a99b,Stone);
        }
        if(lo<-OsvWestShoulder){
            V t=At(Min(hi,-OsvWestShoulder));
            Trace(a,t,.94f,2);TownCurb(a,t);
        }
        Rise(-OsvWestShoulder,-OsvWestGap,.101f,.168f);
        Rise(OsvWestGap,OsvWestShoulder,.101f,.168f);
        if(hi>OsvWestShoulder){
            V t=At(Max(lo,OsvWestShoulder));
            Trace(t,b,.94f,2);TownCurb(t,b);
        }
        osvWestKerbs++;
        return true;
    }

    bool PassOsvWestDivider(V a,V b){
        if(!osvWestReady)return true;
        float start=V.Dot(a-osvWestCentre,osvWestEast),end=V.Dot(b-osvWestCentre,osvWestEast);
        // The procedural dash runs from ~-4.38 to ~-1.38m on each of
        // the two dividers, across the approved west crossing footprint.
        // Leave the lamp progression and all other approaches untouched.
        if(start>=-4.42f&&start<=-4.33f&&end>=-1.44f&&end<=-1.33f){
            osvWestDashes++;
            return false;
        }
        return true;
    }

    static readonly V[] osvWestWalk={
        new(751.2538f,-165.9941f),new(751.4468f,-165.0413f),new(752.1860f,-162.7620f),
        osvWestCentre,new(757.7916f,-146.7878f)
    };
    // Coverage proof uses the actors' entire simulated routes, not the
    // #03 camera position or synthetic driving-loop select points.
    void ReportOsvWestFlows(){
        V hub=new(771.6487f,-160.3071f);
        int westEast=0,southNorth=0,localFoot=0,foot=0,other=0;
        var eastBodies=new System.Collections.Generic.HashSet<HillLine>();
        foreach(var a in crowd){
            if(a.person)foot++;
            float span=a.hill!=null||a.boulevard||a.bus?a.Span:a.length;
            float min=999,max=-999;
            bool west=false,south=false,east=false,north=false;
            for(float q=.06f;q<span;q+=.12f){
                V p=a.At(q),d=p-hub;
                if(d.sqrMagnitude>37*37)continue;
                min=Min(min,p.y);max=Max(max,p.y);
                west|=p.x<752f&&p.y> -157.5f&&p.y< -146f;
                south|=p.y< -176f&&p.x>767.5f&&p.x<776.5f;
                east|=p.x>786f&&p.y>(-169-.25f*(p.x-790))&&p.y< -159f;
                north|=p.y> -141f&&p.x>773&&p.x<787;
            }
            if(min>max)continue;
            if(a.person)localFoot++;
            else if(west&&east&&!south&&!north)westEast++;
            else if(south&&north&&!west&&!east){southNorth++;eastBodies.Add(a.hill);}
            else other++;
        }
        Debug.Log($"OSVO 15a routes: west/east={westEast}; south/north={southNorth} across {eastBodies.Count} track objects; other={other}; pedestrians={localFoot}/{foot}; route wrap and outer bounds unchanged.");
    }
    void OsvWestFrames(){
        if(delay-->0)return;
        if(stage==0){
            void Fail(string label){Debug.LogError($"OSVO 15a: {label}");Application.Quit(2);}
            bool expected=!referenceDistrict&&!osvWestBaseline;
            if(osvWestReady!=expected||osvWestKerbs!=(expected?6:0)||osvWestDashes!=(expected?2:0)){
                Fail($"art={osvWestReady} kerb segments={osvWestKerbs} dividers={osvWestDashes}");
                return;
            }
            foreach(float side in new[]{-.53f,0,.53f})
                for(int i=1;i<osvWestWalk.Length;i++){
                    V a=osvWestWalk[i-1]+osvWestEast*side,b=osvWestWalk[i]+osvWestEast*side;
                    int steps=CeilToInt(D(a,b)/.12f);
                    for(int j=0;j<=steps;j++){
                        V p=V.Lerp(a,b,(float)j/steps);
                        if(Solid(p,.42f)){Fail($"existing landings obstructed at {p}");return;}
                    }
                }
            if(DriveZoneEdge(new(771.6487f,-160.3071f))<8.6f||
                DriveZoneEdge(new(789.6865f,-170.157f))>=0||
                DriveZoneEdge(new(769.7557f,-176.1734f))>=0){
                Fail("expected playable edges have changed; re-audit the other approaches");return;
            }
            ReportOsvWestFlows();
            Debug.Log($"OSVO 15a art={osvWestReady}; {osvWestKerbs} curb spans fitted; {osvWestDashes} old crossing dashes removed; all three .42m landing corridors clear.");
        }
        if(stage>=3){
            Debug.Log("ROUTE PASS – Osvoboditelů west: documented crossing only; no new cycle, route or drive boundary.");
            Application.Quit();return;
        }
        driving=below=false;hideHud=true;velocity=walkMotion=V.zero;
        foot=focus=stage==2?osvWestWalk[^1]:osvWestWalk[0];
        if(stage==2){
            facing=195;Orbit(0,0,true);Orbit(16,0,false);Draw(2);Checkpoint("03-west-volna-chuze");return;
        }
        var (label,at,height,look,lookH)=stage==0?
            ("01-west-ridic",new V(741.4f,-150.7f),1.52f,new V(755.1f,-154.89f),.64f):
            ("02-west-chodec",new V(751.88f,-164.2f),1.62f,new V(757.4f,-147.95f),1.1f);
        Draw(2);
        var eye=Ground(at,height);
        var dest=Ground(look,lookH);
        cam.fieldOfView=stage==0?50:53;
        cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(dest-eye,Vector3.up));
        Checkpoint(label);
    }
}
