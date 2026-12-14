using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly V ceAhead=new(-.41837f,.90828f);
    static V CePoint(float u,float b)=>ceRoad+ceAhead*u+ceOut*b;
    string ceCheckFailure;

    void PrepareCepkovBayAudit(){
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-cepkovBayCheck")<0)return;
        var a=passengerBus;
        var s=Array.Find(transitStops,t=>t.id==CepkovBayStop);
        var bay=passengerBays.Find(b=>b.marker==CepkovBayMarker);
        if(!HasCepkovBay||a?.hill==null||s==null||!s.built||D(s.node,s.mount)>.02f||bay==null){
            ceCheckFailure="missing lane 9 dock, original flag, or safe northbound exchange";return;
        }
        // Open, drivable shoulder and one connected walking side. The
        // surveyed stairs and uphill return remain beyond this platform.
        for(float u=-11.5f;u<=7;u+=.25f){
            if(Surface(CePoint(u,7.47f))!=137||Surface(CePoint(u,10.96f))!=54||
               Solid(CePoint(u,10.96f),.34f)){
                ceCheckFailure=$"lost drivable or pedestrian shoulder at {u:F2} m";return;
            }
        }
        V door=bay.station+bay.RightSide*1.31f;
        float gap=-1;
        for(float f=.04f;f<=.72f;f+=.02f)
            if(!InPodRing(door+bay.RightSide*f,ceConcrete)){gap=f;break;}
        if(!InPodRing(door,ceConcrete)||gap<.13f||gap>.58f){
            ceCheckFailure=$"boarding gap {gap:F2} m";return;
        }
        float was=a.travel,s0=a.hill.stops[CepkovBayMarker],maxRise=0;
        var last=Ground(a.hill.At(s0-29.25f));
        for(float q=-29;q<=29;q+=.25f){
            a.travel=s0+q;a.Place();
            TrafficModules(a,out var bus,out _);
            Vector3 where=Ground(a.p);
            maxRise=Max(maxRise,Abs(where.y-last.y)*4);
            last=where;
            for(int i=0;i<8;i++){
                V p=bus.Corner(i);
                if(!Solid(p,.082f)&&Surface(V.Lerp(p,bus.p,.15f))==137)continue;
                ceCheckFailure=$"bus corner outside asphalt at {q:F2} m / {p}";break;
            }
            if(ceCheckFailure!=null)break;
        }
        a.travel=was;a.Place();
        if(maxRise>.155f)ceCheckFailure=$"bus gradient {maxRise:P1}";
        if(ceCheckFailure==null)
            Debug.Log($"CEPKOV 24/2 one drivable bay; original flag and walk clear; gap {gap:F2} m; approach grade {maxRise:P1}");
    }
}
