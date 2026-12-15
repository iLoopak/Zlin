using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly V gahEastCross=new(416.3837f,76.0189f);
    static readonly V gahEastBearing=new(0.96443802f,0.26430912f);
    static readonly V gahEastNorth=-Right(gahEastBearing);
    const float GahEastLip=1.36f,GahEastDrop=1.08f;
    static readonly bool gahEastBase=Array.IndexOf(Environment.GetCommandLineArgs(),"-gahEastBaseline")>=0;
    static readonly bool gahEastProof=Array.IndexOf(Environment.GetCommandLineArgs(),"-gahEastProof")>=0;
    bool gahEastReady;
    int gahEastCut,gahEastDashes,gahEastOld;

    static bool GahEastCurb(V a,V b,out float u,out float v,out int side){
        a-=gahEastCross;b-=gahEastCross;
        u=V.Dot(a,gahEastBearing);v=V.Dot(b,gahEastBearing);
        float q=V.Dot(a,gahEastNorth),r=V.Dot(b,gahEastNorth);
        side=q<0?0:1;
        float nominal=side==0?-4.725f:4.725f;
        return Min(u,v)<GahEastLip&&Max(u,v)>-GahEastLip&&
               Abs(q-r)<.07f&&Abs(q-nominal)<.102f&&Abs(r-nominal)<.102f;
    }

    bool BuildGahEast(V[] edges){
        if(referenceDistrict||gahEastBase)return false;
        foreach(var (x,z,h) in new (int,int,float)[]{
            (412,68,-4.3f),(416,68,-4.3f),(420,68,-4.3f),(424,68,-4.3f),
            (412,72,-4.3f),(416,72,-4.3f),(420,72,-4.4f),(424,72,-4.5f),
            (412,76,-4.3f),(416,76,-4.4f),(420,76,-4.4f),(424,76,-4.4f),
            (412,80,-4.4f),(416,80,-4.4f),(420,80,-4.4f),(424,80,-4.4f),
            (412,84,-4.3f),(416,84,-4.3f),(420,84,-4.4f),(424,84,-4.5f)
        })if(Abs(Grade(x,z)-h)>.018f)return false;
        int left=0,right=0;
        for(int i=0;i<edges.Length;i+=2){
            if(!GahEastCurb(edges[i],edges[i+1],out float a,out float b,out int side))continue;
            for(int j=0;j<9;j++){
                float s=Lerp(-GahEastLip+.011f,GahEastLip-.011f,j/8f);
                if(Min(a,b)<=s&&Max(a,b)>=s){
                    if(side==0)left|=1<<j;else right|=1<<j;
                }
            }
        }
        if(left!=511||right!=511)return false;
        return LoadKit("GahurovaEastCrossing",false);
    }

    bool DrawGahEastLip(V a,V b){
        if(!gahEastReady||!GahEastCurb(a,b,out float lo,out float hi,out _))return false;
        if(lo>hi){(a,b)=(b,a);(lo,hi)=(hi,lo);}
        V n=Right((b-a).normalized)*.095f;
        V At(float s)=>V.Lerp(a,b,InverseLerp(lo,hi,s));
        float Top(float s)=>Lerp(.104f,.168f,InverseLerp(GahEastDrop,GahEastLip,Abs(s)));
        void Taper(float from,float to){
            from=Max(lo,from);to=Min(hi,to);
            if(to<=from+.0001f)return;
            V p=At(from),q=At(to);
            float h=Top(from),k=Top(to);
            town.Triangle(Ground(p+n,h),Ground(p-n,h),Ground(q-n,k),0xb3a99b,Stone);
            town.Triangle(Ground(q-n,k),Ground(q+n,k),Ground(p+n,h),0xb3a99b,Stone);
        }
        void Original(float from,float to){
            from=Max(lo,from);to=Min(hi,to);
            if(to<=from+.0001f)return;
            V p=At(from),q=At(to);
            Trace(p,q,.94f,2);TownCurb(p,q);
        }
        Original(lo,-GahEastLip);
        Taper(-GahEastLip,-GahEastDrop);Taper(GahEastDrop,GahEastLip);
        Original(GahEastLip,hi);
        gahEastCut++;
        return true;
    }

    bool GahEastDivider(V a,V b){
        if(!gahEastReady)return true;
        float s=V.Dot(a-gahEastCross,gahEastBearing),t=V.Dot(b-gahEastCross,gahEastBearing);
        if(s< -1.56f&&s> -1.80f&&t>1.20f&&t<1.44f){
            gahEastDashes++;return false;
        }
        return true;
    }

    static readonly V[] gahEastWalk={
        new(422.7670f,60.1236f),new(418.4879f,67.6559f),gahEastCross,
        new(414.4363f,82.9898f),new(413.2844f,86.2650f)
    };
    static readonly (string name,V p,V aim,float width)[] gahEastGates={
        ("east",new(426,78.65f),new(.9644f,.2643f),6.1f),
        ("west",new(369,62.67f),new(-.966f,-.257f),6.1f),
        ("north",new(394.48f,96.5f),new(-.07f,.998f),10.2f),
        ("south",new(397.45f,43.7f),new(.04f,-.999f),7.2f)
    };
    void ReportGahEastCoverage(){
        int[,] flow=new int[4,4];int foot=0,localFoot=0,near=0,reverse=0;
        foreach(var a in crowd){
            if(a.person)foot++;
            float span=a.hill!=null||a.bus||a.boulevard?a.Span:a.length;
            int input=0,output=0;
            bool local=false;
            V p=a.At(0),junc=new(396.4466f,69.6338f);
            for(float q=.13f;q<span;q+=.13f){
                V n=a.At(q);var delta=n-p;
                if((n-junc).sqrMagnitude<35*35)local=true;
                if(!a.person&&delta.sqrMagnitude<4&&
                    ((n-junc).sqrMagnitude<41*41||(p-junc).sqrMagnitude<41*41)){
                    for(int i=0;i<gahEastGates.Length;i++){
                        var g=gahEastGates[i];
                        float u=V.Dot(p-g.p,g.aim),v=V.Dot(n-g.p,g.aim);
                        if((u<0)==(v<0)||u==v)continue;
                        var m=V.Lerp(p,n,-u/(v-u));
                        if(Abs(V.Dot(m-g.p,Right(g.aim)))>g.width)continue;
                        if(V.Dot(delta,g.aim)*Sign(a.rate)>0)output|=1<<i;else input|=1<<i;
                    }
                }
                p=n;
            }
            if(!local)continue;
            if(a.person){localFoot++;continue;}
            if(input==0||output==0){near++;continue;}
            for(int u=0;u<4;u++)for(int v=0;v<4;v++)
                if((input&(1<<u))!=0&&(output&(1<<v))!=0){
                    if(u==v)reverse++;else flow[u,v]++;
                }
        }
        for(int u=0;u<4;u++)for(int v=0;v<4;v++)
            if(flow[u,v]>0)Debug.Log($"GAH 17a route {gahEastGates[u].name}→{gahEastGates[v].name}: {flow[u,v]} motor actors.");
        Debug.Log($"GAH 17a partial motor traces={near}, opposite gates on same arm={reverse}, nearby walkers={localFoot}/{foot}; no added traffic.");
    }

    void GahEastFrames(){
        if(delay-->0)return;
        if(stage==0){
            void Fail(string why){Debug.LogError($"GAH 17a {why}");Application.Quit(2);}
            bool installed=!referenceDistrict&&!gahEastBase;
            if(gahEastReady!=installed||gahEastCut!=(installed?8:0)||gahEastDashes!=(installed?2:0)||gahEastOld!=(installed?1:0)){
                Fail($"art={gahEastReady} kerb spans={gahEastCut} crossing dashes={gahEastDashes} old crossing={gahEastOld}");return;
            }
            foreach(float side in new[]{-.53f,0,.53f})
                for(int i=1;i<gahEastWalk.Length;i++){
                    V a=gahEastWalk[i-1]+gahEastBearing*side,b=gahEastWalk[i]+gahEastBearing*side;
                    int steps=CeilToInt(D(a,b)/.12f);
                    for(int j=0;j<=steps;j++){
                        V p=V.Lerp(a,b,(float)j/steps);
                        if(Solid(p,.42f)){Fail($"landings obstructed at {p}");return;}
                    }
                }
            ReportGahEastCoverage();
            Debug.Log($"GAH 17a east art={gahEastReady}; dropped curb spans {gahEastCut}; {gahEastDashes} crossing dashes and {gahEastOld} displaced crossing removed; three 42cm-radius corridors clear.");
        }
        if(stage>=3){
            Debug.Log("ROUTE PASS – Gahurova east: aligned mark and drops only, no route or light controller change.");
            Application.Quit();return;
        }
        driving=below=false;hideHud=true;velocity=walkMotion=V.zero;
        foot=focus=stage==2?gahEastWalk[1]:gahEastWalk[^2];
        if(stage==2){
            facing=347;Orbit(0,0,true);Orbit(12,0,false);Draw(2);Checkpoint("03-vychod-volna-chuze");return;
        }
        var (label,at,h,look,g)=stage==0?
            ("01-vychod-prijezd",new V(429.75f,81.29f),1.52f,gahEastCross,.68f):
            ("02-vychod-nastup",new V(419.18f,65.85f),1.62f,new V(414.59f,82.35f),1.36f);
        Draw(2);
        var eye=Ground(at,h);
        cam.orthographic=false;cam.nearClipPlane=.075f;cam.fieldOfView=stage==0?50:53;
        cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(Ground(look,g)-eye,Vector3.up));
        Checkpoint(label);
    }
}
