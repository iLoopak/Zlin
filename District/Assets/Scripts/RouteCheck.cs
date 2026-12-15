using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
public partial class District {
    V routeLast; float routeStill, routeDodge;
    bool testing; int stage,ticks,delay;
    string folder; 
    bool realtime,longDrive;
    int skipSamples;
    readonly System.Collections.Generic.List<float> intervals=new();
    void ReportTimings(){
        if(!realtime || intervals.Count==0)return;
        var sorted=intervals.ToArray();System.Array.Sort(sorted);
        double total=0;foreach(float t in sorted)total+=t;
        Debug.Log($"TIMING {Screen.width}x{Screen.height} count={sorted.Length} mean={total/sorted.Length:F2}ms median={sorted[sorted.Length/2]:F2}ms p95={sorted[(int)(.95f*sorted.Length)]:F2}ms");
        File.WriteAllLines(Path.Combine(folder,"intervals-ms.txt"),intervals.ConvertAll(t=>t.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)));
    }
    void BeginTest(){
        var args=System.Environment.GetCommandLineArgs();int i=System.Array.IndexOf(args,"-streetTest");
        if(i<0)return;
        ConfigureSkylineProof(args);
        if(!skylineBench)ConfigureCapture(args);
        realtime=System.Array.IndexOf(args,"-realtime")>=0;testing=true;folder=args[i+1];Directory.CreateDirectory(folder);delay=10;
        if(skylineCheck||skylineBench||skylineMotion)return;
        if(ProspektCheck||CivicVisualCheck)return;
        if(SkolniSignalProof||osvWestProof||gahEastProof||miruZebraProof)return;
        if(ConfigureSkyWeatherProof(args))return;
        rideTransferCheck=System.Array.IndexOf(args,"-rideTransferCheck")>=0;
        cepkovRiverCheck=System.Array.IndexOf(args,"-cepkovRiverCheck")>=0;
        centreNorthCheck=System.Array.IndexOf(args,"-centreNorthCheck")>=0;
        if(rideTransferCheck||svitVergeCheck||miruFurnitureCheck||devMapWarpCheck||cepkovRiverCheck||centreNorthCheck)return;
        cycleRacksProof=System.Array.IndexOf(args,"-cycleRacksProof")>=0;
        if(cycleRacksProof||platformSeatProof)return;
        vyletniTrackCheck=VyletniArg("-vyletniTrackCheck");
        if(vyletniTrackCheck)return;
        recordEdge=System.Array.IndexOf(args,"-recordEdge")>=0;walkingTest=recordEdge||System.Array.IndexOf(args,"-walkEast")>=0;
        proof=System.Array.IndexOf(args,"-proof")>=0;
        benchmark=proof||System.Array.IndexOf(args,"-bench")>=0;
        routeFilm=System.Array.IndexOf(args,"-film")>=0;
        longDrive=southTrip=routeFilm||System.Array.IndexOf(args,"-south")>=0;
        linkTest=System.Array.IndexOf(args,"-link")>=0;
        cityLightCheck=System.Array.IndexOf(args,"-cityLightCheck")>=0;
        survey=System.Array.IndexOf(args,"-site")>=0;
        recordCast=System.Array.IndexOf(args,"-recordCast")>=0;
        checkCast=recordCast||System.Array.IndexOf(args,"-castCheck")>=0;
        driveMapMode=System.Array.IndexOf(args,"-driveMap")>=0;
        record=System.Array.IndexOf(args,"-record")>=0;
        storyCheck=System.Array.IndexOf(args,"-storyCheck")>=0;
        odvozCheck=System.Array.IndexOf(args,"-odvozCheck")>=0;
        rallyCheck=System.Array.IndexOf(args,"-barumkaCheck")>=0;
        serviceCheck=System.Array.IndexOf(args,"-nocniCheck")>=0;
        archiveCheck=System.Array.IndexOf(args,"-myckaCheck")>=0;
        missionTest=archiveCheck||serviceCheck||rallyCheck||storyCheck||odvozCheck||driveMapMode||record||System.Array.IndexOf(args,"-mission")>=0;
        impactCheck=System.Array.IndexOf(args,"-impactCheck")>=0;
        impactFlingProof=impactCheck&&System.Array.IndexOf(args,"-impactFlingFrames")>=0;
        impactActorProof=impactCheck&&System.Array.IndexOf(args,"-impactActorFrames")>=0;
        impactProof=impactCheck&&System.Array.IndexOf(args,"-impactFrames")>=0;
        contactCheck=System.Array.IndexOf(args,"-contactCheck")>=0;
        benchCheck=System.Array.IndexOf(args,"-benchCheck")>=0;benchFrames=benchCheck&&System.Array.IndexOf(args,"-benchFrames")>=0;
        benchFast=benchCheck&&System.Array.IndexOf(args,"-benchFast")>=0;
        furnitureCheck=System.Array.IndexOf(args,"-furnitureCheck")>=0;
        furnitureFrames=furnitureCheck&&System.Array.IndexOf(args,"-furnitureFrames")>=0;
        galleryCheck=System.Array.IndexOf(args,"-sidearmCheck")>=0;
        ConfigureShellCheck(args);
        civilianAudioCheck=System.Array.IndexOf(args,"-civilianAudioCheck")>=0;
        journeyCheck=System.Array.IndexOf(args,"-journeyCheck")>=0;
        if(journeyCheck)missionTest=true;
        threeQuarterCheck=System.Array.IndexOf(args,"-threeQuarterCheck")>=0;
        thirdPersonCheck=System.Array.IndexOf(args,"-thirdPersonCheck")>=0;
        if(thirdPersonCheck||threeQuarterCheck)return;
        footFeelCheck=System.Array.IndexOf(args,"-footFeelCheck")>=0;
        if(footFeelCheck||journeyCheck||shellCheck||contactFidelity||impactCheck)return;
        ConfigureAtlasCheck(args);
        slopeTest=System.Array.IndexOf(args,"-svahy")>=0;
        svahySouthProof=System.Array.IndexOf(args,"-svahySouthProof")>=0;
        slunecnaProof=System.Array.IndexOf(args,"-slunecnaProof")>=0;
        okruzniProof=System.Array.IndexOf(args,"-okruzniProof")>=0;
        vrsavaProof=System.Array.IndexOf(args,"-vrsavaProof")>=0;
        stredovaProof=System.Array.IndexOf(args,"-stredovaProof")>=0;
        transitTest=System.Array.IndexOf(args,"-transitCheck")>=0;
        passengerTest=System.Array.IndexOf(args,"-passengerCheck")>=0;
        podBabouTest=System.Array.IndexOf(args,"-podBabouCheck")>=0;
        signalTest=System.Array.IndexOf(args,"-signalCheck")>=0;
        centreTest=System.Array.IndexOf(args,"-centre")>=0;
        gahurovaCheck=System.Array.IndexOf(args,"-gahurovaCheck")>=0;
        pracePassageCheck=System.Array.IndexOf(args,"-pracePassageCheck")>=0;
        parkProof=System.Array.IndexOf(args,"-parkProof")>=0;
        shopProof=System.Array.IndexOf(args,"-shopCheck")>=0;
        shopBase=System.Array.IndexOf(args,"-shopBase")>=0;
        northTest=System.Array.IndexOf(args,"-north")>=0;
        sportovniProof=System.Array.IndexOf(args,"-sportovniProof")>=0;
        brezWalkProof=System.Array.IndexOf(args,"-brezWalkProof")>=0;
        ConfigureInteriorCheck(args);
        ConfigureTowerCheck(args);
        ConfigureDepartmentCheck(args);
        marketProbe=System.Array.IndexOf(args,"-marketProbe")>=0;
        int contacts=0;
        foreach(var a in crowd){
            float span=a.bus||a.boulevard?a.Span:a.length;
            for(float q=0;q<span;q+=.25f){
                V p=a.At(q);
                if(p.x< -124||p.x>EastLimit||p.y>NorthLimit||p.y< -169)continue;
                bool hit=HitsParcels(p,a.person?.31f:a.width);
                foreach(var wall in walls)if(Hits(p,a.person?.31f:a.width,wall)){hit=true;break;}
                if(hit){
                    if(contacts<15)Debug.LogWarning($"Static obstacle on route {crowd.IndexOf(a)} at {p}");
                    contacts++;break;
                }
            }
        }
        if(contacts>0){Debug.LogError($"Route overlaps: {contacts}");Application.Quit(2);}
        Debug.Log($"ROUTE clearance check {crowd.Count} agents, {contacts} conflicts");
    }
    void Checkpoint(string name){
        if(routeFilm){stage++;return;}
        Debug.Log($"ROUTE {name} time {clock:F1} foot {foot} car {car} heading {yaw:F1} driving {driving} cafe {Inside}");
        CaptureFrame(Path.Combine(folder,name+".png"));
        stage++;delay=4;skipSamples=3;
    }
    // Closed-loop driver issues only key states. No pose writes or traffic overrides.
    Controls Drive(V aim,float limit){
        float error=DeltaAngle(yaw+steer*Abs(steer)*6.25f,Angle(aim-car));
        var c=new Controls{axes=new(Abs(error)<.7f?0:Sign(error),speed<limit?1:0)};
        // Like a driver, hold back behind moving traffic and people instead of nudging them.
        if(speed>.3f&&Blocked(ride,car+F(yaw)*(2.4f+speed*speed/14),yaw,out var who)>=3&&who!=null)c.axes.y=speed>.8f?-1:0;
        return c;
    }
    readonly V[] walk={
        new(-7.7f,38),new(-7.7f,43.3f),new(-7.7f,36),new(-.49f,36),
        new(-.5f,78.5f),new(-.5f,92.36f),new(92,92.36f),new(110,92.36f),
        new(139.5f,92.36f),new(139.5f,77),new(86.7f,77),new(86.7f,19.3f),
        new(40,15.13f),new(40,27.5f),new(40,23.9f),new(-.5f,23.9f),new(-.5f,36),new(-13.4f,36)
    };
    float[] distance0;
    int orbitFrames;
    void RunTest(){
        if(CivicVisualCheck){CivicVisualFrames();return;}
        if(skyWeatherProof){SkyWeatherFrames();return;}
        if(cepkovRiverCheck){CepkovRiverFrames();return;}
        if(centreNorthCheck){CentreNorthFrames();return;}
        if(devMapWarpCheck){CheckDevMapWarp();return;}
        if(skylineBench){SkylineBenchFrames();return;}
        if(skylineMotion){SkylineMotionFrames();return;}
        if(skylineCheck){SkylineFrames();return;}
        if(platformSeatProof){PlatformSeatFrames();return;}
        if(cycleRacksProof){CycleRackFrames();return;}
        if(vyletniTrackCheck){VyletniTrackFrames();return;}
        if(contactFidelity){ContactFidelityFrame();return;}
        if(journeyCheck){JourneyFrames();return;}
        if(civilianAudioCheck){CheckCivilianAudio();return;}
        if(threeQuarterCheck){QuarterFrames();return;}
        if(thirdPersonCheck){ShoulderFrames();return;}
        if(footFeelCheck){FootFeelFrames();return;}
        if(shellCheck){CheckShell();return;}
        if(impactCheck){CheckImpact();return;}
        if(contactCheck){CheckContacts();return;}
        if(benchCheck){CheckBench();return;}
        if(furnitureCheck){CheckFurniture();return;}
        if(galleryCheck){CheckGallery();return;}
        if(transitTest){TransitFrames();return;}
        if(passengerTest){PassengerFrames();return;}
        if(podBabouTest){PodBabouFrames();return;}
        if(rideTransferCheck){RideTransferFrames();return;}
        if(svitVergeCheck){SvitVergeFrames();return;}
        if(miruFurnitureCheck){MiruFurnitureFrames();return;}
        if(signalTest){SignalFrames();return;}
        if(SkolniSignalProof){SkolniSignalFrames();return;}
        if(osvWestProof){OsvWestFrames();return;}
        if(gahEastProof){GahEastFrames();return;}
        if(miruZebraProof||miruPaintProof){MiruZebraFrames();return;}
        if(gahurovaCheck){GahurovaFrames();return;}
        if(ProspektCheck){ProspektFrames();return;}
        if(pracePassageCheck){PracePassageFrames();return;}
        if(stredovaProof){StredovaFrames();return;}
        if(vrsavaProof){VrsavaFrames();return;}
        if(okruzniProof){OkruzniFrames();return;}
        if(svahySouthProof){SvahySouthFrames();return;}
        if(slunecnaProof){SlunecnaFrames();return;}
        if(sportovniProof){SportovniFrames();return;}
        if(brezWalkProof){BrezWalkFrames();return;}
        if(slopeTest){SlopeFrames();return;}
        if(marketProbe){MarketFrames();return;}
        if(ParkArtFlag("-zamekForecourtProof")){CastlePavingFrames();return;}
        if(parkProof){ParkGroveFrames();return;}
        if(ParkArtFlag("-zamekShellProof")){CastleShellFrames();return;}
        if(shopProof){ShopFrames();return;}
        if(centreTest){CentreFrames();return;}
        if(northTest){NorthFrames();return;}
        if(atlasRoute){AtlasFrames();return;}
        if(interiorCheck){InteriorFrames();return;}
        if(towerCheck){TowerFrames();return;}
        if(departmentCheck){DepartmentFrames();return;}
        if(benchmark){ProfileDistrict();return;}
        if(routeFilm && delay<=0){
            if(stage>=12){Debug.Log("ROUTE PASS – drive & café");Application.Quit();return;}
            CaptureFrame(Path.Combine(folder,$"route{filmFrame++:D4}.png"));
        }
        if(walkingTest){WalkCheck();return;}
        if(linkTest){LinkTest();return;}
        if(cityLightCheck){CityLightFrames();return;}
        if(survey){SiteFrames();return;}
        if(checkCast){CastFrames();return;}
        if(missionTest){MissionFrames();return;}
        if(stage==26 && orbitFrames<210){
            ++orbitFrames;
            Orbit(orbitFrames<=120?3:0,orbitFrames<36?8:0,orbitFrames==135);
            Draw(1/60f);
            if(orbitFrames%30==0)CaptureFrame(Path.Combine(folder,"orbit"+orbitFrames+".png"));
            return;
        }
        if(delay-->0)return;
        int steps=routeFilm?3:18;
        if(realtime){
            if(skipSamples>0)skipSamples--;else if(clock>2 && stage<=11)intervals.Add(Time.unscaledDeltaTime*1000);
            accumulator+=Min(.09f,Time.unscaledDeltaTime);
            steps=FloorToInt(accumulator/Step);accumulator-=steps*Step;
        }
        for(int i=0;i<steps;i++){
            if(stage==98){Application.Quit(2);return;} if(++ticks>90*(longDrive?262:195)){Debug.LogError($"ROUTE STUCK {stage} {foot} {car} {yaw}");CaptureFrame(Path.Combine(folder,"stuck.png"));stage=98;delay=6;return;}
            var c=new Controls();
            switch(stage){
                case 0: distance0=crowd.ConvertAll(a=>a.travel).ToArray();Checkpoint("00-spawn");return;
                case 1:
                    if(NearCar){c.use=true;Sim(c);Draw(Step);Checkpoint("01-enter");return;}
                    c.axes=new(foot.x> -20?-1:0,foot.x< -19.2f?-1:0);break;
                case 2:
                    if(car.x> -4){Checkpoint("02-approach");return;}
                    c=car.y>25.4f?Drive(new(-21.1f,21.8f),4):Drive(new(car.x+4,22.15f),5.4f);break;
                case 3:
                    if(car.y<8.6f){Checkpoint("03-turn");return;}
                    c=Drive(new(-.58f,car.y-4),5);break;
                case 4:
                    if(southTrip){c=SouthDrive();break;}
                    if(car.x< -87.8f){Checkpoint("04-west");return;}
                    c=Drive(new(car.x-4,Street(car.x-4)+4.8f),car.x> -12||car.x< -76?5.3f:10);break;
                case 5:
                    if(car.y>19.5f){Checkpoint("05-atlas");return;}
                    c=Drive(new(-90.7f,car.y+4),5);break;
                case 6:
                    if(car.x< -24.4f)c=Drive(new(car.x+4,car.x< -62?22.94f:22.3f),car.x< -82||car.x> -36?5:8);
                    else if(car.y<27.8f-speed*speed/40)c=Drive(new(-21.1f,car.y+3.4f),4);
                    else c.brake=true;
                    if(c.brake&&speed==0){Checkpoint("06-park");return;}break;
                case 7: c.use=true;Sim(c);Draw(Step);if(!driving)Checkpoint("07-exit");return;
                case 8:case 9:case 10:case 11:
                    V goal=stage==8?new(-7.7f,37.7f):stage==9?new(-7.7f,43.1f):stage==10?new(-7.7f,36):new(-13,36);
                    if(D(foot,goal)<.22f && (stage!=9||Inside) && (stage!=10||!Inside)){
                        Checkpoint(stage==9?"09-cafe":stage==11?"11-return":"step"+stage);return;
                    }
                    var v=goal-foot;
                    c.axes=new(Abs(v.x)>.15f?Sign(v.x):0,Abs(v.y)>.15f?Sign(v.y):0);
                    // A walker waiting for the player can deadlock a straight walk; step around it like a player would.
                    if(D(foot,routeLast)>.004f){routeLast=foot;routeStill=0;}else if((routeStill+=Step)>.6f)routeDodge=.7f;
                    if(routeDodge>0){routeDodge-=Step;c.axes=new V(-v.normalized.y,v.normalized.x);if(routeDodge<=0)routeStill=0;}
                    break;
                default:
                    if(stage==12&&intervals.Count>0){ReportTimings();intervals.Clear();}
                    if(stage-12>=walk.Length){
                        int moving=0;
                        for(int j=0;j<crowd.Count;j++)if(Abs(crowd[j].travel-distance0[j])>5)moving++;
                        Debug.Log($"MOVEMENT {moving} / {crowd.Count} travelled over 5 m");
                        if(moving<crowd.Count){Application.Quit(2);return;}
                        Debug.Log("ROUTE PASS");Application.Quit();return;
                    }
                    var to=walk[stage-12]-foot;
                    if(to.magnitude<.28f){
                        if((stage==13&&!Inside)||(stage==14&&Inside))throw new System.Exception("Threshold check failed");
                        Checkpoint(stage==13?"13-cafe-again":stage==14?"14-out":stage==18?"18-street":"walk"+stage);return;
                    }
                    c.shift=stage>=17&&stage<=24&&to.magnitude>1.3f;
                    c.axes=new(Abs(to.x)>.19f?Sign(to.x):0,Abs(to.y)>.19f?Sign(to.y):0);
                    if(stage==24)c.axes.y=Abs(15.6f+(foot.x-45.5f)*.088f-foot.y)>.16f?Sign(15.6f+(foot.x-45.5f)*.088f-foot.y):0;
                    break;
            }
            Sim(c);if(!realtime&&i%3==2)Draw(3*Step);
        }
        if(realtime)Draw(steps*Step);
    }
}
