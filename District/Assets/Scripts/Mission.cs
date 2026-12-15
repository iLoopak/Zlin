using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

// „Poslední rozvoz“: café counter → delivery car → J. A. Bati → building 12 doorway on foot.
// The clock only feeds a bonus. A wrecked car never ends the run, the parcel just goes on foot.
public partial class District {
    enum Job { None, Active, Results }
    Job job;
    bool carrying;            // parcel in the player's arms
    Ride parcelIn, jobRide;   // car holding the parcel now / last delivery car used
    float jobStart, jobTime, resultsAt;
    int runs, patrolsThisRun, hitsAtStart;
    bool porterOn, porterHolds, porterLeaving;
    V porterAt;
    float porterFacing;
    Figure porter;
    Transform box;
    [Header("Poslední rozvoz · bonus za čas")]
    [Tooltip("Tři hvězdy do tohoto času, s")] public float goldTime=48;
    [Tooltip("Dvě hvězdy do tohoto času, s")] public float silverTime=75;
    [Tooltip("Chůze s balíkem, m/s (nelze běžet)")] public float carrySpeed=2.9f;
    static readonly V counter=new(-13.7f,44.05f), doorway=new(152.6f,92.75f), bay=new(153.03f,89.3f), lobby=new(152.6f,94.9f);
    const string Destination="Budova 12 · J. A. Bati";
    struct Score { public float time, health; public int timeStars, carStars, timeTip, carTip, patrols, hits; public bool usedCar; }
    Score last;

    void BuildMission(){
        var b=new Forms();
        b.Box(0,0,0,.44f,.3f,.34f,0xb98a55,Wood);
        b.Box(0,.152f,0,.45f,.012f,.075f,0xe2cf9d);
        b.Box(0,0,.172f,.2f,.12f,.01f,0x18534f,0,.12f);
        b.Box(.06f,.03f,.176f,.06f,.03f,.006f,0xfff1d6,0,.6f);
        box=b.Finish("Zákusky • Ranní");box.gameObject.SetActive(false);
        porter=Dress(Look.Cap,0x2b3a52,41,1.79f,1.02f);
        porter.root.gameObject.SetActive(false);
        porterAt=doorway;porterFacing=180;
        BuildRanni();
    }
    bool AtCounter=>!driving&&job==Job.None&&Inside&&D(foot,counter)<1.25f;
    bool AtDoorway=>!driving&&job==Job.Active&&carrying&&D(foot,porterAt)<1.8f;

    void BeginJob(bool retry){
        below=false;atlasOpen=false;doorStart=-10;
        ResetStreetLamps();ResetLooseProps();
        ResetWalkerImpacts();
        RestoreStreetCars();RestoreTrafficCars();
        foreach(var r in rides)Repair(r);
        ride=rides[0];
        if(retry||driving){driving=false;foot=counter;facing=150;velocity=V.zero;SnapView();}
        job=Job.Active;carrying=true;parcelIn=jobRide=null;
        jobStart=clock;runs++;patrolsThisRun=0;hitsAtStart=collisions;
        CalmDown(true);
        porterOn=true;porterHolds=false;porterLeaving=false;porterAt=doorway;porterFacing=180;porter.ready=false;
        porter.root.gameObject.SetActive(true);
        box.gameObject.SetActive(true);
        Cue("cue.start");Play2D("parcel.pickup",.9f);
        Note($"MISSION start run {runs} retry {retry}");
    }
    void Deliver(){
        atlasOpen=false;jobTime=clock-jobStart;job=Job.Results;resultsAt=clock;carrying=false;porterHolds=true;
        var r=jobRide;
        last=new Score{time=jobTime,usedCar=r!=null,health=r!=null?r.health:0,patrols=patrolsThisRun,hits=collisions-hitsAtStart};
        last.timeStars=jobTime<=goldTime?3:jobTime<=silverTime?2:1;
        last.timeTip=RoundToInt(Clamp(150-(jobTime-goldTime*.75f)*2.4f,0,150)/10)*10;
        last.carStars=!last.usedCar?0:last.health>=85?3:last.health>=50?2:last.health>0?1:0;
        last.carTip=last.usedCar?RoundToInt(last.health*1.2f/10)*10:0;
        Cue("cue.done");Play2D("parcel.handoff",.9f);
        Note($"MISSION delivered run {runs} time {jobTime:F1}s timeStars {last.timeStars} car {(r==null?"none":r.label)} health {last.health:F0} carStars {last.carStars} patrols {last.patrols} hits {last.hits}");
    }
    void FreeRoam(){
        job=Job.None;carrying=false;parcelIn=null;
        porterLeaving=true;porterFacing=0;
        Note("MISSION free roam");
    }
    void AbortJob(){
        if(job==Job.None)return;
        job=Job.None;carrying=false;parcelIn=null;porterOn=false;porterHolds=false;porterLeaving=false;
        box.gameObject.SetActive(false);porter.root.gameObject.SetActive(false);
        Note("MISSION aborted");
    }

