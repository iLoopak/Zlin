using System;
using System.Collections.Generic;
using UnityEngine;
using static Forms;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    // Existing OSM 55971411, first segment only. The shared mouth is on
    // Výletní; the other node is the end of the packed footway 55971387.
    static readonly V TrackMouth=new(233.9983f,570.2622f),TrackPathEnd=new(238.9831f,582.0773f);
    const float TrackMouthHalf=.99f,TrackMiddleHalf=1.03f,TrackPathHalf=.875f;
    static readonly V[] TrackRim=MakeTrackRim();
    bool vyletniTrackCheck;
    int vyletniSoilFaces;
    double vyletniSoilArea;

    static bool VyletniArg(string name)=>Array.IndexOf(Environment.GetCommandLineArgs(),name)>=0;
    static V[] MakeTrackRim(){
        V right=Right((TrackPathEnd-TrackMouth).normalized),mid=(TrackMouth+TrackPathEnd)*.5f;
        return new[]{TrackMouth-right*TrackMouthHalf,mid-right*TrackMiddleHalf,TrackPathEnd-right*TrackPathHalf,
            TrackPathEnd+right*TrackPathHalf,mid+right*TrackMiddleHalf,TrackMouth+right*TrackMouthHalf};
    }
    static double TrackSide(V a,V b,V p)=>(b.x-(double)a.x)*(p.y-(double)a.y)-(b.y-(double)a.y)*(p.x-(double)a.x);
    static void CutTrackFace(List<V> source,V a,V b,List<V> inside,List<V> outside){
        V u=source[^1];double su=TrackSide(a,b,u);
        foreach(V v in source){
            double sv=TrackSide(a,b,v);
            if((sv>0)!=(su>0)){
                double f=su/(su-sv);
                V cut=new((float)(u.x+(v.x-(double)u.x)*f),(float)(u.y+(v.y-(double)u.y)*f));
                inside.Add(cut);outside.Add(cut);
            }
            (sv>0?outside:inside).Add(v);
            u=v;su=sv;
        }
    }
    static double TrackArea(List<V> ring){
        double area=0;
        for(int i=1;i+1<ring.Count;i++)area-=TrackSide(ring[0],ring[i],ring[i+1])*.5;
        return area;
    }
    static readonly Func<V,int> VyletniDirt=p=>TrailBlend(0x736854,0x938872,Grain(p,.55f));

    // Split only stock grass in its existing 4m DMR triangles: no overlay,
    // new draw pass, depth offset, curb cuts, or write to collision/chart.
    bool DressVyletniGrass(Forms ground,V a,V b,V c,int originalInk){
        if(Max(a.x,Max(b.x,c.x))<233||Min(a.x,Min(b.x,c.x))>240||
            Max(a.y,Max(b.y,c.y))<569||Min(a.y,Min(b.y,c.y))>583)return false;
        var core=new List<V>{a,b,c};var rests=new List<List<V>>(TrackRim.Length);
        for(int i=0;i<TrackRim.Length;i++){
            var kept=new List<V>(core.Count+2);var rest=new List<V>(core.Count+2);
            CutTrackFace(core,TrackRim[i],TrackRim[(i+1)%TrackRim.Length],kept,rest);
            if(kept.Count<3)return false;
            if(rest.Count>=3)rests.Add(rest);
            core=kept;
        }
        double area=TrackArea(core);
        if(area<.000003)return false;
        void Emit(List<V> points,bool soil){
            for(int i=1;i+1<points.Count;i++){
                V p=points[0],q=points[i],r=points[i+1];
                if(TrackSide(p,q,r)>=-.000006)continue;
                if(soil){ground.TrailFacet(Ground(p),Ground(q),Ground(r),TrailDuff,VyletniDirt);vyletniSoilFaces++;}
                else ground.Triangle(Ground(p),Ground(q),Ground(r),originalInk,Grass);
            }
        }
        Emit(core,true);
        foreach(var rest in rests)Emit(rest,false);
        vyletniSoilArea+=area;
        return true;
    }

    void VyletniTrackFrames(){
        if(delay-->0)return;
        bool dressed=!VyletniArg("-vyletniOriginal")&&!referenceDistrict;
        if(dressed ? vyletniSoilFaces<6||vyletniSoilArea<17.58||vyletniSoilArea>17.61 : vyletniSoilFaces!=0){
            Debug.LogError($"VYLETNI: missing or oversized survey surface: {vyletniSoilFaces} tri, {vyletniSoilArea:F4} m².");
            Application.Quit(2);return;
        }
        if(stage>=3){
            // Same samples reported for both render modes; no permissive checks
            // to explain away a changed collision or exposed driving boundary.
            uint state=2166136261;
            void MixState(int value)=>state=unchecked((state^(uint)value)*16777619);
            V cross=Right((TrackPathEnd-TrackMouth).normalized);
            for(int i=0;i<=52;i++)for(int j=-1;j<=1;j++){
                V p=V.Lerp(TrackMouth,TrackPathEnd,i/52f)+j*.82f*cross;
                MixState(BitConverter.SingleToInt32Bits(Grade(p.x,p.y)));
                MixState(Solid(p,.32f)?1:0);MixState(DriveLimit(p)?1:0);
            }
            MixState(walls.Count);MixState(crowd.Count);
            Debug.Log($"ROUTE PASS – VYLETNI {vyletniSoilFaces} soil tri · {vyletniSoilArea:F4} m² · fixed 159 terrain/foot/drive samples {state:x8}.");
            Application.Quit();return;
        }
        var (name,eye,height,target,aimLift)=stage switch{
            0=>("01-ze-stezky-oko",new V(242.4f,581.5f),1.62f,new V(235.46f,575.0f),.08f),
            1=>("02-od-vyletni-oko",new V(228.8f,573.4f),1.54f,new V(238.62f,580.43f),.19f),
            _=>("03-obe-napojeni",new V(224.75f,580.3f),7.8f,new V(236.66f,576.2f),.07f)
        };
        driving=below=false;foot=focus=new V(241,581);velocity=walkMotion=V.zero;hideHud=true;
        Draw(1);
        Vector3 position=Ground(eye,height),aim=Ground(target,aimLift);
        cam.fieldOfView=53;
        cam.transform.SetPositionAndRotation(position,Quaternion.LookRotation(aim-position,Vector3.up));
        Checkpoint(name);
    }
}
