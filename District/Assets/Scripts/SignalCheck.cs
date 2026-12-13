using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    bool signalTest;
    int signalTicks,signalWaitEast,signalWaitWest,signalSeen;
    Agent signalCar,signalBus;
    bool signalSurveySampled;
    float signalOffRoadAt=float.NaN;

    // The survey chart is raw only during district construction. At runtime
    // the map keeps the baked and non-readable texture, not the 4-channel array.
    void PrepareSignalSurveyCheck(){
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-signalCheck")<0)return;
        signalSurveySampled=chartBytes!=null;
        if(!signalSurveySampled)return;
        for(float x=68;x<=128;x+=.25f)
            if(Surface(new(x,ThroughCarZ(x)))!=137){signalOffRoadAt=x;return;}
    }


    // Leave all vehicles at their normal spawns and run the actual street
    // loop. The only staging is a spectator on the pavement for the camera.
    static readonly (int tick,string title,V spectator,float bearing,float wheel)[] signalShots={
        (850,"01-Bati",new(102,-8.1f),61,440),
        (1740,"02-pozor",new(147,20.8f),-108,140),
        (2385,"03-prechod",new(117,-12.7f),78,-211),
        (2710,"04-kolona",new(105.4f,-8.4f),58,-42),
        (3340,"05-Breznicka",new(135.8f,-23.9f),0,258),
        (4005,"06-pripravit",new(147,20.8f),-108,140),
        (4260,"07-odjezd",new(147,20.8f),-108,140)
    };

    void SignalFrames(){
        if(delay-->0)return;
        void FailCheck(string reason){
            Debug.LogError($"SIGNALS step={signalTicks} {reason}");Application.Quit(2);
        }
        if(signalTicks==0){
            signalCar=crowd.Find(a=>a.boulevard&&a.row==0&&!a.patrol&&a.rate>0&&a.p.x<0);
            signalBus=crowd.Find(a=>a.bus&&a.hill==null&&a.rate<0&&a.p.x>200);
            if(referenceDistrict||signalCar==null||signalBus==null){FailCheck("missing through traffic or signal set");return;}
            if(!signalSurveySampled){FailCheck("missing raw survey sample");return;}
            if(!float.IsNaN(signalOffRoadAt)){FailCheck($"path off road at {signalOffRoadAt}");return;}
        }
        for(int tick=0;tick<27;tick++){
            Sim(default);
            ++signalTicks;
            int active=0;
            for(int i=0;i<signalLights.Length;i++){
                if(!signalLights[i]){FailCheck("missing lens bank");return;}
                if(signalLights[i].gameObject.activeSelf)active|=1<<i;
            }
            signalSeen|=active;
            if(signalStep!=signalTicks%signalCycle||active!=SignalMask(signalStep)||
               (active&mainGo)!=0&&active!=(mainGo|sideRed|walkRed)||
               (active&sideGo)!=0&&active!=(mainRed|sideGo|walkRed)||
               (active&walkGo)!=0&&active!=(mainRed|sideRed|walkGo)){
                FailCheck($"incompatible lenses {active}");return;
            }
            if(signalStep>=stopAt&&signalTicks<signalCycle){
                float east=SignalGap(signalCar),west=SignalGap(signalBus);
                if(east<-.002f||west<-.002f||signalBus.doors==1){
                    FailCheck($"crossed red or opened doors {east}/{west}");return;
                }
                if(east<.01f&&signalCar.motion.sqrMagnitude<.0001f)signalWaitEast++;
                if(west<.01f&&signalBus.motion.sqrMagnitude<.0001f)signalWaitWest++;
            }
            if(stage<signalShots.Length&&signalTicks==signalShots[stage].tick){
                var shot=signalShots[stage];
                foot=focus=shot.spectator;
                Orbit(0,0,true);Orbit(shot.bearing,shot.wheel,false);Draw(2);
                Debug.Log($"SIGNALS {shot.title} active={active} car={signalCar.p} bus={signalBus.p}");
                Checkpoint(shot.title);return;
            }
            if(signalTicks==signalCycle+5*signalHz){
                if(signalSeen!=0xff){FailCheck("missing phase");return;}
                if(signalWaitEast<10*signalHz||signalWaitWest<10*signalHz||
                   SignalGap(signalCar)>-10||SignalGap(signalBus)>-10||stage!=signalShots.Length){
                    FailCheck("short hold or failure to clear");return;
                }
                Debug.Log($"ROUTE PASS – Březnická: {signalTicks} steps, red holds {signalWaitEast}/{signalWaitWest}, both released");
                Application.Quit();return;
            }
        }
    }
}
