using UnityEngine;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Threading;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

// Original audio. Every clip is synthesised by Zvuk.Forge on worker threads at start-up
// (see Audio.md); this file only mixes. Buses: 0 master, 1 music, 2 effects, 3 ambience.
// The listener sits on the player, turned with the camera, so 3D sources pan with the view.
public partial class District {
    static readonly string[] busNames={"Celkem","Hudba","Efekty","Prostředí"};
    static readonly float[] busDefault={.9f,.75f,.9f,.85f};
    readonly float[] bus={.9f,.75f,.9f,.85f};
    readonly Dictionary<string,AudioClip> bank=new();
    readonly Dictionary<string,float> refRpm=new();
    readonly ConcurrentQueue<Zvuk.Pcm> baked=new();
    readonly List<(AudioSource s,string clip,bool scatter)> waiting=new();
    sealed class Voice{public AudioSource s;public int bus;public float gain;}
    readonly List<Voice> voices=new();
    readonly List<(float at,string clip,float gain,Vector3 where,float spatial,int bus)> later=new();
    AudioSource[] shots;
    int shotNext,bakeTotal,bakeDone;
    float bakeStarted;
    Transform ears;
    MixGuard guard;
    bool soundOn;
    Voice idle,load,tyres,skid,radio,cue,street,room,leak;
    AudioLowPassFilter streetFilter;
    float engineOn,engineReady,radioReady,rpm,throttle,radioOn,duck=1,cafeMix,cabin,nextClink,nextEspresso;
    string engineSet;
    float lastPhase;
    bool lastHand;
    Controls input;
    readonly Dictionary<string,int> lastVariant=new();
    static readonly Vector3 cafeDoor=new(-7.7f,1.4f,39.2f),espresso=new(-11.25f,1.6f,42.7f);
    static readonly V[] drips={new(-15.5f,39.3f),new(-3,39.6f),new(42,39.2f),new(-75,44.6f),new(148,94.7f),new(110.5f,60)};

    AudioClip Clip(string name)=>bank.TryGetValue(name,out var c)?c:null;
    void Note(string s){if(testing)Debug.Log(s);}

