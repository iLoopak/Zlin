using UnityEngine;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

// Scripted play-test of „Poslední rozvoz“ in the real build. Like RouteCheck it only feeds
// Controls into Sim(): run 1 café → handoff, quick retry, run 3 with a wrecked car finished
// on foot, free roam, then Pozornost up to the patrol and back down by calm driving.
// -record writes an uncut 30 fps clip of run 1 with the game's own audio (AudioRenderer).
public partial class District {
    bool missionTest,driveMapMode,record;
    IEnumerator<Controls> script;
    int failures,frame;
    float scriptStarted;
    readonly List<float> recorded=new();
    bool recording;

    void Expect(bool ok,string what){
        Debug.Log($"CHECK {(ok?"ok  ":"FAIL")} {what}");
        if(!ok)failures++;
    }
    bool frameEnd;int holdFrames; // ScreenCapture writes a later frame, so the script waits for it
    void Snap(string name){StartCoroutine(SnapAtEnd(Path.Combine(folder,name+".png")));Note($"SNAP {name} t={clock:F1}");frameEnd=true;holdFrames=1;}

    void MissionFrames(){
        if(driveMapMode){DriveMap();return;}
        if(script==null){
            if(soundOn&&bakeDone<bakeTotal&&Time.realtimeSinceStartup-bakeStarted<40){Draw(1/60f);Mix(1/60f);return;}
            script=(journeyCheck?StoryJourneyScript():archiveCheck?ArchiveScript():serviceCheck?ServiceScript():rallyCheck?RallyScript():odvozCheck?OdvozScript():storyCheck?RanniScript():Script()).GetEnumerator();scriptStarted=Time.realtimeSinceStartup;
            if(record)StartCoroutine(Recorder());
        }
        int steps=record?3:realtime?Max(1,RoundToInt(Min(.09f,Time.unscaledDeltaTime)/Step)):8;
        if(holdFrames>0&&!frameEnd&&!record){holdFrames--;Draw(0);Mix(Time.unscaledDeltaTime);return;}
        int done=0;
        while(done<steps){
            if(!script.MoveNext()){Finish();return;}
            Sim(script.Current);done++;
            if(frameEnd){frameEnd=false;break;}
        }
        Draw(done*Step);Mix(done*Step);
    }
    void Finish(){
        if(journeyCheck){FinishJourney();return;}
        Debug.Log($"AUDIO {guard?.Report()}");
        if(record){recording=false;WriteWav(Path.Combine(folder,"clip.wav"));}
        if(KilnCheck)Debug.Log(failures==0?"KOTELNA PASS":$"KOTELNA FAIL {failures}");
        if(StoryGuideCheck)Debug.Log(failures==0?"GUIDE PASS":$"GUIDE FAIL {failures}");
        if(archiveCheck)Debug.Log(failures==0?"MYCKA PASS":$"MYCKA FAIL {failures}");
        if(serviceCheck)Debug.Log(failures==0?"NOCNI PASS":$"NOCNI FAIL {failures}");
        if(rallyCheck)Debug.Log(failures==0?"BARUMKA PASS":$"BARUMKA FAIL {failures}");
        if(odvozCheck)Debug.Log(failures==0?"ODVOZ PASS":$"ODVOZ FAIL {failures}");
        if(storyCheck)Debug.Log(failures==0?"RANNI PASS":$"RANNI FAIL {failures}");
        Debug.Log(failures==0?"MISSION PASS":$"MISSION FAIL {failures}");
        Debug.Log($"MISSION script took {Time.realtimeSinceStartup-scriptStarted:F0}s real, {clock:F0}s game");
        Application.Quit(failures==0?0:2);
        script=null;testing=false;enabled=false;
    }

