using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V = UnityEngine.Vector2;
using N = System.Numerics.Vector2;
using Zvuk;

public partial class District {
    const string CivilianBank="CivilianVoice/";
    sealed class CivilianLine {
        public string id,text;
        public bool sharp;
        public AudioClip clip;
    }

    CivilianPavement civilianPavement;
    readonly CivilianCallGate civilianGate=new();
    readonly Dictionary<Agent,float> lastCivilianCall=new();
    readonly List<CivilianLine> civilianLines=new();
    int[] civilianNear=Array.Empty<int>(),civilianClose=Array.Empty<int>();
    Agent civilianSpeaker;
    CivilianLine civilianUtterance;
    Voice civilianVoice;
    float civilianStart,civilianUntil;

    void KeepCivilianPavement(){
        civilianPavement=new CivilianPavement(chartBytes,mapW,mapH);
    }

    void CivilianAudio(){
        var sheet=Resources.Load<TextAsset>(CivilianBank+"Lines");
        if(!sheet)return;
        var near=new List<int>();var close=new List<int>();
        var ids=new HashSet<string>();
        foreach(string row in sheet.text.Split('\n')){
            if(row.Length==0||row[0]=='#')continue;
            string[] bits=row.TrimEnd('\r').Split('\t');
            if(bits.Length!=3||bits[2].Length==0||(bits[1]!="near"&&bits[1]!="close")||!ids.Add(bits[0]))continue;
            var line=new CivilianLine{id=bits[0],text=bits[2],sharp=bits[1]=="close",clip=Resources.Load<AudioClip>(CivilianBank+bits[0])};
            (line.sharp?close:near).Add(civilianLines.Count);
            civilianLines.Add(line);
        }
        civilianNear=near.ToArray();civilianClose=close.ToArray();
        if(civilianLines.Count==0)return;
        civilianVoice=Source(new GameObject("Chodec • poznámka"),2,false,1,1.5f,23,true);
    }

    bool CivilianRoadScene=>civilianLines.Count>0&&soundOn&&OpenDrive&&driving&&ride!=null&&ride.Alive&&
        !paused&&!atlasOpen&&!InOpening&&!testing&&desk==DeskPage.Play&&!Inside&&!PlayerUnderpass&&
        !TowerElevated&&!DepartmentRaised&&!gallery.active&&(!atmosphere||!atmosphere.PanelOpen);

    bool PublicPavement(V p){
        V uv=Chart(p);
        return civilianPavement!=null&&civilianPavement.At(uv.x,uv.y);
    }

    static N Metric(V p)=>new(p.x,p.y);
    static V Metric(N p)=>new(p.X,p.Y);

    void CivilianNearDrive(V start,Ride r){
        if(!CivilianRoadScene)return;
        V front=F(r.yaw),side=Right(front)*.42f;
        if(!CivilianSweep.Try(Metric(start),Metric(r.p),Metric(front),r.half,r.width,Step,out var sweep)||
           !PublicPavement(start)||!PublicPavement(r.p)||!PublicPavement(r.p+side)||!PublicPavement(r.p-side)){
            civilianGate.Paved(0,false);
            civilianGate.Ready(clock,false);
            return;
        }
        if(!civilianGate.Paved(sweep.Distance,true)){civilianGate.Ready(clock,false);return;}

        bool danger=false;Agent best=null;
        float bestScore=float.PositiveInfinity;
        float grade=Footing(r.p);
        foreach(var a in crowd){
            if(!a.person||a.walker==null||!a.walker.root.gameObject.activeInHierarchy||a.bump!=null||
               !sweep.Near(Metric(a.p),out float score,out var q)||!PublicPavement(a.p)||Abs(grade-Footing(a.p))>1.55f)
                continue;
            // Do not call through a tram shelter's back wall, fence or
            // building. The near strip is narrow and samples actual solids.
            V edge=Metric(q);
            bool clear=true;
            for(int i=1;i<=4;i++)if(Solid(V.Lerp(edge,a.p,i*.235f),.14f)){clear=false;break;}
            if(!clear)continue;
            danger=true;
            if(score>=bestScore||lastCivilianCall.TryGetValue(a,out float ready)&&clock<ready)continue;
            best=a;bestScore=score;
        }
        if(!civilianGate.Ready(clock,danger)||best==null)return;
        int[] suitable=sweep.Sharp(bestScore)&&civilianClose.Length>0?civilianClose:
            civilianNear.Length>0?civilianNear:civilianClose;
        int pick=civilianGate.Choose(suitable);
        if(pick<0)return;
        civilianGate.Spoken(clock);
        lastCivilianCall[best]=clock+CivilianCallGate.PersonCooldown;
        CallFrom(best,civilianLines[pick],bestScore);
    }

