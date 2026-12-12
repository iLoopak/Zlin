using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

// Mission banner, objective marker, car condition, Pozornost meter, results and the pause/mix menu.
public partial class District {
    static readonly Color32 teal=Ink(0x5fd0c4),alarm=Ink(0xff5a3c),good=Ink(0x9fd86b),dim=Ink(0x9aa7b0);
    bool paused;
    int menuItem;
    static string Clock(float t){int s=FloorToInt(t);return $"{s/60}:{s%60:00}";}
    static string Stars(int n)=>n<=0?"☆☆☆":new string('★',n)+new string('☆',3-n);
    V Screen2(Vector3 world,float scale,float h){var p=cam.WorldToScreenPoint(world);return new(p.x/scale,h-p.y/scale);}

    void MissionHud(float w,float h,float scale){
        Attention(w);
        if(job==Job.Active){
            float t=clock-jobStart;
            int stars=t<=goldTime?3:t<=silverTime?2:1;
            Fill(new(w/2-225,18,450,58),dark);Fill(new(w/2-225,18,3,58),amber);
            Type(new(w/2-210,22,260,20),"POSLEDNÍ ROZVOZ",13,amber,true);
            Type(new(w/2-210,42,330,28),Objective(),17,paper,true);
            Type(new(w/2+80,20,132,34),Clock(t),27,paper,true,TextAnchor.MiddleRight);
            Type(new(w/2+80,50,132,20),"bonus "+Stars(stars),12,stars==3?amber:dim,true,TextAnchor.MiddleRight);
            var goal=Goal();
            if(goal.HasValue)Marker(goal.Value,w,h,scale);
            if(carrying&&jobRide==null)
                foreach(var r in rides)if(r.mission&&r.Alive)Pin(Screen2(Ground(r.p,2.6f),scale,h),teal);
        }
        if(driving&&(clock-ride.hitAt<7||ride.health<65||job==Job.Active&&ride.health<100))Condition(w,h);
        if(job==Job.Results)Results(w,h);
        if(paused)PauseMenu(w,h);
    }
    void Pin(V p,Color32 col){Icon(arrow,p,19,dark,180);Icon(arrow,p,14,col,180);}
    void Marker(V goal,float w,float h,float scale){
        V p=Screen2(Ground(goal,2.4f),scale,h);
        float d=D(Target,goal);
        float pulse=.5f+.5f*Sin(clock*5);
        var safe=new Rect(46,96,w-92,h-150);
        if(safe.Contains(p)){
            Icon(disc,p+new V(0,-14),15+pulse*4,dark);Icon(disc,p+new V(0,-14),10+pulse*3,amber);
            Pin(p+new V(0,4),amber);
            if(d>6)Type(new(p.x-40,p.y-44,80,16),$"{RoundToInt(d)} m",12,paper,true,TextAnchor.MiddleCenter);
            return;
        }
        V c=new(w/2,h/2),dir=(p-c).normalized;
        float k=Min(Abs((safe.width/2)/Max(.001f,Abs(dir.x))),Abs((safe.height/2)/Max(.001f,Abs(dir.y))));
        V edge=c+dir*k;
        float angle=Atan2(dir.x,-dir.y)*Rad2Deg;
        Icon(arrow,edge,30,dark,angle);Icon(arrow,edge,23+pulse*3,amber,angle);
        Type(new(edge.x-40,edge.y+16,80,16),$"{RoundToInt(d)} m",12,paper,true,TextAnchor.MiddleCenter);
    }
    void Condition(float w,float h){
        float hp=ride.health/100;
        Color32 col=hp>.6f?good:hp>.3f?amber:alarm;
        Fill(new(w-196,h-116,174,32),dark);
        Type(new(w-188,h-114,100,16),ride.Alive?"STAV VOZU":"NA ODPIS",11,ride.Alive?paper:alarm,true);
        Type(new(w-110,h-114,80,16),$"{RoundToInt(ride.health)} %",12,col,true,TextAnchor.MiddleRight);
        Fill(new(w-188,h-96,158,5),Ink(0x26323c));Fill(new(w-188,h-96,158*hp,5),col);
    }
    void Attention(float w){
        int lv=Level;
        if(lv==0&&attentionShown<.02f)return;
        Fill(new(22,86,212,lv>0?52:26),dark);
        Type(new(30,89,114,20),"POZORNOST",12,lv==2?alarm:amber,true);
        for(int i=0;i<2;i++){
            Icon(disc,new V(160+i*22,99),15,Ink(0x26323c));
            if(lv>i)Icon(disc,new V(160+i*22,99),11,lv==2?alarm:amber);
        }
        if(lv==0)return;
        if(patrol!=null&&!patrol.leaving)Type(new(196,89,36,20),"⚑",13,FloorToInt(clock*4)%2==0?teal:alarm,true);
        float need=lv==2?calmAlarm:calmNotice;
        float progress=Clamp01(calm/Max(.01f,need));
        string state=driving&&Abs(speed)>=calmSpeed?"Zpomal, ať pozornost klesne":
            (lv==2?"Hlídka":"Klid")+" · do poklesu "+CeilToInt(Max(0,need-calm))+" s";
        if(WaitingForPatrol){
            float left=Max(0,dispatchAt-clock);
            state=left>0?$"Policie · výjezd za {CeilToInt(left)} s":"Hlídka čeká na volno";
            progress=1-Clamp01(left/Max(1,patrolDelay));
        }
        Fill(new(30,111,196,4),Ink(0x26323c));
        Fill(new(30,111,196*progress,4),WaitingForPatrol?amber:teal);
        Type(new(30,117,196,17),state,11,WaitingForPatrol?amber:paper);
    }
    void Results(float w,float h){
        var s=last;
        float x=w/2-240,y=h/2-150;
        Fill(new(x,y,480,292),dark);Fill(new(x,y,480,3),amber);
        Type(new(x+26,y+16,300,22),"POSLEDNÍ ROZVOZ",13,amber,true);
        Type(new(x+26,y+38,420,34),"Doručeno vrátnému budovy 12",22,paper,true);
        void Row(float yy,string what,string value,int stars,string tip){
            Type(new(x+26,yy,170,24),what,15,dim,true);
            Type(new(x+190,yy,120,24),value,18,paper,true);
            Type(new(x+300,yy,80,24),stars<0?"":Stars(stars),15,stars>=3?amber:paper,true);
            Type(new(x+370,yy,84,24),tip,15,amber,true,TextAnchor.MiddleRight);
        }
        Row(y+90,"Čas doručení",Clock(s.time),s.timeStars,$"+{s.timeTip} Kč");
        Row(y+122,"Stav vozu",s.usedCar?$"{RoundToInt(s.health)} %":"bez auta",s.carStars,$"+{s.carTip} Kč");
        Type(new(x+190,y+146,260,16),s.usedCar?(jobRide.Alive?jobRide.label:jobRide.label+" · na odpis"):"balík došel pěšky",11,dim);
        Row(y+170,"Pozornost",s.patrols>0?"hlídka vyjela":s.hits>0?$"{s.hits}× náraz":"bez incidentu",-1,"");
        Fill(new(x+26,y+204,428,1),Ink(0x3a4855));
        Type(new(x+26,y+212,240,24),"Spropitné",15,paper,true);
        Type(new(x+300,y+210,154,28),$"{s.timeTip+s.carTip} Kč",21,amber,true,TextAnchor.MiddleRight);
        void Key(float xx,string key,string text){
            Fill(new(xx,y+250,24,22),amber);Caption(new(xx,y+249,24,23),key,13,Ink(0x122336),true);
            Caption(new(xx+32,y+248,150,26),text,14,paper,true,TextAnchor.MiddleLeft);
        }
        Key(x+26,"R","Zkusit znovu");Key(x+196,"E","Volná jízda");
        Type(new(x+330,y+252,128,20),"čas je jen bonus",10,dim,false,TextAnchor.MiddleRight);
    }

