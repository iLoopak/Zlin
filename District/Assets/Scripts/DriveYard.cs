using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

// Self-contained optional handling benchmark. Never edits the city, story,
// save slots or attention. The real player car model and contact solver run here.
public partial class District {
    enum YardState { Ready, Running, Done, Miss }
    readonly struct YardGate {
        public readonly V p;
        public readonly float half;
        public YardGate(float x,float z,float half=4.25f){p=new(x,z);this.half=half;}
    }
    static readonly V yardStart=new(9,1),yardBox=new(11,63);
    static readonly YardGate[] yardGates={
        new(14.5f,12),new(6.7f,25),new(15.7f,38),new(7.5f,50)
    };
    bool driveYard;
    bool yardWet;
    YardState yardState;
    int yardGate,yardHits,yardBestDry,yardBestWet;
    float yardSeconds;
    string yardReason;
    bool yardRecord;

    void YardCollisionGeometry(){
        Block(-5,35,.6f,81);Block(28,35,.6f,81);Block(11.5f,-5,33,.6f);Block(11.5f,75,33,.6f);
        foreach(var g in yardGates)
            foreach(int s in new[]{-1,1})RoundBase(new V(g.p.x+s*g.half,g.p.y),.24f);
    }
    void BuildYard(){
        YardCollisionGeometry();
        var b=new Forms();
        b.Box(11.5f,-.12f,35,264,.22f,255,0x354748,Grass);
        b.Box(11.5f,-.064f,35,35,.12f,82,0x444b54,Road);
        foreach(float x in new[]{-5,28}){
            b.Box(x,.48f,35,.5f,.96f,79,0x47535d,Metal);
            b.Box(x,.96f,35,.05f,.09f,79,0xd78e50,Metal,.12f);
            for(int j=0;j<20;j++){
                b.Box(x,.58f,j*4-3,.6f,1.16f,.2f,0x718082,Metal);
                b.Box(x,1.21f,j*4-3,.22f,.13f,.19f,j%2==0?0xc47841:0x567c76,0,.14f);
            }
        }
        foreach(float z in new[]{-5,75})b.Box(11.5f,.48f,z,33,.96f,.54f,0x47535d,Metal);
        foreach(var g in yardGates){
            for(int i=-4;i<=4;i++)b.Box(g.p.x+i*.89f,.012f,g.p.y,.62f,.015f,.13f,0xe3c39c);
            foreach(int s in new[]{-1,1}){
                float x=g.p.x+s*g.half,z=g.p.y;
                b.Box(x,.046f,z,.47f,.09f,.47f,0x283437,Metal);
                b.Rod(new(x,.04f,z),new(x,.76f,z),.217f,0xed9b5b,.04f,14,.32f);
                b.Rod(new(x,.25f,z),new(x,.38f,z),.172f,0xecd9b1,.04f,14,.81f);
            }
        }
        void Frame(V p,float w,float l,int c){
            foreach(int s in new[]{-1,1}){
                b.Box(p.x+s*w/2,.016f,p.y,.115f,.019f,l,c);
                b.Box(p.x,.016f,p.y+s*l/2,w,.019f,.115f,c);
            }
        }
        Frame(yardStart,5,4,0xa5997c);
        Frame(yardBox,8,7.8f,0x64bfab);
        for(int i=-5;i<=5;i++)
            b.Box(yardBox.x+i*.69f,.019f,yardBox.y+3.46f,.48f,.02f,.3f,0x64bfab,0,.02f,-42);
        b.Finish("Zkušební dvůr • uzavřený okruh");
        FinishLight();
        ride=new Ride{label="Zkušební kompakt",style=5,paint=0x9b4432,h=compact,home=yardStart,model=Vehicle(5,0x9b4432,true,damageable:true)};
        Smoke(ride);rides.Add(ride);
        YardReset();
    }
    void YardReset(){
        var r=ride;
        // These are benchmark-only resets; no active mission or city car exists.
        r.p=yardStart;r.vel=V.zero;r.yaw=r.steer=r.yawRate=r.accel=r.roll=r.pitch=r.jolt=0;
        r.health=100;r.hitAt=-99;r.puffClock=0;ReleaseRideContacts(r);shake=0;
        ClearBodyWear(r);
        if(r.smoke)foreach(var p in r.puffs)p.gameObject.SetActive(false);
        driving=true;input=default;accumulator=0;
        focus=yardStart;lead=V.zero;orbit=desiredOrbit=0;
        yardState=YardState.Ready;yardGate=0;yardSeconds=0;yardHits=collisions;yardReason=null;yardRecord=false;
        feelWetness=yardWet?1:0;
        if(!atmosphere)return;
        atmosphere.paused=true;atmosphere.SetWeather(Zlin.Atmosphere.WeatherKind.Dry,true);
        atmosphere.SetWetness(feelWetness);
    }

