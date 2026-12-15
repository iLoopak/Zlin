using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    int devWarpTestStage,devWarpTestStop,devWarpTestN;
    void CheckDevMapWarp(){
        if(delay-->0)return;
        const float layoutW=1250,layoutH=760;
        float w=Application.isBatchMode?layoutW:Screen.width/HudScale;
        float h=Application.isBatchMode?layoutH:Screen.height/HudScale;
        bool Input(bool confirm=false,int dir=0,V? click=null,bool toggle=false,bool close=false)=>
            ApplyDevWarpMapInput(toggle,close,dir,confirm,click,w,h);
        void Need(bool condition,string message){
            if(!condition)throw new InvalidOperationException(message);
            devWarpTestN++;
        }
        void Frame(string name)=>CaptureFrame(Path.Combine(folder,name+".png"));
        void Open(){
            if(!atlasOpen)ToggleCityPlan();
            Need(atlasOpen&&ShowDevWarpSheet,"M brings up the test sheet");
        }
        void Deny(string caseName){
            V previous=foot;float heading=facing;
            Need(!TryDevWarp(0)&&foot==previous&&facing==heading&&atlasOpen,caseName+" refuses without a position write");
        }

        try{
            if(devWarpTestStage==0){
                Need(!shiftOpen&&desk==DeskPage.Boot&&shiftStore==null,"test starts at a cold boot with no save access");
                ToggleCityPlan();
                Need(!atlasOpen&&!TryDevWarp(0),"no warp at title");
                WakeDesk();DeskChoose(DeskKey.Free);
                Need(shiftOpen&&!InOpening&&!storyJourney,"real Volná jízda enters outside");
                bool enabled=devMapWarp;
                devMapWarp=false;ToggleCityPlan();
                Need(atlasOpen&&!ShowDevWarpSheet&&!Input(true,1,new V(20,20))&&!TryDevWarp(0),
                    "normal atlas has zero dev input or movement");
                if(!enabled){
                    Frame("00-normalni-mapa");
                    devWarpTestStage=8;delay=5;return;
                }
                ToggleCityPlan();devMapWarp=true;
                thirdPerson=true;
                threeQuarter=Array.IndexOf(Environment.GetCommandLineArgs(),"-thirdPerson")<0;
                Open();
                bool forest=vrsava!=null;
                int expected=6+(forest?1:0);
                Need(devWarpReady!=null&&Array.FindAll(devWarpReady,p=>p).Length==expected,
                    "six outdoor survey points plus the loaded F1 path only");
                for(int n=0;n<expected;n++){
                    var site=devWarpStops[n];
                    Need(DevWarpCanLand(site),site.Name+" starts on a safe walkable landing");
                    foreach(var size in new[]{new V(w,h),new V(700,455),new V(1760,780)}){
                        var view=CityAtlasView(size.x,size.y,true,true);
                        var dot=view.At(site.Point);
                        Need(DevWarpMarkerVisible(view,dot)&&DevWarpHit(view,size.x,size.y,dot)==n,
                            $"{site.Name} at all 3 viewport scales hits its drawn marker");
                        var panel=DevWarpPanel(view.area,size.x,size.y);
                        Need(DevWarpHit(view,size.x,size.y,DevWarpRow(panel,n).center)==n,
                            $"{site.Name} row has the corresponding hit target");
                    }
                }
                if(forest){
                    var pack=vrsava;vrsava=null;
                    Need(!DevWarpPresent(devWarpStops.Length-1),"unloaded F1 is not an available destination");
                    vrsava=pack;
                }
                var blank=CityAtlasView(w,h,true,true).area;
                V previous=foot;
                Need(Input(click:new V(blank.x+5,blank.y+5))&&foot==previous&&atlasOpen,
                    "empty atlas pixel never teleports");
                Need(Input(click:new V(5,5))&&foot==previous&&atlasOpen,"click outside the atlas and list has no effect");
                Need(Input(toggle:true)&&!ShowDevWarpSheet&&!Input(confirm:true),"Tab restores regular atlas input");
                Need(Input(toggle:true)&&ShowDevWarpSheet,"second Tab restores test sheet");
                Need(devWarpIndex==0,"selection begins on the first landing");
                Need(Input(dir:-1)&&devWarpIndex==expected-1,"up / D-pad up wraps to last available stop");
                Need(Input(dir:1)&&devWarpIndex==0,"down / D-pad down wraps to first stop");
                Need(Input(close:true)&&!atlasOpen,"controller B closes without a warp");
                Open();Frame("01-testovaci-mapa");devWarpTestStage=1;delay=5;return;
            }
            if(devWarpTestStage==1){
                Open();
                driving=true;Deny("driving");driving=false;
                below=true;Deny("underpass");below=false;
                V old=foot;foot=counter;Deny("inside Ranní");foot=printCentre;Deny("inside the print room");foot=old;
                job=Job.Active;Deny("active parcel run");
                Need(!Input(),"locked sheet leaves the ordinary mission running when no map command is pressed");
                job=Job.Results;Deny("mission results");job=Job.None;
                ranni.Start();Deny("Ranní dialogue");ranni.RestoreCheckpoint(false,null,false,false);
                gallery.active=true;Deny("active side activity");gallery.active=false;
                towerCard=1;Deny("open exhibit / lift card");towerCard=0;
                attention=noticeAt;Deny("active attention");attention=0;
                doorStart=clock;Deny("door handoff");doorStart=-10;
                paused=true;Deny("paused overlay");paused=false;
                hideHud=true;Deny("hidden map");hideHud=false;
                var start=devWarpStops[0].Point;
                int wallCount=walls.Count;
                Block(start.x,start.y,.8f,.8f);Deny("blocked live prop");
                walls.RemoveAt(wallCount);
                var carWas=ride.p;ride.p=start;
                Deny("vehicle currently on the landing");
                ride.p=carWas;
                var ped=new Agent{person=true,p=start,d=V.up};
                crowd.Add(ped);Deny("pedestrian currently on the landing");crowd.Remove(ped);
                Need(!TryDevWarp(-1)&&!TryDevWarp(devWarpStops.Length),"out-of-range selection rejected");
                Need(DevWarpCanLand(devWarpStops[0]),"landing becomes available when the blocker moves");
                devWarpTestStage=2;return;
            }
            if(devWarpTestStage==2){
                int n=devWarpTestStop++;
                if(n==devWarpStops.Length){devWarpTestStage=8;return;}
                if(!DevWarpPresent(n))return;
                Open();
                var site=devWarpStops[n];
                var before=ride;var position=car;var yawWas=yaw;float realClock=clock;
                var trail=storyTrail;int seen=storySeen, pin=storyPin;
                var stored=rides.ConvertAll(r=>(r,r.p,r.yaw,r.vel,r.health,r.bay?.taken));
                var walkers=crowd.ConvertAll(a=>(a,a.p,a.travel));
                velocity=walkMotion=new V(.6f,.5f);stride=11;input=new Controls{axes=V.right,use=true};
                interact=true;accumulator=.007f;
                bool handled=n%3==0?Input(click:CityAtlasView(w,h,true,true).At(site.Point)):
                    n%3==1?Input(click:DevWarpRow(DevWarpPanel(CityAtlasView(w,h,true,true).area,w,h),n).center):
                    SelectWarpWithKeyboard(n);
                Need(handled&&!atlasOpen&&foot==site.Point&&facing==site.Heading,site.Name+" arrives via actual atlas selection");
                Need(velocity==V.zero&&walkMotion==V.zero&&stride==0&&accumulator==0&&!interact&&
                    !input.use&&input.axes==V.zero&&ignoreWarp,"no old gait, cursor delta or input queued");
                Need(!driving&&ride==before&&car==position&&yaw==yawWas&&clock==realClock&&
                    storyTrail.Equals(trail)&&storySeen==seen&&storyPin==pin&&job==Job.None&&shiftStore==null,
                    "no car, clock, story or save transaction");
                Need(stored.Count==rides.Count&&walkers.Count==crowd.Count,"fleet and crowd sizes unchanged");
                for(int i=0;i<stored.Count;i++){
                    var (r,p,a,v,health,taken)=stored[i];
                    Need(rides[i]==r&&r.p==p&&r.yaw==a&&r.vel==v&&r.health==health&&r.bay?.taken==taken,"fleet state unchanged");
                }
                for(int i=0;i<walkers.Count;i++){
                    var (agent,p,t)=walkers[i];
                    Need(crowd[i]==agent&&agent.p==p&&agent.travel==t,"crowd does not relocate");
                }
                V eyeXZ=new(cam.transform.position.x,cam.transform.position.z);
                Need(Abs(human.position.y-HeroFooting(foot))<.035f&&D(new V(human.position.x,human.position.z),foot)<.05f,
                    site.Name+" hero is on the surveyed floor, no stale boarding or jump");
                Need(ShoulderView&&shoulderLive&&D(eyeXZ,foot)<10&&Abs(DeltaAngle(bearing,facing))<.01f&&
                    cam.transform.position.y>Grade(eyeXZ.x,eyeXZ.y)+.24f&&shoulderReach>.8f,
                    site.Name+" third-person camera reanchors above ground and outside obstacles");
                for(int i=0;i<42;i++)MoveOnFoot(new Controls{axes=F(site.Heading)},3.35f);
                Need(D(foot,site.Point)>.96f&&Abs(HeroFooting(foot)-Grade(foot.x,foot.y))<.22f,
                    site.Name+" normal walk resumes from the landing");
                Draw(Step);Frame($"0{n+2}-misto-{n+1}");
                delay=5;return;
            }
            Debug.Log($"ROUTE PASS – dev map warp, {devWarpTestN} checks (flag {(devMapWarp?"on":"off")}, F1 {(vrsava==null?"not loaded":"available")}).");
            Application.Quit();
        }catch(Exception ex){
            Debug.LogError("DEV MAP WARP FAIL – "+ex);
            Application.Quit(2);
        }
        bool SelectWarpWithKeyboard(int target){
            for(int i=0;i<devWarpStops.Length&&devWarpIndex!=target;i++)Input(dir:1);
            return Input(confirm:true);
        }
    }
}