    void InitSound(){
        soundOn=true;
        ears=new GameObject("Posluchač").transform;
        ears.gameObject.AddComponent<AudioListener>();
        guard=ears.gameObject.AddComponent<MixGuard>();
        bakeStarted=Time.realtimeSinceStartup;
        var names=Zvuk.Forge.All();bakeTotal=names.Length;
        // The title can be skipped before long ambiences finish baking.
        // Prepare the tiny opening cues first, without blocking the main thread.
        string[] opening={"trolley.chime","ui.confirm","parcel.pickup","cue.start","cafe.clink.0"};
        var queue=new ConcurrentQueue<string>();
        foreach(string n in opening)queue.Enqueue(n);
        foreach(string n in names)if(System.Array.IndexOf(opening,n)<0)queue.Enqueue(n);
        int workers=Clamp(SystemInfo.processorCount-2,1,4);
        for(int w=0;w<workers;w++){
            var t=new Thread(()=>{
                while(queue.TryDequeue(out var n)){
                    try{baked.Enqueue(Zvuk.Forge.Make(n));}
                    catch(System.Exception e){Debug.LogError($"AUDIO {n} failed: {e.Message}");Interlocked.Increment(ref bakeDone);}
                }
            }){IsBackground=true,Priority=System.Threading.ThreadPriority.BelowNormal,Name="Zvuk"};
            t.Start();
        }
        Voice Bed(string name,string clip,int b,bool filtered=false){
            var go=new GameObject(name);go.transform.SetParent(ears,false);
            var v=Source(go,b,true,0,1,20);
            if(clip!=null)Bind(v.s,clip,true);
            return v;
        }
        street=Bed("Ulice","amb.street",3);streetFilter=street.s.gameObject.AddComponent<AudioLowPassFilter>();
        room=Bed("Kavárna","amb.cafe",3);
        radio=Bed("Rádio","radio.night",1);
        radio.s.gameObject.AddComponent<AudioHighPassFilter>().cutoffFrequency=150;
        var tone=radio.s.gameObject.AddComponent<AudioLowPassFilter>();tone.cutoffFrequency=6800;tone.lowpassResonanceQ=1.15f;
        cue=Bed("Znělka",null,1);cue.s.loop=false;cue.gain=.95f;
        var rig=new GameObject("Auto hráče");
        idle=Source(rig,2,true,.45f,6,60);load=Source(rig,2,true,.45f,6,60);
        tyres=Source(rig,2,true,.45f,6,60);skid=Source(rig,2,true,.45f,6,60);
        Bind(tyres.s,"tires.wet",true);Bind(skid.s,"tires.slide",true);
        var door=new GameObject("Dveře kavárny");door.transform.position=cafeDoor;
        leak=Source(door,3,true,1,1.2f,13,true);Bind(leak.s,"amb.cafe",true);
        foreach(var p in drips){
            var g=new GameObject("Okap");g.transform.position=Ground(p,2.2f);
            var v=Source(g,3,true,1,.8f,9,true);v.gain=.42f;Bind(v.s,"amb.drips",true);
        }
        shots=new AudioSource[14];
        for(int i=0;i<shots.Length;i++){
            var g=new GameObject("Zvuk "+i);g.transform.SetParent(ears.parent,false);
            var s=g.AddComponent<AudioSource>();s.playOnAwake=false;s.dopplerLevel=0;s.rolloffMode=AudioRolloffMode.Linear;
            shots[i]=s;
        }
        foreach(var a in crowd)if(!a.person)TrafficVoice(a);
        CivilianAudio();
        nextClink=3;nextEspresso=14;
    }
    Voice Source(GameObject host,int b,bool loop,float spatial,float min,float max,bool linear=false){
        var s=host.AddComponent<AudioSource>();
        s.playOnAwake=false;s.loop=loop;s.spatialBlend=spatial;s.minDistance=min;s.maxDistance=max;s.volume=0;
        s.rolloffMode=linear?AudioRolloffMode.Linear:AudioRolloffMode.Logarithmic;s.dopplerLevel=0;
        var v=new Voice{s=s,bus=b};voices.Add(v);return v;
    }
    void Bind(AudioSource s,string clip,bool scatter){
        var c=Clip(clip);
        if(c==null){waiting.Add((s,clip,scatter));return;}
        s.clip=c;if(scatter)s.timeSamples=Random.Range(0,c.samples);s.Play();
    }
    void TrafficVoice(Agent a){
        if(!soundOn||a.voice)return;
        var host=a.bus?a.rig.body.gameObject:a.model.gameObject;
        var v=Source(host,2,true,1,a.bus?5:3.5f,a.bus?75:55);
        v.s.dopplerLevel=.55f;v.s.rolloffMode=AudioRolloffMode.Custom;
        v.s.SetCustomCurve(AudioSourceCurveType.CustomRolloff,new AnimationCurve(new Keyframe(0,1),new Keyframe(.12f,.62f),new Keyframe(.35f,.2f),new Keyframe(1,0)));
        a.voice=v.s;Bind(v.s,a.bus?"trolley.whine":"traffic.engine",true);
    }
    void PatrolVoice(Agent a){TrafficVoice(a);}

