using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly Color32 amber=Ink(0xffbd60),paper=Ink(0xfff5dc),dark=Ink(0x0b161b,232);
    GUIStyle textStyle;
    bool legend,rode;
    float drivingIntro;
    void Fill(Rect area,Color color){
        GUI.color=color.linear;GUI.DrawTexture(area,Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Caption(Rect area,string s,int size,Color color,bool bold=false,TextAnchor anchor=TextAnchor.MiddleCenter){
        textStyle.fontSize=size;textStyle.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        textStyle.normal.textColor=color;textStyle.alignment=anchor;GUI.Label(area,s,textStyle);
    }
    void Type(Rect area,string s,int size,Color color,bool bold=false,TextAnchor anchor=TextAnchor.MiddleLeft){
        Rect r=area;r.y+=1.35f;r.x+=.6f;Caption(r,s,size,dark,bold,anchor);
        Caption(area,s,size,color,bold,anchor);
    }
    void OnGUI(){
        if((hideHud&&!paused&&!StoryTalking&&job!=Job.Results)||Event.current.type!=EventType.Repaint||cam==null||!chart)return;
        textStyle??=new GUIStyle(GUI.skin.label){padding=new RectOffset(0,0,0,0)};
        float scale=Clamp(Min(Screen.width/1250f,Screen.height/760f),.48f,2.1f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Screen.width/scale,h=Screen.height/scale;
        if(InOpening){
            OpeningHud(w,h);
            if(paused)PauseMenu(w,h);
            GUI.matrix=Matrix4x4.identity;return;
        }
        if(odvoz.Talking&&!paused){OdvozHud(w,h,scale);GUI.matrix=Matrix4x4.identity;return;}
        if(ranni.Talking&&!paused){RanniHud(w,h,scale);GUI.matrix=Matrix4x4.identity;return;}
        string place=Inside?"Kavárna Ranní":Target.y<14?(Target.x>129?"Štefánikova":Target.x>118&&Target.y<0?"Březnická":"třída Tomáše Bati"):Target.x>101&&Target.x<110&&Target.y>88?"Dvacátá":Abs(Target.y-84)<10?"J. A. Bati":Target.y>99?"Areál Svit":Target.x>0?"Baťův mrakodrap":"Areál Svit";
        if(below)place="Podchod · náměstí Práce";
        else if(Target.y< -22)place=Target.x<129&&Target.y> -76?"Březnická":Target.x<157&&Target.y< -121?"Velké kino":Target.x>222&&Target.y< -82?"Obchodní dům":Target.x>224&&Target.y> -62?"Tržnice":"náměstí Práce";
        else if(Target.x>193)place=Target.y>91?(Target.x<214?"Desátá":Target.x>302?"Trávník":"Dům kultury"):Target.y>79?"J. A. Bati":Target.y>Street(Target.x)+5?"náměstí Práce":Target.y>EastZ(Target.x)+8?"třída Tomáše Bati":Target.y<EastZ(Target.x)-4?"náměstí Práce":"Štefánikova";
        if(Target.y>145)place=NorthName(Target);
        float border=Min(Min(334-Target.x,Target.x+124),Min(NorthLimit-Target.y,Min(Target.y+150,Max(Target.y+22,Target.x-86))));
        if(job!=Job.Active&&!ranni.Active&&!odvoz.Active&&border<(driving?20:8))Type(new(w/2-120,33,240,26),"Hranice mapy · "+CeilToInt(border)+" m",16,amber,true,TextAnchor.MiddleCenter);
        if(atlasOpen&&!paused&&job!=Job.Results){Map(w,h);GUI.matrix=Matrix4x4.identity;return;}
        string district=Target.y>145?"SVIT":Target.y< -22?"CENTRUM":Target.x>193?"PRÁCE":"SVIT";
        float length=Max(187,place.Length*11.7f+31);
        Fill(new(21,21,length,59),dark);
        Fill(new(21,21,5,59),Ink(0xe65a38));
        Caption(new(39,26,length-22,18),"Z L Í N    /    "+district,12,amber,true,TextAnchor.MiddleLeft);
        Caption(new(38,42,length-16,31),place,20,paper,true,TextAnchor.MiddleLeft);
        Map(w,h);
        if(driving){
            Fill(new(w-159,h-88,137,64),dark);
            Caption(new(w-157,h-86,79,56),RoundToInt(Abs(speed)*3.6f).ToString("00"),40,paper,true,TextAnchor.MiddleRight);
            Caption(new(w-68,h-61,49,22),"km/h",14,amber,true);
            Fill(new(w-148,h-33,115,3),Ink(0x46525b));Fill(new(w-148,h-33,115*Clamp01(Abs(speed)/15),3),amber);
        }
        void Hint(float x,float y,string key,string text,float width){
            Fill(new(x,y,width,29),dark);Fill(new(x+4,y+4,22,21),amber);
            Caption(new(x+4,y+3,22,22),key,14,Ink(0x122336),true);
            Caption(new(x+33,y,width-36,29),text,14,paper,true,TextAnchor.MiddleLeft);
        }
        Fill(new(w-214,21,192,32),dark);
        Caption(new(w-214,21,192,32),"M   Mapa       H   Ovládání",14,paper,true);
        if(legend){
            string[] keys={"W A S D",driving?"Mezerník":"Shift","E","Pravá myš","Kolečko","R","M","P","Esc"};
            string[] actions={driving?"Jízda a řízení":"Chůze",driving?"Ruční brzda":"Běh",driving?"Vystoupit":"Nastoupit","Otáčení kamery","Přiblížení","Srovnat kameru","Městský plán","Pauza a zvuk","Ukončit hru"};
            Fill(new(w-308,58,286,GalleryAllowed?350:317),dark);
            if(GalleryAllowed){
                Caption(new(w-294,363,91,32),"K",15,amber,true,TextAnchor.MiddleLeft);
                Caption(new(w-185,363,157,32),"Světelné terče",15,paper,false,TextAnchor.MiddleLeft);
            }
            for(int j=0;j<keys.Length;j++){
                float top=66+33*j;
                Caption(new(w-294,top,91,32),keys[j],15,amber,true,TextAnchor.MiddleLeft);
                Caption(new(w-185,top,157,32),actions[j],15,paper,false,TextAnchor.MiddleLeft);
            }
        }else if(!rode&&clock<7||driving&&clock<drivingIntro){
            string info=driving?"WASD   Jízda      Mezerník   Brzda":"WASD   Chůze      Shift   Běh";
            Fill(new(w-288,57,266,30),dark);Caption(new(w-288,57,266,30),info,14,amber,true);
        }
        if(warned>clock){
            float len=Max(212,warning.Length*8.2f+30);
            Fill(new(w/2-len/2,h-73,len,31),dark);Caption(new(w/2-len/2,h-73,len,31),warning,14,amber,true);
        }else if(driving&&!odvoz.Active&&ride.vel.sqrMagnitude<=1.3f*1.3f&&job!=Job.Results)Hint(w/2-57,h-74,"E","Vystoupit",114);
        if(!driving&&job!=Job.Results){
            var p=cam.WorldToScreenPoint(below?P(foot,LowLevel(foot.x,foot.y)+2.38f):Ground(foot,2.38f));
            var pos=new V(p.x/scale,h-p.y/scale-5);
            Icon(arrow,pos,16,dark,180);Icon(arrow,pos,12,amber,180);
            if(AtCounter&&!ranni.Active&&!odvoz.Active){
                Hint(pos.x-100,pos.y-112,"G","Příběh · Odvoz",200);
                Hint(pos.x-100,pos.y-80,"F","Příběh · Ranní",200);
                Hint(pos.x-100,pos.y-48,"E","Vzít poslední rozvoz",200);
            }
            else if(AtDoorway)Hint(pos.x-74,pos.y-48,"E","Předat balík",148);
            else if(!odvoz.Active&&NearCar&&!(AtRanniGoal&&ranni.DoorsOpen)){
                var r=NearRide();
                Hint(pos.x-80,pos.y-48,"E",Refuse(r)!=null?"Jen auto Ranní":r.Alive?"Nastoupit":"Nastoupit · na odpis",160);
            }
            else if(NearStreetCar() is Ride next){
                Pin(Screen2(Ground(next.p,profiles[next.style].height+.55f),scale,h),offer==next?alarm:amber);
                string text=offer==next?"Potvrdit krádež":"Ukrást · "+next.label;
                Hint(pos.x-94,pos.y-48,"E",text,188);
                if(offer==next)Fill(new(pos.x-94,pos.y-21,188*Clamp01((offerUntil-clock)/confirmWindow),2),alarm);
            }
        }
        if(!gallery.active&&job==Job.None&&!ranni.Active&&!odvoz.Active&&!driving&&!AtCounter&&!PassActive&&!Inside&&clock>3&&clock<15&&!rode){
            Fill(new(w/2-230,h-118,460,30),dark);
            Caption(new(w/2-230,h-118,460,30),"U pultu:    F   Ranní    /    G   Odvoz    /    E   Poslední rozvoz",13,paper,true);
        }
        if(gallery.active&&!paused)GalleryHud(w,h,scale);
        PassportHud(w,h,scale);
        RanniHud(w,h,scale);
        OdvozHud(w,h,scale);
        MissionHud(w,h,scale);
        GUI.matrix=Matrix4x4.identity;
    }
}
