using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

// One table per car. The values are public on the District component, so they can be tuned
// in the Inspector while playing. The controller below is the original arcade model
// (speed toward a target, yaw from steer × speed) with a velocity vector that the tyres
// pull back toward the nose at the rate set by grip.
[System.Serializable]
public class Handling {
    public string name="Auto";
    [Tooltip("Nejvyšší rychlost vpřed, m/s")] public float top=15;
    [Tooltip("Nejvyšší rychlost vzad, m/s")] public float reverse=6;
    [Tooltip("Zrychlení s plynem, m/s²")] public float accel=7.6f;
    [Tooltip("Navíc při rozjezdu (0 = rovnoměrně)")] public float launch=0;
    [Tooltip("Brzda klávesou S proti směru jízdy, m/s²")] public float brake=14;
    [Tooltip("Zpomalení bez plynu, m/s²")] public float coast=4.7f;
    [Tooltip("Zpomalení ruční brzdou, m/s²")] public float handbrake=20;
    [Tooltip("Jak rychle se rychlost srovná s přídí, 1/s. Víc = lepší přilnavost")] public float grip=80;
    [Tooltip("Přilnavost se zataženou ruční brzdou")] public float handGrip=3.5f;
    [Tooltip("Násobek otáčení se zataženou ruční brzdou")] public float handYaw=1.5f;
    [Tooltip("Rychlost natočení volantu")] public float steerRate=8;
    [Tooltip("Stupně za sekundu na každý m/s")] public float yawPerSpeed=22;
    [Tooltip("Nejvyšší rychlost otáčení, °/s")] public float maxYaw=110;
    [Tooltip("Podíl řízení, který zbývá v nejvyšší rychlosti")] public float fastSteer=1;
    [Tooltip("Ztráta rychlosti při srovnávání smyku")] public float scrub=.3f;
    [Tooltip("Násobek poškození (méně = odolnější)")] public float fragility=1;
    [Tooltip("Odraz od překážky")] public float restitution=.28f;
    [Tooltip("Náklon karoserie, stupně na g")] public float roll=2.4f;
    [Tooltip("Zvuková sada motoru: compact nebo estate")] public string engine="compact";
    [Tooltip("Ladění zvuku motoru")] public float enginePitch=1;
    public float idleRpm=850, redline=5800;
    [Tooltip("Rychlosti přeřazení nahoru, m/s")] public float[] gears={4.4f,8.2f,12.4f};
    [Tooltip("Lehčí zvuk dveří")] public bool lightDoors=true;
}

public partial class District {
    [Header("Řízení · laditelné i během hry")]
    public Handling crossover=new(){name="Crossover",engine="compact",enginePitch=.84f,lightDoors=false,launch=.15f,grip=75};
    public Handling compact=new(){name="Kompakt",top=15.2f,accel=8.8f,launch=.45f,brake=15,coast=5.2f,handbrake=17,
        grip=58,handGrip=3.2f,handYaw=1.75f,steerRate=10,yawPerSpeed=25,maxYaw=128,fastSteer=.78f,scrub=.34f,
        fragility=1.18f,restitution=.34f,roll=2.8f,engine="compact",idleRpm=900,redline=6300,gears=new[]{4.1f,7.6f,11.4f},lightDoors=true};
    public Handling estate=new(){name="Kombi",top=17.4f,accel=6.4f,launch=.2f,brake=13,coast=4.1f,handbrake=14,
        grip=34,handGrip=2.2f,handYaw=1.4f,steerRate=7,yawPerSpeed=19,maxYaw=96,fastSteer=.6f,scrub=.22f,
        fragility=.82f,restitution=.22f,roll=3.4f,engine="estate",idleRpm=800,redline=4600,gears=new[]{4.8f,9.2f,13.8f},lightDoors=false};