    // Called from Use() before cars, so a prompt at the counter or doorway wins.
    bool MissionUse(){
        if(job==Job.Results)return true;
        if(AtCounter){BeginJob(false);return true;}
        if(AtDoorway){Deliver();return true;}
        return false;
    }
    void BoardWith(Ride r){
        if(job!=Job.Active)return;
        if(carrying){carrying=false;parcelIn=r;jobRide=r;Note($"MISSION loaded into {r.label}");}
    }
    void LeaveWith(Ride r){
        if(job==Job.Active&&parcelIn==r){parcelIn=null;carrying=true;Note($"MISSION carried from {r.label} health {r.health:F0}");}
    }
    string Refuse(Ride r)=>job==Job.Active&&carrying&&!r.mission?"Na rozvoz vezmi auto Ranní":null;

    string Objective(){
        if(job!=Job.Active)return null;
        if(driving&&parcelIn!=null)
            return D(car,doorway)>42?"Jeď k budově 12 na J. A. Bati":"Zaparkuj u vchodu a vystup";
        if(carrying){
            if(jobRide==null)return "Nasedni do služebního auta Ranní";
            if(!jobRide.Alive)return "Auto je na odpis. Dones balík pěšky";
            return D(foot,doorway)<40?"Dones balík vrátnému do vchodu":"Vrať se do auta, nebo jdi pěšky";
        }
        return "Balík zůstal v autě. Vrať se pro něj";
    }
    // Where the objective arrow points.
    V? Goal(){
        if(job!=Job.Active)return null;
        if(carrying&&jobRide==null){
            Ride best=null;
            foreach(var r in rides)if(r.mission&&r.Alive&&(best==null||D(foot,r.p)<D(foot,best.p)))best=r;
            return best?.p;
        }
        if(!carrying&&!driving&&parcelIn!=null)return parcelIn.p;
        return driving&&D(car,doorway)>12?bay:porterAt;
    }

    void MissionStep(){
        if(porterOn&&porterLeaving){
            V v=lobby-porterAt;
            if(v.magnitude<.05f){porterOn=false;porter.root.gameObject.SetActive(false);box.gameObject.SetActive(false);}
            else porterAt+=v.normalized*Min(v.magnitude,1.25f*Step);
        }
    }
    void DrawMission(float dt){
        if(porterOn){
            if(job==Job.Active&&!driving&&D(foot,porterAt)<9)porterFacing=MoveTowardsAngle(porterFacing,Angle(foot-porterAt),dt*240);
            StepPose(porter,porterAt,porterFacing,dt);
            if(porterHolds)Hold(porter,box);
        }
        bool shown=job!=Job.None&&(carrying||porterHolds&&porterOn);
        box.gameObject.SetActive(shown);
        if(carrying&&!driving)Hold(hero,box);
        DrawRanni(dt);
        DrawNight(dt);
    }
    // Both forearms forward under the box. The box rides on the chest frame.
    void Hold(Figure f,Transform package){
        for(int i=0;i<2;i++){
            int side=i==0?-1:1;
            f.sleeve[i].localRotation=Quaternion.Euler(-24,side*-8,side*13);
            f.arm[i].localRotation=Quaternion.Euler(-74,side*6,-side*30);
        }
        if(f.umbrella)f.umbrella.gameObject.SetActive(false);
        package.SetPositionAndRotation(f.chest.TransformPoint(0,.19f,.31f),f.root.rotation);
        package.localScale=Vector3.one;
    }
}
