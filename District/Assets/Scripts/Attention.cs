using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

// A fictional, two-step meter for the district. Level 2 queues one delayed
// response. All timers follow the simulation clock, including pause and dialogue.
public partial class District {
    [Header("Pozornost")]
    [Tooltip("Body pro první stupeň")] public float noticeAt=1;
    [Tooltip("Body pro druhý stupeň a hlídku")] public float alarmAt=2.6f;
    [Tooltip("Klidná jízda potřebná na snížení z druhého stupně, s")] public float calmAlarm=12;
    [Tooltip("Klidná jízda potřebná na vynulování prvního stupně, s")] public float calmNotice=8;
    [Tooltip("Do této rychlosti se jízda počítá jako klidná, m/s")] public float calmSpeed=12.5f;
    [Tooltip("Prodleva před výjezdem hlídky, s")] public float patrolDelay=5;
    float attention, calm, attentionShown;
    float dispatchAt, retryAt, leavingSince;
    Agent patrol;
    Transform parkedPatrol;
    Transform[] beacon=new Transform[2];
    int Level=>attention>=alarmAt?2:attention>=noticeAt?1:0;
    bool WaitingForPatrol=>dispatchAt>0;

    void Reckless(float amount){
        int before=Level;
        attention=Min(attention+amount,alarmAt+1.4f);calm=0;
        int now=Level;
        if(now>before){
            Play2D("cue.attention",.8f);
            if(now==2){
                // More incidents reset calm, never postpone or stack the response.
                dispatchAt=retryAt=clock+Max(1,patrolDelay);
                Warn("Pozornost ●● Nahlášeno");
                Note($"PATROL queued at {clock:F2} due {dispatchAt:F2}");
            }else Warn("Pozornost ● Někdo si tě všiml");
        }
        Note($"ATTENTION +{amount:F2} -> {attention:F2} level {Level}");
    }
    void CalmDown(bool reset){
        if(!reset)return;
        attention=attentionShown=calm=dispatchAt=retryAt=0;
        if(patrol!=null)Retire(patrol,true);
    }
    void AttentionStep(){
        int now=Level;
        if(now==0)calm=0;
        else{
            if(WaitingForPatrol&&clock>=retryAt){
                if(Dispatch()){
                    dispatchAt=0;
                    Warn("Policie · hlídka vyjíždí");
                }else retryAt=clock+.5f;
            }
            // No cool-down during the reporting delay. A completely occupied
            // street cannot permanently pin the meter at level 2, however.
            if(clock>=dispatchAt&&(!driving||Abs(speed)<calmSpeed))calm+=Step;
            if(now==2&&calm>=calmAlarm){
                attention=noticeAt;dispatchAt=calm=0;
                Warn(patrol!=null?"Pozornost ● Hlídka se stahuje":"Pozornost klesá");Note("ATTENTION cleared to 1");
                if(patrol!=null){patrol.leaving=true;patrol.flash=0;leavingSince=clock;}
            }else if(now==1&&calm>=calmNotice){
                attention=0;calm=0;Warn("Pozornost opadla");Note("ATTENTION cleared to 0");
            }
        }
        attentionShown=MoveTowards(attentionShown,Level==0?0:attention,Step*2);
        if(patrol!=null)PatrolStep(patrol);
    }

    bool Dispatch(){
        if(patrol!=null){patrol.leaving=false;patrol.chirped=false;return true;}
        V t=Target;
        int row=Abs(t.y-Street(t.x,1))<Abs(t.y-EastZ(t.x))?1:0;
        var a=new Agent{boulevard=true,row=row,rate=9.5f,patrol=true,trafficStyle=1,half=profiles[1].l+.05f,width=profiles[1].w+.06f};
        for(float back=62;back<180;back+=7){
            a.travel=Repeat(t.x-back+154,a.Span);a.Place();
            if(D(a.p,t)<60)continue;
            bool clear=true;
            for(int i=-1;i<=1;i++){
                V q=a.p+i*(a.half-a.width)*a.d;
                if(Solid(q,a.width)||Occupied(q,a.width+.2f)||HitsRide(q,a.width)){clear=false;break;}
            }
            if(!clear)continue;
            // Keep one model (including beacons) instead of cloning an already
            // decorated sedan or holding a destroyed prototype in parkedModels.
            if(!parkedPatrol)parkedPatrol=PatrolCar();
            a.model=parkedPatrol;PlaceCar(a.model,a.p,a.d);a.model.gameObject.SetActive(true);
            crowd.Add(a);patrol=a;patrolsThisRun++;
            PatrolVoice(a);
            Note($"PATROL dispatched row {row} at {a.p} player {t}");
            return true;
        }
        return false;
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
        if(a.leaving&&clock-leavingSince>=3&&D(a.p,t)>60)Retire(a,false);
    }
    void Retire(Agent a,bool now){
        crowd.Remove(a);
        if(a.voice){
            voices.RemoveAll(v=>v.s==a.voice);
            waiting.RemoveAll(w=>w.s==a.voice);
            Destroy(a.voice);
        }
        if(a.model)a.model.gameObject.SetActive(false);
        if(patrol==a)patrol=null;
        Note($"PATROL retired {(now?"by reset":"off-screen")}");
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