    // One-shots: 2D for UI and cues, 3D at a world point otherwise. Variants never repeat back to back.
    string Variant(string family,int count){
        int last=lastVariant.TryGetValue(family,out var l)?l:-1;
        int pick=Random.Range(0,count-(last>=0?1:0));if(last>=0&&pick>=last)pick++;
        lastVariant[family]=pick;return family+"."+pick;
    }
    AudioSource Shot(string clip,float gain,Vector3 where,float spatial,int b=2,float pitch=1,float min=2,float max=40){
        if(!soundOn)return null;
        var c=Clip(clip);if(c==null)return null;
        AudioSource s=null;
        for(int i=0;i<shots.Length&&s==null;i++){var t=shots[(shotNext+i)%shots.Length];if(!t.isPlaying)s=t;}
        s??=shots[shotNext%shots.Length];shotNext++;
        s.transform.position=where;s.spatialBlend=spatial;s.minDistance=min;s.maxDistance=max;
        s.clip=c;s.pitch=pitch;s.volume=gain*bus[b];s.ignoreListenerPause=paused;s.Play();
        return s;
    }
    void Play2D(string clip,float gain,int b=2)=>Shot(clip,gain,ears?ears.position:Vector3.zero,0,b);
    void After(float delay,string clip,float gain,Vector3 where,float spatial=.6f,int b=2)=>later.Add((clock+delay,clip,gain,where,spatial,b));
    void Cue(string clip){
        if(!soundOn)return;
        var c=Clip(clip);if(c==null)return;
        cue.s.Stop();cue.s.clip=c;cue.s.Play();
    }
    Vector3 CarPoint(Ride r,float side=0,float along=0)=>r.model.TransformPoint(side,1,along);
    void Boarded(Ride r){
        if(!soundOn)return;
        var f=profiles[r.style];
        Shot("door.open",.75f,CarPoint(r,-f.w,.2f),.6f);
        After(.5f,r.h.lightDoors?"door.close.light":"door.close.heavy",.85f,CarPoint(r,-f.w,.2f));
        if(r.Alive){
            After(.85f,"engine.start."+(r.h.engine=="estate"?"estate":"compact"),.8f,CarPoint(r,0,f.l*.6f),.45f);
            engineReady=clock+1.55f;
        }else{After(.85f,"engine.fail",.7f,CarPoint(r,0,f.l*.6f),.45f);Warn("Motor nenaskočí");}
        if(!odvoz.Active)After(.9f,"radio.static",.22f,Vector3.zero,0,1);
        radioReady=clock+.95f;
    }
    void Alighted(Ride r){
        if(!soundOn)return;
        var f=profiles[r.style];
        Shot("door.open",.7f,CarPoint(r,-f.w,.2f),.6f);
        After(.45f,r.h.lightDoors?"door.close.light":"door.close.heavy",.8f,CarPoint(r,-f.w,.2f));
    }
    void HitSound(ResolvedContact hit){
        if(!soundOn||bus[2]<=0||bus[0]<=0)return;
        var face=hit.face;
        var p=hit.point;
        var where=hit.ride.inPracePassage?P(p,LowLevel(p.x,p.y)+.6f):Ground(p,.6f);
        if(face.kind==4){Shot(Variant("impact.minor",4),.3f,where,.85f,2,1.15f,3,30);return;}
        var material=face.prop!=null
            ? (face.prop.profile.kind==LooseKind.LitterBin?Zvuk.ContactTone.Bin:Zvuk.ContactTone.Timber)
            : (face.kind==2||face.kind==3||face.kind==5?Zvuk.ContactTone.Bodywork:Zvuk.ContactTone.Masonry);
        var cue=Zvuk.StreetFoleyMix.Impact(material,hit.closing,hit.slide,hit.ride.h.lightDoors);
        if(cue.Main==null)return;
        bool loose=face.prop!=null;
        float pitch=cue.Pitch*Random.Range(.969f,1.031f);
        // Prefer a single, shaped impact instead of a peak-normalized light
        // hit layered over a peak-normalized heavy one.
        var played=Shot(Variant(cue.Main,cue.Variants),cue.Gain,where,.85f,2,pitch,3.8f,loose?35:53);
        if(!played&&material!=Zvuk.ContactTone.Bodywork)
            Shot(Variant("impact.minor",4),cue.Gain*.7f,where,.85f,2,pitch,3.8f,35);
        if(cue.Rub>.013f)
            Shot(Variant(Zvuk.StreetFoleyMix.RubName,Zvuk.StreetFoleyMix.RubVariants),cue.Rub,where,.92f,2,pitch,2.4f,28);
    }
    void Fail(Ride r)=>Shot("engine.fail",.85f,CarPoint(r,0,profiles[r.style].l*.6f),.45f);
    void BusDoors(Agent a,bool closing){
        if(!soundOn)return;
        bool slides=a.rig.doorA;
        // Put line 9's two sliding cues at the actual front doors. Keep
        // legacy swing-door and story clips unchanged.
        var at=slides?Ground(a.p+Right(a.d)*1.3f+a.d*FrontDoor,1.4f):
            a.rig.body.TransformPoint(1.3f,1.4f,a.articulated?3:1);
        if(closing){
            Shot("trolley.chime",.7f,at,1,2,1,5,45);
            After(Zvuk.StreetFoleyMix.ChimeLead,slides?Zvuk.StreetFoleyMix.DoorClose:"trolley.doors",slides ? .64f : .75f,at,1);
        }else Shot(slides?Zvuk.StreetFoleyMix.DoorOpen:"trolley.doors",slides ? .64f : .75f,at,1,2,1,5,45);
    }
    void Chirp(Agent a)=>Shot("patrol.chirp",.8f,a.model.position+Vector3.up,1,2,1,8,90);

