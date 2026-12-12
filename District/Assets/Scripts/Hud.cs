using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly Color32 amber=Ink(0xffbd60),paper=Ink(0xfff5dc),dark=Ink(0x0c1a25,233);
    GUIStyle textStyle;
    bool legend,rode;
    float drivingIntro;
    void Fill(Rect area,Color color){
        GUI.color=color;GUI.DrawTexture(area,Texture2D.whiteTexture);GUI.color=Color.white;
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
        if(Event.current.type!=EventType.Repaint||cam==null||!chart)return;
        textStyle??=new GUIStyle(GUI.skin.label){padding=new RectOffset(0,0,0,0)};
        float scale=Clamp(Min(Screen.width/1250f,Screen.height/760f),.78f,1.75f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Screen.width/scale,h=Screen.height/scale;
        string place=Inside?"Kavárna Ranní":Target.y<14?(Target.x>129?"Štefánikova":Target.x>118&&Target.y<0?"Březnická":"třída Tomáše Bati"):Target.x>101&&Target.x<110&&Target.y>88?"Dvacátá":Abs(Target.y-84)<10?"J. A. Bati":Target.y>99?"Areál Svit":Target.x>0?"Baťův mrakodrap":"Areál Svit";
        // Brick-red building number and two lines of type echo the façade signs.
        Fill(new(22,21,42,42),Ink(0xba402c));Fill(new(22,21,42,2),Ink(0xffac69));
        Caption(new(22,20,42,42),"21",24,paper,true);
        Type(new(76,19,250,17),"Z L Í N    /    S V I T",11,amber,true);
        Type(new(75,35,310,30),place,21,paper,true);
        Map(w,h);
        if(driving){
            Type(new(w-170,h-82,97,53),RoundToInt(Abs(speed)*3.6f).ToString("00"),41,paper,true,TextAnchor.MiddleRight);
            Type(new(w-66,h-55,53,21),"km/h",14,amber,true);
            Fill(new(w-134,h-26,109,3),dark);Fill(new(w-134,h-26,109*Abs(speed)/15,3),amber);
        }
        void Hint(float x,float y,string key,string text,float width){
            Fill(new(x,y,width,29),dark);Fill(new(x+4,y+4,22,21),amber);
            Caption(new(x+4,y+3,22,22),key,14,Ink(0x122336),true);
            Caption(new(x+33,y,width-36,29),text,14,paper,true,TextAnchor.MiddleLeft);
        }
        bool show=legend||(!rode&&clock<7)||driving&&clock<drivingIntro;
        if(show){
            string info=driving?"W / S   Plyn a brzda     A / D   Řízení     Mezerník   Ruční brzda":"WASD   Chůze     Shift   Běh     P   Pauza a zvuk";
            float len=driving?452:330;
            Fill(new(w-22-len,22,len,30),dark);Caption(new(w-22-len,22,len,30),info,14,paper);
        }
        if(show){
            Fill(new(w-405,55,383,26),dark);
            Caption(new(w-405,55,383,26),"Pravé tlačítko / ← →   Otočit     Kolečko   Zoom     R   Vrátit",13,paper);
        }
        Type(new(w-185,show?84:22,162,20),"H   Ovládání",13,paper,true,TextAnchor.MiddleRight);
        MissionHud(w,h,scale);
        if(warned>clock){
            float len=Max(212,warning.Length*8.2f+30);
            Fill(new(w/2-len/2,h-73,len,31),dark);Caption(new(w/2-len/2,h-73,len,31),warning,14,amber,true);
        }else if(driving&&Abs(speed)<=1.3f&&job!=Job.Results)Hint(w/2-57,h-74,"E","Vystoupit",114);
        if(!driving&&job!=Job.Results){
            var p=cam.WorldToScreenPoint(Ground(foot,2.38f));
            var pos=new V(p.x/scale,h-p.y/scale-5);
            Icon(arrow,pos,16,dark,180);Icon(arrow,pos,12,amber,180);
            if(AtCounter)Hint(pos.x-100,pos.y-48,"E","Vzít poslední rozvoz",200);
            else if(AtDoorway)Hint(pos.x-74,pos.y-48,"E","Předat balík",148);
            else if(NearCar){
                var r=NearRide();
                Hint(pos.x-80,pos.y-48,"E",Refuse(r)!=null?"Jen auto Ranní":r.Alive?"Nastoupit":"Nastoupit · na odpis",160);
            }
        }
        if(job==Job.None&&!driving&&clock>3&&clock<15&&!rode){
            Fill(new(w/2-230,h-118,460,30),dark);
            Caption(new(w/2-230,h-118,460,30),"Kavárna Ranní hledá řidiče na poslední rozvoz. Zastav se u pultu.",13,paper,true);
        }
        GUI.matrix=Matrix4x4.identity;
    }
}