    Vector3 CivilianMouth(Agent a)=>P(a.p,Footing(a.p)+1.55f);
    void CallFrom(Agent who,CivilianLine line,float distanceSq){
        civilianSpeaker=who;civilianUtterance=line;
        civilianStart=clock;
        float length=line.clip?line.clip.length:1.55f;
        civilianUntil=clock+Clamp(length+.35f,1.48f,2.95f);
        float gain=Lerp(.76f,.9f,1-Clamp01(Sqrt(distanceSq)/7));
        if(civilianVoice==null||!civilianVoice.s)return;
        var s=civilianVoice.s;
        s.Stop();s.clip=line.clip;
        s.transform.position=CivilianMouth(who);
        s.pitch=.975f+((int)who.walker.seed&7)*.007f;
        civilianVoice.gain=gain;
        s.volume=gain*bus[2];
        if(s.clip&&s.volume>0&&bus[0]>0)s.Play();
    }

    void RefreshCivilianCall(){
        // Run even when TickDistrict handed control to a menu or chapter.
        // Never leave a source behind to talk across the next dialogue.
        if(!CivilianRoadScene){
            civilianGate.Suspend();
            ClearCivilianVoice();
            return;
        }
        if(civilianSpeaker==null)return;
        if(clock>=civilianUntil||civilianSpeaker.bump!=null){
            ClearCivilianVoice();
            return;
        }
        if(civilianVoice!=null&&civilianVoice.s)
            civilianVoice.s.transform.position=CivilianMouth(civilianSpeaker);
    }

    void ClearCivilianVoice(){
        if(civilianSpeaker==null)return;
        civilianSpeaker=null;civilianUtterance=null;
        if(civilianVoice!=null&&civilianVoice.s){civilianVoice.s.Stop();civilianVoice.gain=0;}
    }

    bool civilianAudioCheck;
    void CheckCivilianAudio(){
        if(delay-->0)return;
        void Failure(string reason){Debug.LogError("CIVILIAN AUDIO FAIL: "+reason);Application.Quit(2);}
        if(civilianLines.Count!=10||civilianNear.Length!=6||civilianClose.Length!=4||
           civilianVoice==null||!civilianVoice.s){Failure("line sheet or spatial source");return;}
        foreach(var line in civilianLines)
            if(!line.clip||line.clip.channels!=1||line.clip.samples<=0||line.clip.length<.28f||
               line.clip.length>3.1f){Failure("missing or malformed clip "+line.id);return;}
        var who=crowd.Find(a=>a.person&&a.walker!=null);
        if(who==null){Failure("no native pedestrian rig");return;}
        var expected=CivilianMouth(who);
        CallFrom(who,civilianLines[0],4);
        var source=civilianVoice.s;
        if(civilianSpeaker!=who||civilianUtterance!=civilianLines[0]||
           source.clip!=civilianLines[0].clip||source.spatialBlend<.99f||
           (expected-source.transform.position).sqrMagnitude>.0001f){
            Failure("native clip, spatial routing or speaker position");return;
        }
        ClearCivilianVoice();
        if(civilianSpeaker!=null||civilianUtterance!=null||source.isPlaying){
            Failure("call cleanup");return;
        }
        Debug.Log("ROUTE PASS – civilian audio: 10 imported mono clips, speaker placement and cleanup");
        Application.Quit();
    }
    void CivilianCaption(float w,float h,float scale){
        if(civilianUtterance==null||civilianSpeaker==null||!CivilianRoadScene)return;
        var on=cam.WorldToScreenPoint(CivilianMouth(civilianSpeaker)+Vector3.up*.29f);
        float px=on.x/scale,py=h-on.y/scale;
        if(on.z<=0||px<6||px>w-6||py<89||py>h-65)return;
        float width=Max(92,civilianUtterance.text.Length*7.7f+22);
        float alpha=Clamp01((clock-civilianStart+.02f)*12)*Clamp01((civilianUntil-clock)*6);
        var box=new Rect(Clamp(px-width*.5f,9,w-width-9),py-33,width,26);
        Fill(box,Ink(0x102126,(byte)(183*alpha)));
        Caption(box,civilianUtterance.text,14,Ink(0xffefd6,(byte)(255*alpha)));
    }
}
