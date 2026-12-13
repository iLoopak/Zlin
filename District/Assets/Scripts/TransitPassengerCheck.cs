using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    bool passengerTest;
    int passengerRun,passengerTicks,passengerDwell,passengerShot,passengerServed,passengerTransfers;
    int passengerOut,passengerIn;
    Figure[] queueAtArrival;
    static readonly float[] passengerTimes={6.57f,4.82f,2.69f,.42f};
    static readonly string[] passengerTitles={"queue","exit","board","closed"};
    static void PassengerFailure(string reason){
        Debug.LogError("PASSENGERS "+reason);Application.Quit(2);
    }

    // Seed only the approach to each of the existing six markers. Let the
    // normal Sim drive, stop, operate the doors and move the people. Replay
    // the first stand once blocked by Vojta and once clear, with roles swapped.
    void PassengerFrames(){
        if(delay-->0)return;
        bool ceProof=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-cepkovBayCheck")>=0;
        bool castleProof=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-uZamkuFitCheck")>=0;
        if(castleProof&&castleFitFailure!=null){PassengerFailure("U Zámku 112/2: "+castleFitFailure);return;}
        if(ceProof&&ceCheckFailure!=null){PassengerFailure("Čepkov 24/2: "+ceCheckFailure);return;}
        var a=passengerBus;
        if(a==null||a.hill.stops.Length!=6||!a.rig.doorA||!a.rig.doorB){
            PassengerFailure("line 9 or sliding leaves missing");return;
        }
        if(passengerRun==8){
            int mask=0;
            foreach(var b in passengerBays)mask|=1<<b.marker;
            bool paved=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-passengerAprons")>=0;
            int ce=HasCepkovBay?1:0;
            int castle=a.hill.CastleDock?1:0;
            if(passengerServed!=63||!(mask==(57|(ce<<CepkovBayMarker)|(castle<<CastleFitMarker))&&
               passengerTransfers==6+ce+castle||!paved&&ce==0&&castle==0&&mask==33&&passengerTransfers==3)){
                PassengerFailure($"served={passengerServed}, platform mask={mask}, pairs={passengerTransfers}");return;
            }
            Debug.Log($"ROUTE PASS – line 9: six stops, {passengerTransfers} passenger pairs, blocked queue and second arrival");
            Application.Quit();return;
        }
        int i=passengerRun<6?passengerRun:0;
        bool ceRun=ceProof&&passengerRun==CepkovBayMarker,castleRun=castleProof&&passengerRun==CastleFitMarker;
        bool rejoin=ceRun||castleRun;
        bool blocked=passengerRun==6,film=passengerRun==0||passengerRun==5||rejoin;
        if(passengerTicks==0){
            float s=a.hill.stops[i];
            a.travel=s-.82f;a.since=9;a.dwell=0;a.doors=0;a.served=-1;a.Place();
            V dir=a.hill.Direction(s);
            var first=passengerBays.Find(b=>b.marker==i);
            if((i==0||i==5)&&first==null){PassengerFailure("missing platform "+outboundStops[i]);return;}
            foot=focus=blocked?first.Point(.65f,first.side):a.hill.At(s)+Right(dir)*4.95f-dir*1.35f;
            queueAtArrival=passengerBays.ConvertAll(b=>b.waiting).ToArray();
            if(film){
                Orbit(0,0,true);Orbit(Angle(-Right(dir))-5,600,false);Draw(2);
            }
            passengerDwell=passengerShot=passengerOut=passengerIn=0;
        }
        for(int tick=0;tick<24;tick++){
            if(++passengerTicks>90*(rejoin?21:13)){PassengerFailure("timeout "+outboundStops[i]);return;}
            Sim(default);
            if(film&&passengerTicks%3==0)Draw(3*Step);
            if(a.dwell>0){
                passengerDwell++;
                if(a.served!=i){PassengerFailure("wrong marker");return;}
                if(a.doors==1)passengerServed|=1<<i;
                for(int k=0;k<passengerBays.Count;k++){
                    var b=passengerBays[k];
                    if(!b.exchanging)continue;
                    V x=b.Point(b.ExitU,-b.side),q=b.Point(b.BoardU,b.side);
                    if(b.marker!=i||a.doors!=1||BusRig.Opening(a)<.99f||D(x,q)<.72f||
                        Solid(x,.31f)||Solid(q,.31f)||V.Dot(x-a.p,Right(a.d))<.55f||V.Dot(q-a.p,Right(a.d))<.55f){
                        PassengerFailure("unsafe exchange "+outboundStops[i]);return;
                    }
                    if(b.ExitU>.7f)passengerOut|=1<<k;
                    if(b.BoardU<.3f)passengerIn|=1<<k;
                }
                if(film&&passengerShot<4&&passengerTicks%3==0&&a.dwell<=passengerTimes[passengerShot]){
                    float width=a.rig.doorB.localPosition.z-a.rig.doorA.localPosition.z;
                    bool open=passengerShot is 1 or 2;
                    if(open?width<1.17f:width>.02f){PassengerFailure("leaf travel");return;}
                    foreach(var b in passengerBays)if(b.marker==i){
                        bool Posed(Figure f,V target){
                            var p=f.root.position;
                            return f.root.gameObject.activeSelf&&D(new(p.x,p.z),target)<.035f;
                        }
                        if(!Posed(b.waiting,b.Point(b.BoardU,b.side))||
                            open!=b.exiting.root.gameObject.activeSelf||
                            open&&!Posed(b.exiting,b.Point(b.ExitU,-b.side))){
                            PassengerFailure("figure not at the door or queue");return;
                        }
                    }
                    Checkpoint((i==0?"miru-":castleRun?"uzamku-":ceRun?"cepkov-":"slunecna-")+(passengerShot+1)+"-"+passengerTitles[passengerShot]);
                    passengerShot++;
                    return;
                }
            }else if(passengerDwell>0&&a.travel>a.hill.stops[i]+(castleRun?CastleFitEnd+1:ceRun?29f:.7f)){
                if(Abs(passengerDwell*Step-7)>.023f||film&&passengerShot!=4){PassengerFailure("dwell/frames");return;}
                int pairs=0;
                for(int k=0;k<passengerBays.Count;k++){
                    var b=passengerBays[k];
                    bool expected=b.marker==i&&(!blocked||b.door==RearDoor);
                    bool changed=b.waiting!=queueAtArrival[k];
                    if(b.exchanging||changed!=expected||((passengerIn&1<<k)!=0)!=expected||((passengerOut&1<<k)!=0)!=expected){
                        PassengerFailure($"run {passengerRun} bay {k}, expected transfer {expected}");return;
                    }
                    if(changed)pairs++;
                }
                if(passengerRun<6)passengerTransfers+=pairs;
                Debug.Log($"PASSENGERS run={passengerRun} {outboundStops[i]} dwell={passengerDwell*Step:F2} pairs={pairs} blocked={blocked}");
                passengerTicks=0;passengerRun++;
                if(rejoin){Draw(2);Checkpoint(castleRun?"uzamku-5-navrat":"cepkov-5-navrat");}
                return;
            }
        }
    }
}