    // ---- building blocks -------------------------------------------------------------------
    IEnumerable<Controls> Idle(float seconds,bool brake=false){
        for(float t=0;t<seconds;t+=Step)yield return new Controls{brake=brake};
    }
    IEnumerable<Controls> Press(){yield return new Controls{use=true};yield return new Controls();}
    IEnumerable<Controls> WalkTo(V goal,bool run=false,float within=.25f,float limit=60){
        V last=foot,dodgeDir=V.zero;float still=0,dodgeFor=0;int dodges=0;
        for(float t=0;D(foot,goal)>within;t+=Step){
            if(t>limit){Expect(false,$"walk to {goal} (stuck at {foot})");yield break;}
            var v=goal-foot;
            var axes=new V(Abs(v.x)>.12f?Sign(v.x):0,Abs(v.y)>.12f?Sign(v.y):0);
            if(dodgeFor>0){dodgeFor-=Step;axes=dodgeDir;}
            else{
                still=D(foot,last)<.004f?still+Step:0;
                // Blocked by a lamp, a wreck or a pedestrian: side-step, alternating sides, then retry.
                if(still>.35f){
                    V n=v.normalized,perp=dodges%2==0?new V(-n.y,n.x):new V(n.y,-n.x);
                    dodgeDir=new V(Round(perp.x),Round(perp.y));if(dodgeDir==V.zero)dodgeDir=new V(Sign(perp.x),0);
                    dodgeFor=.45f+.3f*(dodges/2);dodges++;still=0;
                }
            }
            last=foot;
            yield return new Controls{axes=axes,shift=run};
        }
    }
    IEnumerable<Controls> WalkPath(bool run,params V[] path){foreach(var p in path)foreach(var c in WalkTo(p,run))yield return c;}
    IEnumerable<Controls> DriveTo(V goal,float limit,float within=2.6f,float timeout=40){
        for(float t=0;D(car,goal)>within;t+=Step){
            if(t>timeout){Expect(false,$"drive to {goal} (stuck at {car}, health {ride.health:F0})");yield break;}
            var c=Drive(goal,limit);
            if(speed>limit+1.5f)c.axes.y=-1;
            yield return c;
        }
    }
    IEnumerable<Controls> DrivePath(float limit,params V[] path){foreach(var p in path)foreach(var c in DriveTo(p,limit))yield return c;}
    IEnumerable<Controls> Halt(){
        for(float t=0;Abs(speed)>.05f&&t<6;t+=Step)yield return new Controls{brake=true};
        foreach(var c in Idle(.3f,true))yield return c;
    }
    IEnumerable<Controls> Enter(){
        foreach(var c in Press())yield return c;
        foreach(var c in Idle(1.7f))yield return c;
    }
    IEnumerable<Controls> Leave(){
        foreach(var c in Halt())yield return c;
        foreach(var c in Press())yield return c;
        foreach(var c in Idle(.8f))yield return c;
    }