    sealed class Ride {
        public string label; public Handling h; public int style,paint; public bool mission;
        public Transform model, sign, smoke, door;
        public V p, home, vel; public float yaw, homeYaw, steer;
        public float health=100, hitAt=-99, lastImpact, jolt, pitch, roll, yawRate, accel;
        public float half=>profiles[style].l+.05f;
        public float width=>profiles[style].w+.06f;
        public readonly Transform[] puffs=new Transform[7];
        public readonly float[] puffAge=new float[7];
        public float puffClock;
        public bool Alive=>health>0;
    }
    readonly List<Ride> rides=new();
    readonly List<Rect> parked=new();
    Ride ride;
    // The original single-car fields now read the car the player sits in (or last used).
    V car{get=>ride.p;set=>ride.p=value;}
    float yaw{get=>ride.yaw;set=>ride.yaw=value;}
    float speed=>V.Dot(ride.vel,F(ride.yaw));
    float steer=>ride.steer;
    float shake;
    int collisions;

    static V Turn(V v,float radians){float c=Cos(radians),s=Sin(radians);return new(v.x*c-v.y*s,v.x*s+v.y*c);}

    void Fleet(){
        Ride Add(string label,int style,int paint,Handling h,V p,float heading,bool mission){
            var r=new Ride{label=label,style=style,paint=paint,h=h,p=p,home=p,yaw=heading,homeYaw=heading,mission=mission,model=Vehicle(style,paint,true)};
            if(mission)r.sign=Livery(r);
            Smoke(r);rides.Add(r);return r;
        }
        ride=Add("Crossover",3,colors[3],crossover,new(-21.1f,27.8f),180,false);
        Add("Kompakt Ranní",5,0x2b6e66,compact,new(-25.07f,27.9f),180,true);
        Add("Kombi Ranní",2,0x2b6e66,estate,new(-17.33f,27.9f),180,true);
    }
    // Lit roof box with the café name, readable from the top-down camera.
    Transform Livery(Ride r){
        var f=profiles[r.style];var b=new Forms();
        float top=f.height+.02f;
        b.Box(0,top+.13f,-.25f,.9f,.26f,.34f,0xfff1d6,0,1.25f);
        b.Box(0,top+.005f,-.25f,.98f,.03f,.42f,black);
        b.Box(0,top+.275f,-.25f,.92f,.025f,.36f,0x18534f);
        foreach(int s in new[]{-1,1})b.Box(s*(f.w+.006f),f.belt-.17f,-.25f,.02f,.13f,1.6f,0xf1d9a7,0,.2f);
        var sign=b.Finish("Ranní • rozvoz",r.model);
        var word=Letter("RANNÍ",0,top+.29f,-.25f,.16f);word.SetParent(r.model,false);
        word.localRotation=Quaternion.Euler(90,0,0);word.GetComponent<TextMesh>().color=Ink(0x18534f);
        return sign;
    }
    void Smoke(Ride r){
        r.smoke=new GameObject("Kouř").transform;
        for(int i=0;i<r.puffs.Length;i++){
            var b=new Forms();b.Spot(0,0,0,1,1,i%2==0?0x6c6f78:0x878a92,.55f,true);
            r.puffs[i]=b.Finish("Obláček",r.smoke,true);r.puffs[i].gameObject.SetActive(false);
        }
    }
    bool HitsRide(V p,float r,Ride skip=null){
        foreach(var o in rides)if(o!=skip&&HitsCar(p,r,o.p,F(o.yaw),o.half,o.width))return true;
        return false;
    }
    Ride NearRide(){
        if(below)return null;
        Ride best=null;float d=99;
        foreach(var o in rides)if(HitsCar(foot,1.48f,o.p,F(o.yaw),o.half,o.width)&&D(foot,o.p)<d){best=o;d=D(foot,o.p);}
        return best;
    }
    bool NearCar=>NearRide()!=null;

