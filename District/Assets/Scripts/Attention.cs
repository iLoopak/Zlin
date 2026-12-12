using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

// „Pozornost“: a fictional two-step meter. Reckless hits raise it, a short stretch of calm
// driving lowers it. At the second step one patrol car joins the existing street traffic
// (same lanes, same blocking rules), crawls past the player and leaves once it is calm again.
public partial class District {
    [Header("Pozornost")]
    [Tooltip("Body pro první stupeň")] public float noticeAt=1;
    [Tooltip("Body pro druhý stupeň a hlídku")] public float alarmAt=2.6f;
    [Tooltip("Klidná jízda potřebná na snížení z druhého stupně, s")] public float calmAlarm=12;
    [Tooltip("Klidná jízda potřebná na vynulování prvního stupně, s")] public float calmNotice=8;
    [Tooltip("Do této rychlosti se jízda počítá jako klidná, m/s")] public float calmSpeed=12.5f;
    float attention, calm, attentionShown;
    int level;
    Agent patrol;
    Transform[] beacon=new Transform[2];
    int Level=>attention>=alarmAt?2:attention>=noticeAt?1:0;

    void Reckless(float amount){
        int before=Level;
        attention=Min(attention+amount,alarmAt+1.4f);calm=0;
        int now=Level;
        if(now>before){
            Play2D("cue.attention",.8f);
            if(now==2){Warn("Pozornost ●● Hlídka vyjíždí");Dispatch();}
            else Warn("Pozornost ● Někdo si tě všiml");
        }
        Note($"ATTENTION +{amount:F2} -> {attention:F2} level {Level}");
    }
    void CalmDown(bool reset){
        if(reset){attention=calm=0;level=0;if(patrol!=null)Retire(patrol,true);}
    }
    void AttentionStep(){
        int now=Level;
        if(now==0){calm=0;level=0;}
        else{
            bool quiet=!driving||Abs(speed)<calmSpeed;
            if(quiet)calm+=Step;
            if(now==2&&calm>=calmAlarm){
                attention=noticeAt+.2f;calm=0;Warn("Pozornost ● Hlídka se stahuje");Note("ATTENTION cleared to 1");
                if(patrol!=null){patrol.leaving=true;patrol.flash=0;}
            }else if(now==1&&calm>=calmNotice){
                attention=0;calm=0;Warn("Pozornost opadla");Note("ATTENTION cleared to 0");
            }
        }
        level=Level;
        attentionShown=MoveTowards(attentionShown,attention,Step*2);
        if(patrol!=null)PatrolStep(patrol);
    }

    // Spawn on whichever of the two traffic streets is nearer, far enough upstream to arrive off-screen.
    void Dispatch(){
        if(patrol!=null){patrol.leaving=false;return;}
        V t=Target;
        int row=Abs(t.y-Street(t.x,1))<Abs(t.y-EastZ(t.x))?1:0;
        var a=new Agent{boulevard=true,row=row,rate=9.5f,patrol=true,half=profiles[1].l+.05f,width=profiles[1].w+.06f};
        for(float back=62;back<180;back+=7){
            a.travel=Repeat(t.x-back+154,a.Span);a.Place();
            if(!Occupied(a.p,a.width+.6f)&&!HitsRide(a.p,a.half)&&(driving||D(a.p,foot)>a.half+1))break;
        }
        a.model=PatrolCar();
        crowd.Add(a);patrol=a;patrolsThisRun++;
        PatrolVoice(a);
        Note($"PATROL dispatched row {row} at {a.p} player {t}");
    }
    void PatrolStep(Agent a){
        V t=Target;
        float ahead=Repeat(t.x-a.p.x+a.Span*.5f,a.Span)-a.Span*.5f; // signed distance along the lane, + = player is ahead
        bool beside=Abs(t.y-a.p.y)<26;
        if(a.leaving)a.rate=6.4f;
        else if(beside&&ahead>-6&&ahead<9)a.rate=2.6f;
        else if(beside&&ahead>=9&&ahead<34)a.rate=4.8f;
        else a.rate=9.5f;
        a.flash+=Step;
        if(!a.chirped&&!a.leaving&&D(a.p,t)<34){a.chirped=true;Chirp(a);}
        if(a.leaving&&(a.p.x>336||a.p.x< -126||a.p.y>147))Retire(a,false);
    }
    void Retire(Agent a,bool now){
        crowd.Remove(a);
        if(a.voice){
            voices.RemoveAll(v=>v.s==a.voice);
            waiting.RemoveAll(w=>w.s==a.voice);
        }
        if(a.model)Destroy(a.model.gameObject);
        if(patrol==a)patrol=null;
        Note($"PATROL retired {(now?"by reset":"off-map")}");
    }
    Transform PatrolCar(){
        var model=Vehicle(1,0xe9e6dc);
        var f=profiles[1];var b=new Forms();
        foreach(int s in new[]{-1,1}){
            b.Box(s*(f.w+.006f),.62f,0,.02f,.2f,3.1f,0x1d6e78,0,.1f);
            b.Box(s*(f.w+.008f),.8f,0,.02f,.06f,3.1f,0xf0a32c,0,.2f);
        }
        b.Box(0,f.height+.03f,-.2f,.86f,.06f,.3f,black);
        b.Finish("Polep hlídky",model);
        for(int i=0;i<2;i++){
            var l=new Forms();
            l.Box(i==0?-.22f:.22f,f.height+.1f,-.2f,.38f,.1f,.24f,i==0?0x3fd2e0:0xffb02e,0,3.2f);
            beacon[i]=l.Finish("Maják",model);
        }
        var word=Letter("HLÍDKA",0,f.height+.075f,.55f,.13f);word.SetParent(model,false);
        word.localRotation=Quaternion.Euler(90,0,0);word.GetComponent<TextMesh>().color=Ink(0x1d6e78);
        return model;
    }
    void DrawPatrol(){
        if(patrol==null)return;
        bool lit=!patrol.leaving||patrol.flash<3;
        int phase=FloorToInt(patrol.flash*5.5f)%4;
        if(beacon[0])beacon[0].gameObject.SetActive(lit&&(phase==0||phase==2));
        if(beacon[1])beacon[1].gameObject.SetActive(lit&&(phase==1||phase==3));
        if(patrol.leaving&&patrol.flash>=3)patrol.flash=3;
    }
}