    // Waypoints follow the real carriageways: parking aisle, the alley to Tř. T. Bati, east
    // in the eastbound lane, north past the Dvacátá junction, J. A. Bati to the empty bay at 12.
    static readonly (V p,float limit)[] toTwelve={
        (new(-17.3f,23.4f),4),(new(-4.5f,22.2f),7),(new(-.6f,16),5),(new(-.6f,7),5),(new(10,-2.8f),6),
        (new(60,-1.2f),12.5f),(new(89,1.4f),11),(new(100.5f,10),6),(new(102,40),11),(new(103,73),10),
        (new(111,81.6f),6),(new(140,81.8f),10)};
    IEnumerable<Controls> Route(float boost){
        foreach(var c in DriveTo(new V(ride.p.x,23.2f),3.5f))yield return c;
        foreach(var w in toTwelve)foreach(var c in DriveTo(w.p,w.limit*boost))yield return c;
        // Turn in before x=152.4 so even the long estate clears the next parked bumper.
        foreach(var c in DriveTo(new V(149.2f,82.6f),4.5f,1.2f))yield return c;
        foreach(var c in DriveTo(new V(152f,84.3f),3,1))yield return c;
        foreach(var c in DriveTo(new V(153.03f,86.6f),2.5f,.9f))yield return c;
        foreach(var c in DriveTo(new V(153.03f,89),2,.7f,15))yield return c;
    }
    IEnumerable<Controls> Script(){
        if(KilnCheck){
            foreach(var c in KilnScript())yield return c;
            yield break;
        }
        if(StoryGuideCheck){
            foreach(var c in StoryGuideScript())yield return c;
            yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-trafficTakeoverCheck")>=0){
            foreach(var c in TrafficTakeoverScript())yield return c;
            yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-carCheck")>=0){
            foreach(var c in StreetCarScript())yield return c;
            yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-passportCheck")>=0){
            foreach(var c in PassportScript())yield return c;
            yield break;
        }
        // Free roam first: the counter is the only way in.
        Expect(job==Job.None,"starts in free roam");
        foreach(var c in WalkPath(false,new V(-7.7f,38),new V(-7.7f,43.6f),new V(-12.6f,44.1f),counter))yield return c;
        Expect(AtCounter,"counter prompt available inside café");
        foreach(var c in Idle(.4f))yield return c;
        Snap("m00-counter");
        int beds=Playing("amb.cafe")+Playing("amb.street");
        for(int run=1;run<=3;run++){
            if(run==1){foreach(var c in Press())yield return c;}
            Expect(job==Job.Active&&carrying,$"run {run}: parcel picked up");
            foreach(var c in Idle(.6f))yield return c;
            Expect(cafeMix>.5f,$"run {run}: café room tone up inside ({cafeMix:F2})");
            Expect(Playing("cue.start")<=1,$"run {run}: mission cue never stacks");
            if(run<=2)Snap($"m{run}1-parcel");
            var target=rides[run==2?1:2];
            float side=target.p.x<-21?1.45f:1.75f;
            foreach(var c in WalkPath(false,new V(-7.7f,44),new V(-7.7f,38.4f),new V(-19.6f,36.3f),new V(-19.6f,31),new V(target.p.x+side,31),new V(target.p.x+side,28.2f)))yield return c;
            Expect(cafeMix<.1f,$"run {run}: street ambience back outside ({cafeMix:F2})");
            Expect(NearRide()==target,$"run {run}: next to {target.label}");
            foreach(var c in Enter())yield return c;
            Expect(driving&&ride==target&&parcelIn==target,$"run {run}: parcel loaded into {target.label}");
            Expect(Playing("radio.night")==1,$"run {run}: exactly one radio source");
            foreach(var c in Idle(1.2f))yield return c;
            Expect(radioOn>.3f,$"run {run}: radio fades in inside the car ({radioOn:F2})");
            Expect(!cue.s.isPlaying||duck<.9f,$"run {run}: radio ducked while the cue plays ({duck:F2})");
            if(run<=2)Snap($"m{run}2-car");
            if(run==3){
                // Wreck the estate against the south face of building 21, then finish on foot.
                foreach(var c in DrivePath(6,new V(-17.3f,23.4f),new V(-4.5f,22.2f),new V(12,23.6f)))yield return c;
                for(int hit=0;hit<10&&ride.Alive;hit++){
                    foreach(var c in DriveTo(new V(15,23.5f),5,1.8f,15))yield return c;
                    foreach(var c in Ram(new V(15,46),15))yield return c;
                    foreach(var c in Idle(.4f,true))yield return c;
                    Note($"MISSION wreck attempt {hit} health {ride.health:F0}");
                    for(float t=0;t<1.4f;t+=Step)yield return new Controls{axes=new(0,-1)};
                }
                Expect(!ride.Alive,$"run 3: estate wrecked (health {ride.health:F0})");
                foreach(var c in Idle(1.5f,true))yield return c;
                Snap("m32-wrecked");
                foreach(var c in Leave())yield return c;
                Expect(!driving&&carrying,"run 3: parcel back in hand after leaving the wreck");
                foreach(var c in Enter())yield return c;
                Expect(driving&&engineOn<.05f,"run 3: wrecked engine does not start");
                foreach(var c in Idle(1))yield return c;
                foreach(var c in Leave())yield return c;
                foreach(var c in WalkPath(false,new V(foot.x,33.6f),new V(95,33.6f),new V(95,78),new V(95,92.5f),new V(143.5f,92.5f),doorway+new V(-.9f,-.1f)))yield return c;
            }else{
                foreach(var c in Route(run==1?1:1.12f))yield return c;
                foreach(var c in Halt())yield return c;
                if(run==1)Snap("m13-bay");
                foreach(var c in Leave())yield return c;
                Expect(!driving&&carrying,$"run {run}: carrying parcel on foot");
                if(!AtDoorway)foreach(var c in WalkTo(doorway+new V(-.9f,-.1f)))yield return c;
            }
            Expect(AtDoorway,$"run {run}: handoff prompt at building 12 doorway");
            if(run<=2)Snap($"m{run}4-doorway");
            foreach(var c in Press())yield return c;
            Expect(job==Job.Results,$"run {run}: results screen");
            foreach(var c in Idle(2.2f))yield return c;
            Snap($"m{run}5-results");
            Note($"MISSION result run {run}: time {last.time:F1}s ({last.timeStars}* +{last.timeTip}), car {last.health:F0}% ({last.carStars}* +{last.carTip}), hits {last.hits}");
            if(run==3)Expect(last.health==0&&last.carStars==0&&last.timeStars>=1,"run 3: wreck scored apart from the clock");
            Expect(Playing("cue.done")<=1,$"run {run}: done cue plays once");
            if(run<3){
                BeginJob(true); // the R key on the results screen
                yield return new Controls();
                Expect(job==Job.Active&&carrying&&!driving&&D(foot,counter)<.1f,$"retry {run}: back at the counter with the parcel");
                Expect(rides.TrueForAll(r=>r.health==100&&D(r.p,r.home)<.01f),$"retry {run}: cars repaired and home");
                Expect(Playing("radio.night")==1&&Playing("amb.street")+Playing("amb.cafe")==beds,$"retry {run}: no ambience or radio restarted or duplicated");
            }
        }
        // E on the results screen: free roam, porter goes back in.
        FreeRoam();
        foreach(var c in Idle(3.5f))yield return c;
        Expect(job==Job.None&&!porterOn,"free roam after the third delivery, porter inside");
        // Pozornost: borrow the compact on J. A. Bati (test shortcut), reverse into traffic queued behind.
        var spare=rides[1];
        V spot=new(138,81.6f);
        for(int k=0;k<12&&(!Free(spare,spot,90)||Occupied(spot,2.6f));k++)spot.x-=5;
        foreach(var c in Teleport(spare,spot,90))yield return c;
        foreach(var c in WalkPath(true,new V(140.5f,92.5f),new V(140.5f,83.4f),new V(spot.x,83.4f)))yield return c;
        foreach(var c in Enter())yield return c;
        Expect(driving&&ride==spare,"free roam: driving the compact on J. A. Bati");
        for(int i=0;i<5&&Level<2;i++){
            Agent mark=null;
            for(float t=0;t<70&&mark==null;t+=Step){
                foreach(var a in crowd)if(a.boulevard&&a.row==1&&a.rate>0&&!a.patrol){float d=car.x-a.p.x;if(d>3&&d<8.5f&&a.moved<.5f)mark=a;}
                yield return new Controls{brake=true};
            }
            if(mark==null){Expect(false,"traffic queued behind the compact");break;}
            int before=collisions;
            for(float t=0;t<3&&collisions==before;t+=Step)yield return new Controls{axes=new(0,-1)};
            foreach(var c in Idle(.5f,true))yield return c;
            for(float t=0;t<.7f;t+=Step)yield return new Controls{axes=new(0,1)};
            foreach(var c in Halt())yield return c;
            Note($"ATTENTION after bump {i}: {attention:F2} level {Level}");
        }
        Expect(Level==2,"Pozornost reaches level 2");
        for(float t=0;t<patrolDelay+3&&patrol==null;t+=Step)yield return new Controls{brake=true};
        Expect(patrol!=null,"patrol joined the J. A. Bati traffic after dispatch delay");
        // Stay in the eastbound lane until clear of the street furniture at (145,79).
        // Turning out earlier traps the car across the lane, blocking the patrol itself.
        foreach(var c in DriveTo(new V(148.5f,81.8f),5,1.2f))yield return c;
        foreach(var c in DriveTo(new V(152.5f,77.5f),4,1.3f))yield return c;
        foreach(var c in Halt())yield return c;
        foreach(var c in Idle(3,true))yield return c;
        Snap("m40-patrol");
        bool seen=false,snapped=false;
        for(float t=0;t<40&&Level>0;t+=Step){
            if(patrol!=null&&D(patrol.p,car)<30){seen=true;if(!snapped){snapped=true;Snap("m41-patrol-near");}}
            yield return new Controls{brake=true};
        }
        Expect(seen,"patrol came by within 30 m");
        Expect(Level==0,"Pozornost cleared after calm");
        for(float t=0;t<60&&patrol!=null;t+=Step)yield return new Controls{brake=true};
        Expect(patrol==null,"patrol left the district");
        Snap("m42-clear");
        foreach(var c in Leave())yield return c;
        foreach(var c in Idle(1))yield return c;
        Expect(Playing("radio.night")==1&&Playing("engine.compact.idle")<=1&&Playing("engine.estate.idle")<=1&&Playing("amb.street")+Playing("amb.cafe")==beds,"no duplicate radio, engine or ambience voices at the end");
    }
    IEnumerable<Controls> Ram(V goal,float limit){
        float h=ride.health;
        for(float t=0;t<5&&ride.health==h;t+=Step){var c=Drive(goal,limit);c.axes.y=1;yield return c;}
    }
    IEnumerable<Controls> Teleport(Ride r,V p,float heading){r.p=p;r.yaw=heading;r.vel=V.zero;yield return new Controls();}

