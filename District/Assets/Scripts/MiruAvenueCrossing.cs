using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly V miruZebraCentre=new(783.2429f,67.7368f);
    static readonly V miruZebraAlong=new(.92508647f,-.37975654f);
    static readonly V miruZebraNorth=-Right(miruZebraAlong);
    static readonly bool miruZebraBase=Array.IndexOf(Environment.GetCommandLineArgs(),"-miruZebraBaseline")>=0;
    static readonly bool miruZebraProof=Array.IndexOf(Environment.GetCommandLineArgs(),"-miruZebraProof")>=0;
    const float MiruLip=1.28f,MiruDrop=1.02f;
    bool miruZebraReady;
    int miruZebraEdges,miruZebraDashes,miruZebraOld;

    static bool MiruZebraEdge(V a,V b,out float u,out float v,out int side){
        a-=miruZebraCentre;b-=miruZebraCentre;
        u=V.Dot(a,miruZebraAlong);v=V.Dot(b,miruZebraAlong);
        float q=V.Dot(a,miruZebraNorth),r=V.Dot(b,miruZebraNorth);
        side=q<0?0:1;
        float nominal=side==0?-4.725f:4.725f;
        return Min(u,v)<MiruLip&&Max(u,v)>-MiruLip&&Abs(q-r)<.068f
               &&Abs(q-nominal)<.095f&&Abs(r-nominal)<.095f;
    }
    bool PrepareMiruZebra(V[] edges){
        if(referenceDistrict||miruZebraBase)return false;
        foreach(var (x,z,h) in new (int,int,float)[]{
            (776,60,-.4f),(780,60,-.3f),(784,60,-.3f),(788,60,-.2f),(792,60,-.2f),
            (776,64,-.5f),(780,64,-.6f),(784,64,-.5f),(788,64,-.3f),(792,64,-.3f),
            (776,68,-.6f),(780,68,-.6f),(784,68,-.5f),(788,68,-.5f),(792,68,-.3f),
            (776,72,-.6f),(780,72,-.6f),(784,72,-.5f),(788,72,-.4f),(792,72,-.5f),
            (776,76,-.7f),(780,76,-.6f),(784,76,-.6f),(788,76,-.6f),(792,76,-.6f)
        })if(Abs(Grade(x,z)-h)>.018f)return false;
        int left=0,right=0;
        for(int i=0;i<edges.Length;i+=2){
            if(!MiruZebraEdge(edges[i],edges[i+1],out float a,out float b,out int side))continue;
            for(int j=0;j<9;j++){
                float s=Lerp(-MiruLip+.009f,MiruLip-.009f,j/8f);
                if(Min(a,b)<=s&&Max(a,b)>=s){
                    if(side==0)left|=1<<j;else right|=1<<j;
                }
            }
        }
        // Keep the entire old crossing if either pavement or the kit has moved.
        if(left!=511||right!=511)return false;
        return LoadKit("MiruAvenueCrossing",false,miruPaintWear?WearMiruPaint:null);
    }
    bool DrawMiruZebraKerb(V a,V b){
        if(!miruZebraReady||!MiruZebraEdge(a,b,out float lo,out float hi,out _))return false;
        if(lo>hi){(a,b)=(b,a);(lo,hi)=(hi,lo);}
        V n=Right((b-a).normalized)*.095f;
        V At(float s)=>V.Lerp(a,b,InverseLerp(lo,hi,s));
        float Top(float s)=>Lerp(.104f,.168f,InverseLerp(MiruDrop,MiruLip,Abs(s)));
        void Strip(float from,float to,bool taper){
            from=Max(lo,from);to=Min(hi,to);
            if(to<=from+.0001f)return;
            V p=At(from),q=At(to);
            if(!taper){Trace(p,q,.94f,2);TownCurb(p,q);return;}
            float h=Top(from),k=Top(to);
            town.Triangle(Ground(p+n,h),Ground(p-n,h),Ground(q-n,k),0xb3a99b,Stone);
            town.Triangle(Ground(q-n,k),Ground(q+n,k),Ground(p+n,h),0xb3a99b,Stone);
        }
        Strip(lo,-MiruLip,false);Strip(-MiruLip,-MiruDrop,true);
        Strip(MiruDrop,MiruLip,true);Strip(MiruLip,hi,false);
        miruZebraEdges++;
        return true;
    }
    bool MiruZebraDivider(V a,V b){
        if(!miruZebraReady)return true;
        float s=V.Dot(a-miruZebraCentre,miruZebraAlong),t=V.Dot(b-miruZebraCentre,miruZebraAlong);
        if(s< -1.86f&&s> -2.22f&&t>.83f&&t<1.13f){
            miruZebraDashes++;return false;
        }
        return true;
    }
    static readonly V[] miruZebraWalk={
        new(788.4256f,91.6423f),new(787.1535f,77.8856f),miruZebraCentre,
        new(780.5934f,61.4070f),new(778.6092f,56.5837f),new(785.5652f,53.4952f)
    };
    void MiruZebraFrames(){
        if(delay-->0)return;
        if(stage==0){
            void Fail(string why){Debug.LogError($"MIRU ZEBRA {why}");Application.Quit(2);}
            bool installed=!referenceDistrict&&!miruZebraBase;
            if(miruZebraReady!=installed||miruZebraEdges!=(installed?8:0)||
                miruZebraDashes!=(installed?2:0)||miruZebraOld!=(installed?1:0)){
                Fail($"art={miruZebraReady} kerb spans={miruZebraEdges} dashes={miruZebraDashes} old crossing={miruZebraOld}");return;
            }
            if(miruPaintProof){
                int expected=installed&&miruPaintWear?11:0;
                if(miruWornStrokeCount!=expected||miruWornPaintTriangles!=(expected==0?0:74)){
                    Fail($"wear strokes={miruWornStrokeCount} triangles={miruWornPaintTriangles}");return;
                }
                Debug.Log($"MIRU PAINT wear={expected!=0}; {miruWornStrokeCount} marked contours, {miruWornPaintTriangles} original paint triangles, unchanged mesh bounds.");
            }
            int positions=0;
            foreach(float side in new[]{-.49f,0,.49f})
                for(int i=1;i<miruZebraWalk.Length;i++){
                    V a=miruZebraWalk[i-1]+miruZebraAlong*side,b=miruZebraWalk[i]+miruZebraAlong*side;
                    int count=CeilToInt(D(a,b)/.12f);
                    for(int j=0;j<=count;j++){
                        V p=V.Lerp(a,b,(float)j/count);
                        if(Solid(p,.42f)){Fail($"landing blocked at {p}");return;}
                        positions++;
                    }
                }
            Debug.Log($"MIRU ZEBRA art={miruZebraReady}; {miruZebraEdges} kerb spans, {miruZebraDashes} conflicting dashes, {miruZebraOld} false crossing removed; {positions} walk placements.");
        }
        if(stage>=3){
            Debug.Log("ROUTE PASS – náměstí Míru: relocated paint, two paved landings, no route or signal logic change.");
            Application.Quit();return;
        }
        driving=below=false;hideHud=true;velocity=walkMotion=V.zero;
        foot=focus=stage==2?new V(760,82.2f):miruZebraWalk[1];
        var (label,at,h,look,g)=miruPaintProof?(stage switch{
            0=>("01-miru-paint-near",miruZebraCentre-1.10f*miruZebraAlong+6.46f*miruZebraNorth,1.66f,miruZebraCentre+.9f*miruZebraNorth,.2f),
            1=>("02-miru-paint-contour",miruZebraCentre-4.9f*miruZebraAlong+6.72f*miruZebraNorth,7.15f,miruZebraCentre,.06f),
            _=>("03-miru-paint-approach",miruZebraCentre+12f*miruZebraAlong+2.55f*miruZebraNorth,1.58f,miruZebraCentre,.54f)
        }):stage switch{
            0=>("01-miru-prijezd",miruZebraCentre+12f*miruZebraAlong+2.55f*miruZebraNorth,1.58f,miruZebraCentre,.54f),
            1=>("02-miru-oba-nastupy",miruZebraCentre-4.9f*miruZebraAlong+7.82f*miruZebraNorth,7.15f,miruZebraCentre,.06f),
            _=>("03-puvodni-zebra-pryc",new V(768.75f,77.68f),5.78f,new V(760,79.7f),.08f)
        };
        Draw(2);
        var eye=Ground(at,h);
        cam.orthographic=false;cam.nearClipPlane=.075f;cam.fieldOfView=stage==0?50:58;
        cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(Ground(look,g)-eye,Vector3.up));
        Checkpoint(label);
    }
}
