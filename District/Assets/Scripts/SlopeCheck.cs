using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector2;

public partial class District {
    bool slopeTest;
    int slopeStep,servedStops;
    Agent lineNine;
    float slopeStart;
    V[] driveUp,driveDown;
    static readonly V[] deckWalk={new(393,318),new(393.2f,357.1f),new(391.7f,393.5f),
        new(389.2f,482),new(388.5f,502.3f),new(387,534.2f),new(388.5f,561.4f)};
    void ClimbPaths(){
        var up=new List<V>{new(385.9f,300)};
        foreach(V point in hillAxis){
            if(point.x>=640)break;
            if(D(up[^1],point)>.35f)up.Add(point);
        }
        var down=new List<V>();
        bool split=false;
        for(int i=up.Count-1;i>=0;i--){
            V p=up[i];
            if(p.x<140&&p.y>685){
                if(!split){down.AddRange(hillDown);split=true;}
            }else if(!split||D(p,down[^1])>.35f)down.Add(p);
        }
        driveUp=up.ToArray();driveDown=down.ToArray();
    }
    // Independent of the existing centre-line walk. Follow each actual
    // kerb centre out of the bridge; this used to hit the edge of the
    // playable mask despite the traffic sweep reporting no conflicts.
    bool CheckLanding(string name,params V[] route){
        for(int i=1;i<route.Length;i++){
            int steps=Mathf.CeilToInt(D(route[i-1],route[i])/.25f);
            for(int j=0;j<=steps;j++){
                V p=V.Lerp(route[i-1],route[i],(float)j/steps);
                if(!Solid(p,.38f))continue;
                Debug.LogError($"WALK {name} blocked at {p}, edge={ZoneEdge(p):F2}");
                return false;
            }
        }
        Debug.Log($"WALK {name} footway clear");
        return true;
    }
    void SlopeFrames(){
        if(villaProof){VillaFrames();return;}
        if(delay-->0)return;
        if(stage==0){
            if(!CheckLanding("south-west",new(377,330),new(377.2f,324))||
               !CheckLanding("south-east",new(393.5f,330),new(395,329.9f),new(397.5f,329.5f),new(400,327.5f),new(402,325))||
               !CheckLanding("north-west",new(370.91f,544),new(370.48f,546),new(369.41f,548),new(367.85f,550),
                             new(365.98f,552),new(363.96f,554),new(361.86f,556),new(360,558))||
               !CheckLanding("north-east",new(387.25f,544),new(387.36f,550),new(388.25f,558))){
                Application.Quit(2);return;
            }
            ClimbPaths();
            lineNine=crowd.Find(a=>a.bus&&a.hill!=null);
            if(lineNine==null || lineNine.hill.stops.Length!=6){
                Debug.LogError("SVAHY missing line 9");Application.Quit(2);return;
            }
            var service=lineNine.hill;
            for(float q=0;q<service.Length;q+=.4f){
                V p=service.At(q),dir=service.Direction(q);
                float rise=Ground(service.At(q+.4f)).y-Ground(p).y;
                if(Mathf.Abs(rise)>.16f){
                    Debug.LogError($"SVAHY discontinuous trolley grade at {p}");Application.Quit(2);return;
                }
                if(ZoneEdge(p)<9)continue;
                if(Solid(p+dir*5.7f,1.37f)||Solid(p-dir*5.7f,1.37f)){
                    Debug.LogError($"SVAHY blocked trolley overhang at {p}");Application.Quit(2);return;
                }
            }
            Debug.Log($"SVAHY line 9 {service.Length:F1} m including runouts");
            foreach(V[] path in new[]{driveUp,driveDown,deckWalk}){
                bool walk=path==deckWalk;
                float length=0;
                for(int i=1;i<path.Length;i++){
                    V a=path[i-1],b=path[i];
                    float len=D(a,b);length+=len;
                    int steps=Mathf.CeilToInt(len/.25f);
                    for(int j=0;j<=steps;j++){
                        V p=V.Lerp(a,b,j/(float)steps);
                        if(Solid(p,walk?.38f:1.07f)){
                            Debug.LogError($"SVAHY blocked {i}: {p}");
                            Application.Quit(2);return;
                        }
                    }
                }
                Debug.Log($"SVAHY static {(walk?"foot":path==driveUp?"up":"down")} {length:F1} m");
            }
            // The former edge was in the actual road. S3a intentionally
            // opens that overlap, not the nearby non-public gated service pad.
            V oldEdge=okruzniBlock?new(902,1042):new(slunecnaBlock?779:652,976);
            bool joined=stredovaDrive!=null;
            V outside=joined?new(1011.16f,1074.75f):oldEdge;
            float valleyClamp=Mathf.Abs(TerrainHeight(944,-10)-TerrainHeight(1004,-10));
            if(valleyClamp>.001f||Grade(747,989)<42||!Solid(outside,.36f)||Solid(new(638,976),1.1f)||
               (joined&&(Solid(oldEdge,.36f)||StredovaDriveEdge(outside)>=0))||
               (okruzniBlock&&(Grade(1002,1107)<42||Solid(new(892,1037),.38f)))){
                Debug.LogError("SVAHY east apron or playable edge");Application.Quit(2);return;
            }
            if(Grade(381.5f,470)-TerrainHeight(381.5f,470)<11 || !Solid(new(363,470),.36f)
               ||!Solid(new(430,470),.36f)||Grade(638,976)-Grade(140,682)<56){
                Debug.LogError("SVAHY bridge or ascent");Application.Quit(2);return;
            }
        }
        if(stage<=8){
            var v=new (string title,V p)[]{
                ("01-most",new(386,421)),("02-drevnice",new(388,467)),("03-cepkov",new(341,621)),
                ("04-pod-babou",new(88,981)),("05-okruzni",new(458,1348)),
                ("06-segment",new(493,1045)),("06b-ke-slunecne",new(493,1045)),
                ("06c-segment-vychod",new(493,1045)),("07-plan",new(500,1322))};
            // Preserve the original comparison view, then orbit from exactly
            // that position to the stop and east with the normal follow rig.
            if(stage==6)Orbit(102,0,false);
            if(stage==7)Orbit(-25,0,false);
            if(stage==8)Orbit(0,0,true);
            foot=focus=v[stage].p;atlasOpen=stage==8;Draw(2);Checkpoint(v[stage].title);return;
        }
        if(stage==9){
            atlasOpen=false;foot=focus=deckWalk[0];slopeStep=1;slopeStart=clock;stage++;return;
        }
        if(stage==13){
            // Same car pose and speed as 09-slunecna; no simulation ticks.
            Orbit(85,0,false);Draw(2);Checkpoint("09b-slunecna-vychod");return;
        }
        if(stage==11||stage==14){
            if(stage==14)Orbit(0,0,true);
            V[] route=stage==11?driveUp:driveDown;
            if(!driving){
                car=focus=route[0];yaw=Angle(route[1]-car);foot=car+Right(F(yaw))*1.72f;
                Sim(new Controls{use=true});
                if(!driving){Debug.LogError("SVAHY could not enter");Application.Quit(2);return;}
            }else{
                car=focus=route[0];yaw=Angle(route[1]-car);ride.vel=V.zero;ride.steer=0;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-hillActivity")>=0)
                hillProbe=new HillProbe(crowd.Count,car);
            slopeStep=1;slopeStart=clock;stage++;return;
        }
        for(int i=0;i<18;i++){
            if(++ticks>90*700){
                Debug.LogError($"SVAHY timeout {stage}/{slopeStep} foot={foot} car={car}");
                Application.Quit(2);return;
            }
            if(lineNine.dwell>0&&lineNine.doors==1)servedStops|=1<<lineNine.served;
            if(stage==10){
                V aim=deckWalk[slopeStep];
                if(D(foot,aim)<.3f && ++slopeStep==deckWalk.Length){
                    Debug.Log($"SVAHY walked bridge in {clock-slopeStart:F1} s");
                    Checkpoint("08-lavka");return;
                }
                Sim(new Controls{axes=deckWalk[slopeStep]-foot});
            }else{
                V[] route=stage==12?driveUp:driveDown;
                while(slopeStep<route.Length-1 && D(car,route[slopeStep])<5.1f)slopeStep++;
                float remaining=D(car,route[slopeStep]);
                if(slopeStep==route.Length-1 && remaining<2){
                    Debug.Log($"SVAHY driven to {car} in {clock-slopeStart:F1} s, contacts={collisions}");
                    if(collisions!=0){Debug.LogError("SVAHY impact");Application.Quit(2);return;}
                    if(hillProbe!=null&&!hillProbe.Report(stage==12)){
                        Debug.LogError("SVAHY activity missing");Application.Quit(2);return;
                    }
                    if(stage==12){Checkpoint("09-slunecna");return;}
                    if(servedStops!=63){
                        Debug.LogError($"SVAHY missing line 9 stops: {servedStops}");Application.Quit(2);return;
                    }
                    Debug.Log("SVAHY PASS – bridge, uphill, downhill & six trolley stops");
                    if(hillProbe!=null)Debug.Log("ROUTE PASS – Jižní Svahy street life in both directions");
                    Application.Quit();return;
                }
                Sim(Drive(route[slopeStep],remaining<12?7.2f:10.4f));
            }
            if(i%3==2){
                Draw(Step*3);
                if(hillProbe!=null&&hillProbe.Sample(this))return;
            }
        }
    }
}
