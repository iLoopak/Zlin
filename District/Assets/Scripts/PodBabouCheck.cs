using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    static V PodPoint(float u,float b)=>podRoad+podFront*u+podOut*b;
    string podFailure;
    int podTick,podArrival;
    PassengerBay podExchange;
    Figure podWaiting;
    int podDriveCollisions;
    float podGap;

    // CPU chart is released before subsequent tests. Survey checks must run
    // while it is still live, and use the exact same producer as boarding.
    void PreparePodBabouAudit(){
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-podBabouCheck")<0)return;
        if(!HasPodBay||passengerBus?.hill==null){podFailure="missing bay / line 9";return;}
        podExchange=passengerBays.Find(b=>b.marker==PodBayMarker);
        var flag=Array.Find(transitStops,s=>s.id==PodBayStop);
        if(podExchange==null||flag==null||!flag.built||D(flag.mount,flag.node)>.02f){
            podFailure="wrong stop, flag was moved or unsafe exchange";return;
        }

        for(float u=-12.5f;u<=8;u+=.25f){
            if(Surface(PodPoint(u,4.55f))!=137||Surface(PodPoint(u,7.77f))!=54||
               Solid(PodPoint(u,7.77f),.35f)){
                podFailure=$"lost asphalt or walkway at {u:F2}";return;
            }
        }
        // Physical road surface is still flat across its material join. The
        // actual X/Z boundary (not raster rounding) defines the boarding gap.
        V threshold=podExchange.station+podExchange.RightSide*1.31f;
        podGap=-1;
        for(float x=.04f;x<=.75f;x+=.02f){
            if(InPodRing(threshold+podExchange.RightSide*x,podConcrete))continue;
            podGap=x;break;
        }
        if(!InPodRing(threshold,podConcrete)||podGap<.14f||podGap>.51f){
            podFailure=$"door gap {podGap:F2} m";return;
        }

        var a=passengerBus;var line=a.hill;float saved=a.travel;
        float start=line.stops[PodBayMarker],maxRise=0;
        var original=Ground(line.At(start-24));
        for(float q=-24;q<=22;q+=.25f){
            a.travel=q+start;a.Place();
            TrafficModules(a,out var bus,out _);
            Vector3 where=Ground(a.p);
            maxRise=Max(maxRise,Abs(where.y-original.y)/.25f);
            original=where;
            for(int i=0;i<8;i++){
                V p=bus.Corner(i);
                // One raster half-pixel inset avoids classifying the precise
                // edge of a tyre as sidewalk; the offline checker uses triangles.
                if(Solid(p,.082f)||Surface(V.Lerp(p,bus.p,.15f))!=137){
                    podFailure=$"blocked bus sweep {q:F2} at {p}";break;
                }
            }
            if(podFailure!=null)break;
        }
        a.travel=saved;a.Place();
        if(maxRise>.12f)podFailure=$"bus gradient {maxRise:P1}";
        if(podFailure==null)Debug.Log($"POD road, outer kerb and path clear; boarding gap {podGap:F2}m, bus grade {maxRise:P1}");
    }

    void PodBabouFrames(){
        if(delay-->0)return;
        void Failure(string why){Debug.LogError($"POD {why}");Application.Quit(2);}
        if(podFailure!=null){Failure(podFailure);return;}
        var a=passengerBus;
        var line=a.hill;
        float stop=line.stops[PodBayMarker];
        if(stage==0){
            foot=focus=PodPoint(8.7f,8.05f);velocity=V.zero;
            // Do not seed a 12 m vehicle inside unrelated ambient traffic:
            // a test teleport can create a deadlock the live route cannot.
            a.dwell=0;a.since=9;a.served=-1;a.doors=0;
            bool clear=false;
            for(float q=-22;q>=-39;q-=.8f){
                a.travel=stop+q;a.Place();
                clear=!AgentClips(a)&&!HitsRide(a.At(a.travel+7),1.42f)&&
                    !Occupied(a.At(a.travel+7),1.42f,a);
                if(clear)break;
            }
            if(!clear){Failure("no safe arrival seed");return;}
            podWaiting=podExchange.waiting;podTick=podArrival=0;
            orbit=desiredOrbit=268; magnification=1.08f; hideHud=true;
            Draw(2);Checkpoint("01-najezd");return;
        }
        if(stage<=4){
            for(int i=0;i<24;i++){
                if(++podTick>90*25){Failure($"line 9 timeout stage={stage} offset={a.travel-stop:F2} dwell={a.dwell:F2} " +
                    $"doors={a.doors} exchanges={podExchange.checkedDoor}/{podExchange.exchanging} repeats={podArrival}");return;}
                Sim(default);
                if(podTick%3==0)Draw(3*Step);
                if(a.dwell>0)podArrival++;
                if(stage==1&&podExchange.exchanging&&a.dwell<5.04f){
                    orbit=desiredOrbit=262;magnification=.76f;
                    Draw(2);Checkpoint("02-vystup");return;
                }
                if(stage==2&&podExchange.exchanging&&a.dwell<2.66f){
                    Draw(1);Checkpoint("03-nastup");return;
                }
                if(stage==3&&a.travel>stop+20.65f){
                    if(podExchange.waiting==podWaiting||podExchange.exchanging||Abs(podArrival*Step-7)>.023f){
                        Failure("boarding did not finish in the ordinary seven-second dwell");return;
                    }
                    foot=focus=PodPoint(-12.2f,7.77f);velocity=V.zero;orbit=desiredOrbit=194;magnification=1;
                    Draw(2);Checkpoint("04-chodnik");return;
                }
                if(stage==4)break;
            }
            if(stage!=4)return;
            V aim=PodPoint(8f,7.77f);
            for(int i=0;i<18;i++){
                if(++podTick>90*38){Failure($"walk blocked at {foot}");return;}
                if(D(foot,aim)<.25f){
                    car=focus=PodPoint(-9.85f,4.45f);yaw=Angle(podFront);
                    foot=car+Right(F(yaw))*1.56f;
                    Sim(new Controls{use=true});
                    if(!driving){Failure("car could not enter test bay");return;}
                    orbit=desiredOrbit=0;magnification=1;
                    podTick=0;podDriveCollisions=collisions;
                    Draw(2);Checkpoint("05-prujezd");return;
                }
                Sim(new Controls{axes=aim-foot});
            }
            return;
        }

        // Drive the wholly drivable part of the bay and merge naturally
        // back towards the ordinary lane. No position writes after entry.
        V destination=podTick<110?PodPoint(1.53f,4.49f):PodPoint(26.5f,1.42f);
        for(int i=0;i<14;i++){
            if(++podTick>90*14){Failure($"car stopped at {car}");return;}
            if(collisions!=podDriveCollisions){Failure("car hit a false curb");return;}
            if(V.Dot(car-podRoad,podFront)>16.3f){
                Debug.Log($"ROUTE PASS – Pod Babou 73/2: 7 s dwell and one exchange, {podGap:F2} m boarding gap, walkway and road-bay merge.");
                Application.Quit();return;
            }
            Sim(Drive(destination,5.4f));
        }
    }
}
