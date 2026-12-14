using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    string castleFitFailure;
    void PrepareCastleFitAudit(){
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-uZamkuFitCheck")<0)return;
        var a=passengerBus;
        var flag=Array.Find(transitStops,t=>t.id=="112/2");
        var bay=passengerBays.Find(t=>t.marker==CastleFitMarker);
        if(a?.hill==null||!a.hill.CastleDock||flag==null||!flag.built||D(flag.node,flag.mount)>.02f||bay==null){
            castleFitFailure="changed flag or missing safe 112/2 exchange";return;
        }

        // The curb itself is audited against the serialized road by
        // check-uzamku-fit.py, not inferred from half-metre chart pixels.
        foreach(int sign in new[]{-1,1}){
            V queue=bay.Point(1,sign);
            if(Surface(queue)!=54||Solid(queue,.34f)||GhOpen(queue,.35f)){
                castleFitFailure="queue is not on the original platform";return;
            }
        }
        float was=a.travel,s0=a.hill.stops[CastleFitMarker];
        V nearOld=a.hill.WireAt(s0+CastleFitEnd+1);
        for(float q=CastleFitStart-2;q<=CastleFitEnd+2;q+=.25f){
            a.travel=s0+q;a.Place();
            TrafficModules(a,out var bus,out _);
            V ordinary=a.hill.WireAt(a.travel),outward=Right(a.hill.WireDirection(a.travel));
            for(int i=0;i<8;i++){
                V p=bus.Corner(i);
                if(V.Dot(p-ordinary,outward)>-2.27f&&Surface(V.Lerp(p,bus.p,.15f))==137&&
                   !Solid(p,.08f)&&!GhOpen(p,.24f))continue;
                castleFitFailure=$"bus corner outside uphill lane or near an entrance at {q:F2} m / {p}";break;
            }
            if(castleFitFailure!=null)break;
        }
        a.travel=was;a.Place();
        if(D(a.hill.At(s0+CastleFitEnd+1),nearOld)>.004f)castleFitFailure="did not return to the original runout";
        if(castleFitFailure==null)Debug.Log("UZAMKU 112/2: untouched flag/queue, complete hull on uphill asphalt, all tunnel mouths clear");
    }
}