    // Kinds: 1 building or street furniture, 2 parked car, 3 traffic, 4 person, 5 another drivable car, 6 café.
    int Blocked(Ride self,V p,float heading,out Agent who){
        who=null;V d=F(heading);
        for(int i=-1;i<=1;i++){
            V q=p+d*(i*1.23f);
            if((Slot(q,1.1f)&&Mouth(q))||(Abs(q.x-204.5f)<3&&q.y>60&&q.y<76))return 1;
            if(Hits(q,1.1f,cafeRoom))return 6;
            if(Solid(q,1.04f)){foreach(var b in parked)if(Hits(q,1.04f,b))return 2;return 1;}
            foreach(var a in crowd)if(a.person?D(a.p,q)<1.35f:HitsCar(q,1.04f,a.p,a.d,a.half,a.width)){who=a;return a.person?4:3;}
            if(porterOn&&D(porterAt,q)<1.35f)return 4;
            if(HitsRide(q,1.04f,self))return 5;
        }
        return 0;
    }
    bool Free(Ride self,V p,float heading)=>Blocked(self,p,heading,out _)==0;
    bool CanDrive(V p,float heading)=>Free(ride,p,heading);
    V ContactNormal(Ride self,V p,float heading){
        V d=F(heading),sum=V.zero;
        for(int i=-1;i<=1;i++){
            V q=p+d*(i*1.23f);
            for(int k=0;k<12;k++){
                V dir=F(k*30),s=q+dir*1.18f;
                if(Hits(s,.1f,cafeRoom)||Solid(s,.1f)||Occupied(s,.1f)||HitsRide(s,.1f,self))sum-=dir;
            }
        }
        return sum.sqrMagnitude>1e-4f?sum.normalized:V.zero;
    }

    void DriveStep(Ride r,Controls c){
        var h=r.h;
        float gas=r.Alive?c.axes.y:0;bool hand=c.brake;
        V fwd=F(r.yaw),side=Right(fwd);
        float fs=V.Dot(r.vel,fwd),ls=V.Dot(r.vel,side),was=fs;
        float top=h.top*(r.health<30?.55f+.015f*r.health:1);
        float target=gas>0?top:gas<0?-h.reverse:0;
        float launch=1+h.launch*(1-Clamp01(Abs(fs)/(top*.55f)));
        float rate=gas*fs<0?h.brake:gas==0?h.coast:h.accel*launch;
        if(!hand)fs=MoveTowards(fs,target,rate*Step);
        r.steer=MoveTowards(r.steer,c.axes.x,Step*h.steerRate);
        float authority=Min(h.maxYaw,Abs(fs)*h.yawPerSpeed)*Lerp(1,h.fastSteer,Clamp01(Abs(fs)/h.top));
        if(hand)authority*=h.handYaw;
        float turn=r.steer*Sign(fs)*authority;
        float next=r.yaw+turn*Step;
        V vel=fwd*fs+side*ls;
        float mag=vel.magnitude;
        if(mag>.01f){
            V nose=F(next);
            V reference=V.Dot(vel,nose)>=0?nose:-nose;
            float beta=V.SignedAngle(reference,vel)*Deg2Rad;
            float kept=beta*Exp(-(hand?h.handGrip:h.grip)*Step);
            mag*=1-Min(.5f,Abs(beta-kept)*h.scrub);
            vel=Turn(reference,kept)*mag;
        }
        // Locked wheels brake the whole slide, so a handbrake turn bleeds speed in any direction.
        if(hand)vel=V.MoveTowards(vel,V.zero,h.handbrake*Step);
        if(vel.sqrMagnitude<1e-4f)vel=V.zero;
        r.yawRate=turn;r.accel=Lerp(r.accel,(fs-was)/Step,.2f);
        V p=r.p+vel*Step;
        int kind=Blocked(r,p,next,out Agent who);
        if(kind==0){r.p=p;r.yaw=next;r.vel=vel;return;}
        V n=ContactNormal(r,p,next);
        if(n==V.zero)n=mag>.01f?-vel/mag:V.zero;
        // Traffic moves: judge and bounce on the closing speed, not the car's own speed.
        V other=who!=null?who.d*who.moved:V.zero;
        V rel=vel-other;
        float into=V.Dot(rel,n),impact=Max(0,-into);
        if(kind==4){rel-=into*n;rel*=.25f;}
        else if(into<0){
            rel-=(1+h.restitution)*into*n;
            V along=rel-V.Dot(rel,n)*n;
            rel=V.Dot(rel,n)*n+along*Lerp(.94f,.55f,Clamp01(impact/9));
        }
        vel=rel+other;
        V step=vel*Step;
        if(Free(r,r.p+step,next)){r.p+=step;r.yaw=next;}
        else if(Free(r,r.p,next))r.yaw=next;
        else if(Free(r,r.p+step,r.yaw))r.p+=step;
        else vel*=.4f;
        r.vel=vel;
        if(impact>.7f)Impact(r,impact,kind,who,r.p-n*1.6f);
    }

