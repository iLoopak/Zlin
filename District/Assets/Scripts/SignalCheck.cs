using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    bool signalTest;
    int signalTicks,signalWaitEast,signalWaitWest,signalSeen;
    Agent signalCar,signalBus;
    const int signalRoad=137,signalPaving=54;
    bool signalSurveySampled;
    string signalSurveyError;

    // Sample the original semantic chart while it is still CPU-readable,
    // before BakeChart releases it. Don't infer substrate from display ink.
    void PrepareSignalSurveyCheck(){
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-signalCheck")<0)return;
        signalSurveySampled=chartBytes!=null;
        if(!signalSurveySampled)return;
        bool On(V at,int expected,string role){
            int found=Surface(at);
            if(found==expected)return true;
            signalSurveyError=$"{role} {at}: chart {found}, expected {expected}";
            return false;
        }
        for(float x=68;x<=128;x+=.25f)
            if(!On(new(x,ThroughCarZ(x)),signalRoad,"car path"))return;
        // Both approaches remain off the road. Sample their stable interiors
        // (the map is 0.5 m/px, not a subpixel replacement for the mesh test).
        foreach(V point in new V[]{new(98,-14.75f),new(103.18f,-14.18f),new(103.18f,-12.75f),
                    new(108,-13.6f),new(115.5f,-13.35f),new(138.9f,-13.8f),
                    new(142.6f,-14.16f),new(151.19f,-16.08f),new(151.18f,-14.98f),new(160,-18.95f)})
            if(!On(point,signalPaving,"cycle lane or adjoining footway"))return;
        foreach(V point in new V[]{new(120,-14.61f),new(127,-16.13f),new(134,-14.61f),new(135,-16.13f)})
            if(!On(point,signalRoad,"cycle road crossing"))return;
        foreach(var (a,b) in breznickaBars)
            for(int i=0;i<=8;i++)
                if(!On(V.Lerp(a,b,.10f+.8f*i/8f),signalRoad,"vehicle stop bar"))return;
        // Vehicle posts stay outside the carriageway rather than behind
        // paint on the travel lane. Keep the two real head positions, not
        // a phase model of the city; the median's index is 50.
        if(!On(new(109,-7),27,"east signal verge")||
           !On(new(140,10.3f),50,"west signal refuge")||
           !On(new(141,19.2f),27,"west signal verge")||
           !On(new(137.1f,-17.35f),27,"side signal verge"))return;
        foreach(var (post,wait) in new[]{BrezWalkWest,BrezWalkEast}){
            if(!On(post,signalPaving,"pedestrian signal base")||
               !On(wait,signalPaving,"pedestrian waiting point")||
               !On(post+(wait-post).normalized*.258f,signalPaving,"pedestrian call box"))return;
        }
        Debug.Log("SIGNALS raw chart: through lane, two cycle landings, road crossing, three stop bars, four vehicle and two walk posts OK");
    }

    static bool NoseBehindSignalBar(Agent a,int bar){
        var (left,right)=breznickaBars[bar];
        V edge=right-left;
        V offset=a.p+a.d*a.half-left;
        float along=V.Dot(offset,edge)/edge.sqrMagnitude;
        float room=V.Dot(offset,Right(edge.normalized))*(bar==0?-1:1);
        return along>.02f&&along<.98f&&room>.22f&&room<1.7f;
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
            if(signalSurveyError!=null){FailCheck(signalSurveyError);return;}
            if(!districtKit){FailCheck("missing DistrictKit; cycle pavement and paint fell back");return;}
            if(!BrezSplitPaintCheck()){FailCheck($"splitter fit {brezSplitRestored}; chart cells {brezSplitChartPixels}");return;}
            Debug.Log($"SIGNALS detached patch restored to road={brezSplitRestored}, {brezSplitChartPixels} display pixels, no semantic or collision change.");
            // Probe permanent obstacles only, not a random vehicle passing
            // the crossing at the moment this test starts.
            bool Clear(string role,V[] axis){
                for(int j=1;j<axis.Length;j++){
                    V a=axis[j-1],b=axis[j];
                    int n=Max(1,CeilToInt(D(a,b)*10));
                    for(int i=0;i<=n;i++){
                        V p=V.Lerp(a,b,(float)i/n);
                        if(Solid(p,.42f)){FailCheck("blocked "+role+" "+p);return false;}
                    }
                }
                return true;
            }
            if(!Clear("pedestrian crossing",new V[]{new(115,-12.25f),new(116,-12.35f),BrezWalkWest.wait,
                    new(118.365f,-12.525f),new(128.55f,-12.775f),new(138.55f,-13.12f),BrezWalkEast.wait,
                    new(140.15f,-13.02f),new(140.55f,-12.92f),new(141,-12.79f),new(141.85f,-12.66f)})||
               !Clear("cycle crossing",new V[]{new(116,-15.08f),new(117.17f,-15.21f),
                    new(137.89f,-15.34f),new(140,-14.67f),new(142.501f,-14.1224f)}))return;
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
                if(east<.01f&&signalCar.motion.sqrMagnitude<.0001f){
                    if(!NoseBehindSignalBar(signalCar,0)){FailCheck("car's nose misses its painted bar");return;}
                    signalWaitEast++;
                }
                if(west<.01f&&signalBus.motion.sqrMagnitude<.0001f){
                    if(!NoseBehindSignalBar(signalBus,1)){FailCheck("trolley's nose misses its painted bar");return;}
                    signalWaitWest++;
                }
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