    void YardStep(Controls c){
        clock+=Step;
        if(yardState==YardState.Ready&&c.axes.y>0)yardState=YardState.Running;
        if(yardState==YardState.Ready)return;
        bool active=yardState==YardState.Running;
        input=active?c:new Controls{brake=true};
        V was=ride.p;
        DriveStep(ride,input);
        if(!active)return;
        yardSeconds+=Step;
        if(!ride.Alive){yardState=YardState.Miss;yardReason="Auto je nepojízdné.";return;}
        if(yardGate<yardGates.Length){
            var g=yardGates[yardGate];
            if(was.y<g.p.y&&ride.p.y>=g.p.y){
                float across=Lerp(was.x,ride.p.x,(g.p.y-was.y)/(ride.p.y-was.y));
                // Score the crossed point, not just the end of the simulation step.
                if(Abs(across-g.p.x)<g.half-ride.width*.72f){
                    yardGate++;UiSound("ui.tick");
                }else{yardState=YardState.Miss;yardReason="Branka "+(yardGate+1)+" zůstala za tebou.";}
            }
            return;
        }
        if(ride.p.y>yardBox.y+4){
            yardState=YardState.Miss;yardReason="Dojezdové pole je za tebou.";return;
        }
        if(Abs(ride.p.x-yardBox.x)>3.25f||Abs(ride.p.y-yardBox.y)>3.2f||ride.vel.sqrMagnitude>.36f)return;
        yardState=YardState.Done;
        if(collisions==yardHits){
            int t=Max(1,RoundToInt(yardSeconds*10)),best=yardWet?yardBestWet:yardBestDry;
            yardRecord=best==0||t<best;
            if(yardRecord){if(yardWet)yardBestWet=t;else yardBestDry=t;}
        }
        UiSound("ui.confirm");
    }

    void YardFrame(){
        var k=Keyboard.current;
        if(k!=null&&k.escapeKey.wasPressedThisFrame){Application.Quit();return;}
        if(k!=null&&k.rKey.wasPressedThisFrame)YardReset();
        if(k!=null&&k.tabKey.wasPressedThisFrame&&yardState!=YardState.Running){yardWet=!yardWet;YardReset();}
        var c=k==null?default:new Controls{
            axes=new((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0)),
            brake=k.spaceKey.isPressed
        };
        float dt=Min(Time.deltaTime,.09f);
        accumulator+=dt;
        while(accumulator>=Step){YardStep(c);accumulator-=Step;}
        DrawYard(dt);
        if(soundOn){
            Collect();AudioListener.volume=bus[0];Engine(dt);
            foreach(var v in voices)if(v.s)v.s.volume=v.gain*bus[v.bus];
        }
    }

    void DrawYard(float dt){
        PlaceRide(ride,dt);
        foreach(var axle in axles)axle.Roll();
        V aim=ride.vel*.91f;
        if(!reduceShake&&!Application.isMobilePlatform)aim+=CurveLead(ride);
        lead=V.Lerp(lead,aim,1-Exp(-dt*4.9f));
        focus=V.Lerp(focus,car+lead+new V(0,1.8f),1-Exp(-dt*7.8f));
        bearing=0;cam.fieldOfView=41;
        cam.transform.rotation=Quaternion.Euler(68,0,0);
        cam.transform.position=P(focus,.4f)-cam.transform.forward*(27+Abs(speed)*.43f);
        Ears();Headlamps();
        var dir=F(yaw);Shader.SetGlobalVector("_Car",new Vector4(car.x,car.y,dir.x,dir.y));
    }

    void YardHud(){
        if(Event.current.type!=EventType.Repaint||cam==null)return;
        textStyle??=new GUIStyle(GUI.skin.label){padding=new RectOffset(0,0,0,0)};
        float scale=HudScale,w=Screen.width/scale,h=Screen.height/scale;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        var col=yardWet?teal:amber;
        DispatchCard(new(21,21,290,82),col);
        Ledger(new(38,28,270,24),"ZKUŠEBNÍ DVŮR   /   "+(yardWet?"MOKRO":"SUCHO"),12,col);
        Caption(new(38,50,258,37),driveFeelLegacy?"Původní řízení":"Zkušební jízda",23,paper,true,TextAnchor.MiddleLeft);
        var board=new Rect(w/2-186,21,372,89);
        DispatchCard(board,col);
        int hit=collisions-yardHits,t=RoundToInt(yardSeconds*10),best=yardWet?yardBestWet:yardBestDry;
        string time=t>0?PassTime(t):"0:00,0";
        string text=yardState switch {
            YardState.Miss=>yardReason,
            YardState.Done=>hit>0?$"Hotovo · {hit}× náraz":yardRecord?"Nový čistý rekord":"Čistá jízda",
            YardState.Running=>yardGate<yardGates.Length?$"Branka {yardGate+1} z {yardGates.Length}":"Zastav v tyrkysovém poli",
            _=>"W   Vyjeď a projeď všechny branky"
        };
        Caption(new(board.x,board.y+8,board.width,26),text,17,yardState==YardState.Miss?alarm:paper,true);
        Caption(new(board.x,board.y+37,board.width,31),time,24,paper,true);
        Caption(new(board.x,board.y+67,board.width,17),$"BEZ NÁRAZU  /  NEJLEPŠÍ ČAS  {PassTime(best)}",10,col,true);
        if(yardState==YardState.Ready||yardState==YardState.Running){
            V tpos=yardGate<yardGates.Length?yardGates[yardGate].p:yardBox;
            var p=cam.WorldToScreenPoint(P(tpos,1.5f));
            var pos=new V(p.x/scale,h-p.y/scale);
            if(p.z>0&&new Rect(24,128,w-48,h-222).Contains(pos)){
                Fill(new(pos.x-14,pos.y-18,28,25),dark);
                Caption(new(pos.x-14,pos.y-18,28,25),yardGate<yardGates.Length?(yardGate+1).ToString():"■",14,col,true);
            }
        }
        DispatchCard(new(w/2-273,h-59,546,34),col);
        Caption(new(w/2-265,h-59,530,34),"WASD   Jízda   /   Mezerník   Brzda   /   R   Znovu   /   Tab   Povrch   /   Esc   Konec",13,paper,true);
        DrivingReadout(w,h);
        GUI.matrix=Matrix4x4.identity;
    }
}
