using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    bool skylineBench,skylineMotion,skyBenchUncapped,skyBenchStats;
    int skyBenchCount=360,skyBenchPhase=-2,skyBenchInPhase,skyBenchInSample,skyBenchUsed;
    int skyBenchWidth,skyBenchHeight,skyBenchMask,skyBenchVsync,skyBenchFps;
    bool skyBenchBegan,skyBenchSettings,skyBenchSampling,skyProofEnded;
    double skyBenchWaiting=-1,skyBenchStarted,skyBenchLast;
    ulong skyBenchStamp;
    string skyBenchOrder="ABBA";
    CameraClearFlags skyBenchClear;
    Matrix4x4 skyBenchView,skyBenchProjection;
    Color skyBenchBackground;
    FrameTiming[] skyBenchTiming;
    struct SkyBenchSample {
        public int epoch,index;
        public double interval,cpuMain,cpuRender,gpu;
    }
    SkyBenchSample[] skyBenchRows;

    void ConfigureSkylineProof(string[] args) {
        bool Has(string a)=>Array.IndexOf(args,a)>=0;
        string Read(string a){
            int i=Array.IndexOf(args,a);
            return i>=0&&i+1<args.Length?args[i+1]:null;
        }
        skylineBench=Has("-skylineBench");
        skylineMotion=Has("-skylineMotion");
        skyBenchUncapped=Has("-skylineUncapped");
        skyBenchStats=Has("-skylineFrameStats")&&FrameTimingManager.IsFeatureEnabled();
        var order=Read("-skylineOrder");
        if(order=="BAAB")skyBenchOrder=order;
        else if(order!=null&&order!="ABBA")Debug.LogWarning("SKYLINE: expected ABBA or BAAB; using ABBA");
        if(int.TryParse(Read("-skylineFrames"),out int n))skyBenchCount=Clamp(n,240,2400);
    }

    void SkyProofAbort(string why) {
        if(skyProofEnded)return;
        skyProofEnded=true;
        Debug.LogError("SKYLINE PROOF aborted: "+why);
        RestoreSkyBenchPacing();
        SetSkylineVisible(false);
        Application.Quit(2);
    }

    bool SkyProofPose(V p,float heading,float pitch) {
        HoldClock();threeQuarter=thirdPerson=true;shiftOpen=true;desk=DeskPage.Play;
        clock=Max(clock,doorStart+.6f);hideHud=true;
        SetSkylineVisible(false);LeaveShoulder();
        foot=p;facing=heading;velocity=walkMotion=V.zero;SnapView();
        ShoulderAxes(V.zero,new V(0,(QuarterPitch-pitch)/.115f),0,0,false);
        Draw(2);
        if(atmosphere){atmosphere.SetTime(14.5);atmosphere.RainAnimationTime=7.2f;atmosphere.Refresh();}
        return shoulderLive&&!Solid(foot,.34f)&&Abs(cam.farClipPlane-170)<.001f;
    }

    void RestoreSkyBenchPacing() {
        if(!skyBenchSettings)return;
        skyBenchSettings=false;
        QualitySettings.vSyncCount=skyBenchVsync;
        Application.targetFrameRate=skyBenchFps;
    }

    bool SkyBenchCandidate=>skyBenchPhase==-1||skyBenchPhase>=0&&skyBenchOrder[skyBenchPhase]=='B';
    void StartSkyBenchPhase(double now) {
        skyBenchInPhase=skyBenchInSample=0;
        skyBenchSampling=false;skyBenchStarted=now;skyBenchLast=now;
        skylineEnabled=SkyBenchCandidate;
        FollowSkyline();
        if(skylineVisible!=SkyBenchCandidate)SkyProofAbort("wrong A/B render state; check the validated scenic loader and supported shaders");
        if(skyBenchPhase>=0)Debug.Log($"SKYLINE BENCH warm epoch {skyBenchPhase+1} {skyBenchOrder[skyBenchPhase]}");
    }

    void SkylineBenchFrames() {
        if(skyProofEnded||delay-->0)return;
        if(Application.isBatchMode||Application.isEditor||skylineMotion||skylineCheck){
            SkyProofAbort("benchmark needs the standalone foreground window run, without -batchmode, other proof flags, or Editor");return;
        }
        double now=Time.realtimeSinceStartupAsDouble;
        if(!skyBenchBegan){
            if(!Application.isFocused){
                if(skyBenchWaiting<0)skyBenchWaiting=now;
                if(now-skyBenchWaiting>30)SkyProofAbort("click the benchmark window to give it focus");
                return;
            }
            skylineEnabled=false;
            var shot=skylineShots[1];
            if(!SkyProofPose(shot.p,shot.heading,shot.pitch)){SkyProofAbort("Okružní proof position unavailable");return;}
            skyBenchWidth=cam.pixelWidth;skyBenchHeight=cam.pixelHeight;
            skyBenchView=cam.worldToCameraMatrix;skyBenchProjection=cam.projectionMatrix;
            skyBenchBackground=cam.backgroundColor;
            skyBenchClear=cam.clearFlags;skyBenchMask=cam.cullingMask;
            skyBenchVsync=QualitySettings.vSyncCount;skyBenchFps=Application.targetFrameRate;
            skyBenchSettings=true;
            if(skyBenchUncapped){QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;}
            skyBenchRows=new SkyBenchSample[skyBenchCount*skyBenchOrder.Length];
            if(skyBenchStats)skyBenchTiming=new FrameTiming[1];
            skyBenchBegan=true;
            Debug.Log(FormattableString.Invariant($"SKYLINE BENCH actual {SystemInfo.deviceModel} {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType}; camera {skyBenchWidth}x{skyBenchHeight}, screen {Screen.width}x{Screen.height}, refresh {Screen.currentResolution.refreshRateRatio.value:F2} Hz, VSync {QualitySettings.vSyncCount}, target {Application.targetFrameRate}, epoch order {skyBenchOrder}, FrameTimingManager={skyBenchStats}"));
            StartSkyBenchPhase(Time.realtimeSinceStartupAsDouble);
            return;
        }
        if(!Application.isFocused||skyBenchWidth!=cam.pixelWidth||skyBenchHeight!=cam.pixelHeight||
           cam.worldToCameraMatrix!=skyBenchView||cam.projectionMatrix!=skyBenchProjection||
           cam.backgroundColor!=skyBenchBackground||Abs(cam.farClipPlane-170)>=.001f||
           QualitySettings.vSyncCount!=(skyBenchUncapped?0:skyBenchVsync)||
           Application.targetFrameRate!=(skyBenchUncapped?-1:skyBenchFps)||
           skylineVisible!=SkyBenchCandidate||
           (!SkyBenchCandidate&&(cam.clearFlags!=skyBenchClear||cam.cullingMask!=skyBenchMask))){
            SkyProofAbort("window focus/size, camera, lighting, pacing or A/B state changed; do not compare this run");return;
        }
        // Defense against a desktop incorrectly leaving a synthetic recording clock on.
        if(Time.captureFramerate!=0){SkyProofAbort("captureFramerate must be zero");return;}
        // Same opt-in per-frame camera sync as Follow(); no gameplay ticks or readbacks.
        if(skylineEnabled||skylineVisible)FollowSkyline();
        if(skyBenchStats)FrameTimingManager.CaptureFrameTimings();
        if(!skyBenchSampling){
            if(++skyBenchInPhase<120||now-skyBenchStarted<2)return;
            if(skyBenchPhase<0){skyBenchPhase++;StartSkyBenchPhase(now);return;} // prewarm both variants before all samples
            skyBenchSampling=true;skyBenchLast=now;return;
        }

        // Real Update-to-Update wall time, includes OS/Unity pacing and waits;
        // never mistake it for GPU execution or 1/fps under a synchronized cap.
        var row=new SkyBenchSample{epoch=skyBenchPhase,index=skyBenchInSample,interval=(now-skyBenchLast)*1000};
        skyBenchLast=now;
        if(skyBenchStats&&FrameTimingManager.GetLatestTimings(1,skyBenchTiming)>0){
            var f=skyBenchTiming[0];
            // Delayed and sometimes repeated sample. Transitions were excluded by the 120-frame warmup.
            if(f.frameStartTimestamp>skyBenchStamp){
                skyBenchStamp=f.frameStartTimestamp;
                row.cpuMain=f.cpuMainThreadFrameTime;row.cpuRender=f.cpuRenderThreadFrameTime;row.gpu=f.gpuFrameTime;
            }
        }
        if(row.interval<=0){SkyProofAbort("invalid monotonic interval");return;}
        skyBenchRows[skyBenchUsed++]=row;
        if(++skyBenchInSample<skyBenchCount)return;
        if(++skyBenchPhase<skyBenchOrder.Length){StartSkyBenchPhase(now);return;}
        var rows=new StringBuilder("epoch,variant,index,wall_ms,cpu_main_ms,cpu_render_ms,gpu_ms\n");
        string Number(double n)=>n>0?n.ToString("F6",CultureInfo.InvariantCulture):"";
        for(int i=0;i<skyBenchUsed;i++){
            var r=skyBenchRows[i];
            rows.Append(r.epoch+1).Append(',').Append(skyBenchOrder[r.epoch]).Append(',').Append(r.index)
                .Append(',').Append(Number(r.interval)).Append(',').Append(Number(r.cpuMain))
                .Append(',').Append(Number(r.cpuRender)).Append(',').Append(Number(r.gpu)).Append('\n');
        }
        File.WriteAllText(Path.Combine(folder,"skyline-bench.csv"),rows.ToString());
        string metadata=FormattableString.Invariant($"width={skyBenchWidth}\nheight={skyBenchHeight}\norder={skyBenchOrder}\nframes_per_block={skyBenchCount}\nvsync={QualitySettings.vSyncCount}\ntarget={Application.targetFrameRate}\nrequested_frame_stats={skyBenchStats}\ngraphics_api={SystemInfo.graphicsDeviceType}\ndevice={SystemInfo.deviceModel}\ngraphics={SystemInfo.graphicsDeviceName}\nrefresh_hz={Screen.currentResolution.refreshRateRatio.value:F3}\n");
        File.WriteAllText(Path.Combine(folder,"skyline-bench.txt"),metadata);
        skyProofEnded=true;
        SetSkylineVisible(false);RestoreSkyBenchPacing();
        Debug.Log($"ROUTE PASS – skyline-windowed timing samples {skyBenchUsed}; inspect CSV for overhead and cap saturation");
        Application.Quit();
    }
}