    void Impact(Ride r,float impact,int kind,Agent who,V at){
        if(clock-r.hitAt<.25f&&impact<r.lastImpact+2.5f)return;
        r.hitAt=clock;r.lastImpact=impact;collisions++;
        bool alive=r.Alive;
        if(kind!=4)r.health=Max(0,r.health-Pow(Max(0,impact-1.2f),1.35f)*2.5f*r.h.fragility);
        r.jolt=Min(6,impact*.7f);
        shake=Max(shake,Clamp01(impact/11));
        HitSound(r,impact,kind,at);
        if(alive&&!r.Alive){
            Warn(job!=Job.None&&parcelIn==r?"Auto je na odpis. Vystup a dones balík pěšky":"Auto je na odpis");
            Fail(r);
        }
        if(kind==4&&Abs(speed)>1.2f){Reckless(1.4f);Warn("Pozor na chodce!");}
        else if(kind==3&&impact>2)Reckless(who==patrol?2.2f:1+impact*.06f);
        else if(kind==2&&impact>4)Reckless(.55f);
        else if(kind==5&&impact>4)Reckless(.4f);
        Note($"IMPACT {r.label} {impact:F1} m/s kind {kind} health {r.health:F0} attention {attention:F2}");
    }

    void Repair(Ride r){
        r.p=r.home;r.yaw=r.homeYaw;r.vel=V.zero;r.steer=0;r.health=100;r.jolt=r.pitch=r.roll=r.accel=r.yawRate=r.puffClock=0;r.hitAt=-99;
        foreach(var puff in r.puffs)puff.gameObject.SetActive(false);
    }

    // Body roll, squat and jolts, plus smoke when the car is badly hurt.
    void PlaceRide(Ride r,float dt){
        PlaceCar(r.model,r.p,F(r.yaw));
        float fs=V.Dot(r.vel,F(r.yaw));
        float lateral=fs*r.yawRate*Deg2Rad/9.81f;
        r.roll=Lerp(r.roll,Clamp(lateral*r.h.roll,-4.5f,4.5f),1-Exp(-dt*7));
        r.pitch=Lerp(r.pitch,Clamp(-r.accel*.14f,-2.4f,2.4f),1-Exp(-dt*6));
        r.jolt=MoveTowards(r.jolt,0,dt*14);
        float j=r.jolt*Sin(clock*47);
        r.model.rotation*=Quaternion.Euler(r.pitch+j*.6f,0,r.roll+j);
        if(r.sign)r.sign.gameObject.SetActive(true);
        float damage=1-r.health/100;
        r.puffClock+=dt*(r.health<45?Lerp(1.5f,7,Ramp(45,0,r.health)):0);
        var top=profiles[r.style];
        Vector3 hood=r.model.TransformPoint(0,top.belt+.1f,top.l*.62f);
        for(int i=0;i<r.puffs.Length;i++){
            var puff=r.puffs[i];
            if(!puff.gameObject.activeSelf){
                if(r.puffClock>=1){r.puffClock-=1;puff.gameObject.SetActive(true);r.puffAge[i]=0;puff.position=hood;}
                continue;
            }
            float age=r.puffAge[i]+=dt;
            if(age>2.2f){puff.gameObject.SetActive(false);continue;}
            puff.position+=new Vector3(.25f,1.1f+damage*.8f,.18f)*dt;
            puff.rotation=cam.transform.rotation;
            puff.localScale=Vector3.one*Lerp(.5f,2.1f+damage,age/2.2f)*Ramp(2.2f,1.4f,age);
        }
    }
}