    // Pause: four mix buses plus mission actions. Keyboard only, values persist.
    string[] MenuItems()=>job==Job.Active?new[]{"","","","","Pokračovat","Začít rozvoz znovu","Zrušit rozvoz"}:new[]{"","","","","Pokračovat"};
    void Pause(bool on){if(on){atlasOpen=false;interact=false;offer=null;}paused=on;menuItem=on?0:menuItem;UiSound(on?"ui.confirm":"ui.tick");}
    void UiSound(string clip)=>Play2D(clip,.5f);
    void Menu(Keyboard k){
        var items=MenuItems();
        if(k.upArrowKey.wasPressedThisFrame||k.wKey.wasPressedThisFrame){menuItem=(menuItem+items.Length-1)%items.Length;UiSound("ui.tick");}
        if(k.downArrowKey.wasPressedThisFrame||k.sKey.wasPressedThisFrame){menuItem=(menuItem+1)%items.Length;UiSound("ui.tick");}
        if(menuItem<4){
            float d=(k.rightArrowKey.wasPressedThisFrame||k.dKey.wasPressedThisFrame?.05f:0)-(k.leftArrowKey.wasPressedThisFrame||k.aKey.wasPressedThisFrame?.05f:0);
            if(d!=0){bus[menuItem]=Clamp01(Round((bus[menuItem]+d)*20)/20);PlayerPrefs.SetFloat("zvuk."+menuItem,bus[menuItem]);UiSound("ui.tick");}
            return;
        }
        if(!(k.enterKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame))return;
        UiSound("ui.confirm");
        if(menuItem==5)BeginJob(true);
        if(menuItem==6)AbortJob();
        Pause(false);
    }
    void PauseMenu(float w,float h){
        var items=MenuItems();
        float x=w/2-210,y=h/2-40-items.Length*17;
        float height=78+items.Length*34;
        Fill(new(0,0,w,h),Ink(0x0c1a25,120));
        Fill(new(x,y,420,height),dark);Fill(new(x,y,420,3),amber);
        Type(new(x+24,y+14,200,22),"PAUZA · ZVUK",13,amber,true);
        for(int i=0;i<items.Length;i++){
            float yy=y+46+i*34;bool sel=i==menuItem;
            if(sel)Fill(new(x+12,yy-2,396,30),Ink(0x26384a));
            if(i<4){
                Type(new(x+24,yy,120,26),busNames[i],15,sel?amber:paper,true);
                Fill(new(x+150,yy+11,190,5),Ink(0x26323c));Fill(new(x+150,yy+11,190*bus[i],5),sel?amber:teal);
                Type(new(x+346,yy,52,26),$"{RoundToInt(bus[i]*100)} %",13,paper,true,TextAnchor.MiddleRight);
            }else Type(new(x+24,yy,360,26),items[i],15,sel?amber:paper,true);
        }
        Caption(new(x,y+height-26,420,20),"↑ ↓ vybrat    ← → hlasitost    Enter potvrdit    P zpět",11,dim);
    }
}