    // ---- recording -------------------------------------------------------------------------
    IEnumerator Recorder(){
        Time.captureFramerate=30;recording=true;
        Directory.CreateDirectory(Path.Combine(folder,"frames"));
        AudioRenderer.Start();
        while(recording){
            yield return new WaitForEndOfFrame();
            WriteCapture(Path.Combine(folder,"frames",$"{frame++:00000}.jpg"),true);
            int n=AudioRenderer.GetSampleCountForCaptureFrame();
            if(n>0){
                using var buffer=new NativeArray<float>(n*2,Allocator.Temp);
                AudioRenderer.Render(buffer);recorded.AddRange(buffer);
            }
            if(job==Job.Results&&clock-resultsAt>5)recording=false;
        }
        AudioRenderer.Stop();
        WriteWav(Path.Combine(folder,"clip.wav"));
        Debug.Log($"RECORD {frame} frames, {recorded.Count/2/(float)AudioSettings.outputSampleRate:F1}s audio");
        record=false;
    }
    void WriteWav(string path){
        if(recorded.Count==0)return;
        using var w=new BinaryWriter(File.Create(path));
        int rate=AudioSettings.outputSampleRate,bytes=recorded.Count*2;
        w.Write("RIFF".ToCharArray());w.Write(36+bytes);w.Write("WAVEfmt ".ToCharArray());
        w.Write(16);w.Write((short)1);w.Write((short)2);w.Write(rate);w.Write(rate*4);w.Write((short)4);w.Write((short)16);
        w.Write("data".ToCharArray());w.Write(bytes);
        foreach(float s in recorded)w.Write((short)Clamp(RoundToInt(s*32767),-32768,32767));
        recorded.Clear();
    }

    // Top-down drivability: green = the car fits heading east, blue = heading north, both = teal.
    void DriveMap(){
        const float x0=-124,z0=-150,res=.5f;int W=916,H=590;
        var tex=new Texture2D(W,H,TextureFormat.RGB24,false);
        var temp=new Ride{style=3,h=crossover};
        for(int j=0;j<H;j++)for(int i=0;i<W;i++){
            V p=new(x0+i*res,z0+j*res);
            bool e=Blocked(temp,p,90,out _)==0,n=Blocked(temp,p,0,out _)==0;
            bool walk=!Solid(p,.32f);
            tex.SetPixel(i,j,e&&n?new Color(.2f,.8f,.75f):e?new Color(.3f,.8f,.3f):n?new Color(.3f,.4f,.9f):walk?new Color(.35f,.33f,.3f):new Color(.08f,.08f,.1f));
        }
        tex.Apply();File.WriteAllBytes(Path.Combine(folder,"drivemap.png"),tex.EncodeToPNG());
        Debug.Log("ROUTE PASS – drive map");Application.Quit();
    }
}