    void Ears(){
        if(!ears)return;
        ears.SetPositionAndRotation(TowerElevated||DepartmentRaised?P(foot,HeroFooting(foot)+1.54f):
            below?P(foot,LowLevel(foot.x,foot.y)+1.65f):Ground(Target,driving?1.1f:1.65f),Quaternion.Euler(0,bearing,0));
    }

    void Mix(float dt){
        if(!soundOn)return;
        Collect();
        AudioListener.volume=bus[0];
        for(int i=later.Count-1;i>=0;i--){
            var e=later[i];
            if(clock<e.at)continue;
            later.RemoveAt(i);
            if(e.spatial==0)Play2D(e.clip,e.gain,e.bus);else Shot(e.clip,e.gain,e.where,e.spatial,e.bus,1,3,40);
        }
        MixRally(dt);
        MixNightService(dt);
        if(paused){foreach(var v in voices)if(v.s)v.s.volume=v.gain*bus[v.bus];return;}
        // Street ↔ café: position-driven cross-fade, muffled street behind the walls.
        float depth=Min(Min(foot.y-39.85f,48.85f-foot.y),Min(foot.x+19.7f,-4.7f-foot.x));
        cafeMix=MoveTowards(cafeMix,driving?0:Ramp(-.9f,1.7f,depth),dt*3);
        cabin=MoveTowards(cabin,driving?1:0,dt*2.2f);
        street.gain=.8f*Lerp(1,.2f,cafeMix)*Lerp(1,.62f,cabin)*squareLevels.Street*nightAudioLevels.Street;
        streetFilter.cutoffFrequency=Min(nightAudioLevels.StreetCutoff,Min(Lerp(22000,620,Pow(cafeMix,.6f)),Lerp(22000,3400,cabin)));
        room.gain=.72f*cafeMix;
        leak.gain=.62f*(1-cafeMix)*(driving?.4f:1);
        CafeLife();
        Engine(dt);
        // Radio lives in the cabin: never restarted, only faded, ducked under mission cues.
        duck=MoveTowards(duck,cue.s.isPlaying?.24f:1,dt*(cue.s.isPlaying?5:.8f));
        radioOn=MoveTowards(radioOn,driving&&!odvoz.Active&&clock>radioReady?1:0,dt*(driving?.85f:1.6f));
        radio.gain=.78f*radioOn*duck;
        Footsteps();
        foreach(var a in crowd){
            if(!a.voice)continue;
            float move=Clamp01(a.moved/6.4f);
            if(a.bus){a.voice.pitch=.52f+.55f*move;a.voice.volume=.62f*Lerp(.28f,1,move)*bus[2];}
            else{a.voice.pitch=(.82f+.3f*Clamp01(a.moved/9))*(a.patrol?1.06f:1);a.voice.volume=.5f*Lerp(.4f,1,move)*bus[2];}
            a.voice.volume*=squareLevels.Traffic*nightAudioLevels.Traffic;
        }
        foreach(var v in voices)if(v.s!=null&&!IsTraffic(v))v.s.volume=v.gain*bus[v.bus];
    }
    bool IsTraffic(Voice v)=>v.s.dopplerLevel>0;
    void Collect(){
        int made=0;
        while(made<2&&baked.TryDequeue(out var pcm)){
            var c=AudioClip.Create(pcm.Name,pcm.Data.Length/pcm.Channels,pcm.Channels,pcm.Rate,false);
            c.SetData(pcm.Data,0);bank[pcm.Name]=c;if(pcm.RefRpm>0)refRpm[pcm.Name]=pcm.RefRpm;
            made++;bakeDone++;
            if(bakeDone==bakeTotal)Note($"AUDIO ready {bakeTotal} clips in {Time.realtimeSinceStartup-bakeStarted:F2}s");
        }
        if(made==0)return;
        for(int i=waiting.Count-1;i>=0;i--){
            var w=waiting[i];var c=Clip(w.clip);
            if(c==null||!w.s)continue;
            waiting.RemoveAt(i);w.s.clip=c;if(w.scatter)w.s.timeSamples=Random.Range(0,c.samples);w.s.Play();
        }
    }
    void Engine(float dt){
        var r=ride;var h=r.h;
        idle.s.transform.position=Ground(r.p,.7f);
        if(engineSet!=h.engine){
            engineSet=h.engine;
            foreach(var e in new[]{idle,load}){e.s.Stop();e.s.clip=null;}
            waiting.RemoveAll(w=>w.s==idle.s||w.s==load.s);
            Bind(idle.s,$"engine.{h.engine}.idle",true);Bind(load.s,$"engine.{h.engine}.load",true);
        }
        bool on=driving&&r.Alive&&clock>engineReady;
        engineOn=MoveTowards(engineOn,on?1:0,dt*(on?2.2f:3.5f));
        float v=Abs(speed);
        int gear=0;while(gear<h.gears.Length&&v>h.gears[gear])gear++;
        float lo=gear==0?0:h.gears[gear-1],hi=gear<h.gears.Length?h.gears[gear]:h.top*1.08f;
        float max=PlayerTop(h);
        float overdrive=h.top*1.035f;
        if(max>overdrive&&v>overdrive){lo=overdrive;hi=max*1.035f;}
        float frac=Clamp01((v-lo)/Max(.1f,hi-lo));
        float floor=gear==0?h.idleRpm:Lerp(h.idleRpm,h.redline,.36f);
        float target=Lerp(floor,h.redline*.9f,frac);
        bool gas=driving&&r.Alive&&input.axes.y!=0;
        if(gas&&v<.6f)target=Lerp(h.idleRpm,h.redline*.72f,input.brake?1:.35f);
        rpm=MoveTowards(rpm,target,dt*(target>rpm?6500:4200));
        throttle=MoveTowards(throttle,gas?1:0,dt*5.5f);
        float x=InverseLerp(h.idleRpm*1.08f,h.idleRpm+2000,rpm);
        float ri=refRpm.TryGetValue($"engine.{h.engine}.idle",out var a)?a:900;
        float rl=refRpm.TryGetValue($"engine.{h.engine}.load",out var b)?b:3000;
        idle.s.pitch=Clamp(rpm/ri*h.enginePitch,.5f,3);
        load.s.pitch=Clamp(rpm/rl*h.enginePitch,.4f,2.4f);
        idle.gain=.62f*engineOn*(1-.78f*Max(x,throttle*.55f));
        load.gain=.62f*engineOn*Clamp01(Max(x*.8f,throttle*Lerp(.45f,1,x)));
        float drive=driving?1:0;
        tyres.gain=.5f*drive*Pow(Clamp01(v/14),1.1f);tyres.s.pitch=.72f+v/24;
        float side=Abs(V.Dot(r.vel,Right(F(r.yaw))));
        skid.gain=.55f*drive*Clamp01(Max((side-1.1f)/4.5f,input.brake&&v>3?.45f:0));skid.s.pitch=.88f+Clamp01(side/9)*.25f;
        if(driving&&input.brake&&!lastHand)Shot("handbrake",.55f,CarPoint(r),.4f);
        lastHand=driving&&input.brake;
    }
    void Footsteps(){
        float ph=hero.phase;
        if(!driving&&hero.pace>.35f){
            bool contact=ph<lastPhase&&lastPhase-ph>.5f||lastPhase<.5f&&ph>=.5f;
            if(contact){
                bool tile=Inside||ServiceAboard;
                bool run=hero.pace>4.2f;
                string clip=Variant(tile?"step.tile":"step.wet",6);
                float gain=(tile?.5f:.55f)*(run?1.25f:carrying?.95f:.85f);
                Shot(clip,gain,below?P(foot,LowLevel(foot.x,foot.y)+.05f):Ground(foot,ServiceAboard?serviceDeck+.05f:.05f),.35f,2,Random.Range(.95f,1.05f)*(carrying?.96f:1)*(run?1.04f:1),2,18);
            }
        }
        lastPhase=ph;
    }
    void CafeLife(){
        if(D(foot,new V(-12,44))>26||driving)return;
        if(clock>nextClink){
            nextClink=clock+Random.Range(2.4f,7f);
            var t=new V(Random.Range(-18.5f,-6),Random.Range(44.8f,47.6f));
            Shot(Variant("cafe.clink",4),Random.Range(.25f,.45f),Ground(t,1),1,3,Random.Range(.94f,1.08f),1,10);
        }
        if(clock>nextEspresso){nextEspresso=clock+Random.Range(28f,52f);Shot("cafe.espresso",.55f,espresso,1,3,1,1.5f,12);}
    }
    // Counts used by the mission check to prove nothing restarts or stacks.
    int Playing(string clip){
        int n=0;
        foreach(var s in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))if(s.isPlaying&&s.clip&&s.clip.name==clip)n++;
        return n;
    }
}
