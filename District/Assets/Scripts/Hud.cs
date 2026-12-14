using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly Color32 amber=Ink(0xeebc63),paper=Ink(0xf6ebcd),dark=Ink(0x142629,242);
    GUIStyle textStyle;
    bool legend,rode;
    float drivingIntro;
    void Fill(Rect area,Color color){
        GUI.color=color.linear;GUI.DrawTexture(area,Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Caption(Rect area,string s,int size,Color color,bool bold=false,TextAnchor anchor=TextAnchor.MiddleCenter,Font font=null){
        textStyle.font=font?font:BodyFace(s,bold);
        textStyle.fontSize=size;textStyle.fontStyle=bold&&!textStyle.font?FontStyle.Bold:FontStyle.Normal;
        textStyle.normal.textColor=color;textStyle.alignment=anchor;GUI.Label(area,s,textStyle);
    }
    void Type(Rect area,string s,int size,Color color,bool bold=false,TextAnchor anchor=TextAnchor.MiddleLeft){
        Rect r=area;r.y+=1.35f;r.x+=.6f;Caption(r,s,size,dark,bold,anchor);
        Caption(area,s,size,color,bold,anchor);
    }
    float HudScale=>Clamp(Min(Screen.width/1250f,Screen.height/760f),.48f,2.1f);
    static string PlaceLabel(V point,bool inside=false,bool underground=false){
        if(inside)return "Kavárna Ranní";
        if(underground)return AtGahurova(point)?"Podchod · Gahurova":"Podchod · náměstí Práce";
        string place=point.y<14?(point.x>129?"Štefánikova":point.x>118&&point.y<0?"Březnická":"třída Tomáše Bati"):point.x>101&&point.x<110&&point.y>88?"Dvacátá":Abs(point.y-84)<10?"J. A. Bati":point.y>99?"Areál Svit":point.x>0?"Baťův mrakodrap":"Areál Svit";
        if(point.y< -22)place=point.x<129&&point.y> -76?"Březnická":point.x<157&&point.y< -121?"Velké kino":point.x>222&&point.y< -82?"Obchodní dům":point.x>224&&point.y> -62?"Tržnice":"náměstí Práce";
        else if(point.x>193)place=point.y>91?(point.x<214?"Desátá":point.x>302?"Trávník":"Dům kultury"):point.y>79?"J. A. Bati":point.y>Street(point.x)+5?"náměstí Práce":point.y>EastZ(point.x)+8?"třída Tomáše Bati":point.y<EastZ(point.x)-4?"náměstí Práce":"Štefánikova";
        if(point.y>145)place=NorthName(point);
        if(point.x>=CentreJoin)place=CentreName(point);
        if(OnCentreNorth(point))place="Vodní · Sad Svobody";
        else if(point.y>328)place=VillaGrounds(point)?"Vila Tomáše Bati":HillsideName(point);
        return place;
    }
    string DistrictName=>OnCentreNorth(Target)?"CENTRUM":OnVrsavaTrail(Target)&&Target.x>=1981?"VRŠAVA":Target.y>803?"JIŽNÍ SVAHY":Target.y>328?"ČEPKOV":Target.x>=CentreJoin?"CENTRUM":Target.y>145?"SVIT":Target.y< -22?"CENTRUM":Target.x>193?"PRÁCE":"SVIT";
    string StreetName=>TowerElevated?(tower.lift.Busy?"Výtah · Jednadvacítka":TowerStopNames[tower.lift.Floor]):
        DepartmentRaised?"Obchodní dům · galerie":PlaceLabel(Target,Inside,PlayerUnderpass);

    void StreetHeading(float w){
        // No opaque panels hanging over the street. Feather only the two
        // text corners and leave the centre clear for live mission prompts.
        CornerShade(new(0,0,490,122));
        Knight(24,22,39,deskBrass);
        Ledger(new(77,14,282,27),atmosphere?DistrictName+"   "+Zlin.Atmosphere.AtmosphereState.Clock(atmosphere.HourOfDay):DistrictName,14,deskBrass);
        Display(new(75,32,308,46),StreetName,29,chalk);

        bool lesson=!legend&&(!rode&&clock-shiftStarted<7||driving&&clock<drivingIntro);
        CornerShade(new(w-452,0,452,lesson?128:86),true);
        KeyHint(w-273,23,"H",legend?"Zavřít":"Nápověda");
        KeyHint(w-129,23,"Esc","Pauza",66);

        if(legend){
            float x=w-317;
            DispatchCard(new(x,68,295,GalleryAllowed?354:321),deskBrass);
            float top=81;
            void Entry(string key,string action){
                Ledger(new(x+16,top,100,29),key,14,deskBrass);
                Caption(new(x+122,top,168,29),action,15,chalk,false,TextAnchor.MiddleLeft);
                top+=33;
            }
            Entry("W A S D",driving?"Jízda a řízení":"Chůze");
            Entry(driving?"Mezerník":"Shift",driving?"Ruční brzda":"Běh");
            Entry("E",driving?"Vystoupit":"Nastoupit / použít");
            Entry(ShoulderView?"Myš":"Pravá myš","Otáčení kamery");
            Entry("Kolečko","Přiblížení");
            Entry("R","Srovnat kameru");
            Entry("M","Městský plán");
            Entry("P","Pauza a nastavení");
            Entry("Esc","Pauza / zpět");
            if(GalleryAllowed)Entry("K","Světelné terče");
        }else if(lesson){
            Ledger(new(w-370,56,341,28),driving?"WASD  Jízda   Mezerník  Brzda":"WASD  Chůze   Shift  Běh",15,chalk,TextAnchor.MiddleRight);
        }
    }
    void OnGUI(){
        if(driveYard){YardHud();return;}
        if((hideHud&&desk==DeskPage.Play&&!StoryTalking&&!RallyActive&&!ServiceActive&&!ArchiveActive&&!KilnActive&&job!=Job.Results)||Event.current.type!=EventType.Repaint||cam==null||!chart)return;
        textStyle??=new GUIStyle(GUI.skin.label){padding=new RectOffset(0,0,0,0),wordWrap=false};
        float scale=HudScale;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Screen.width/scale,h=Screen.height/scale;
        if(desk!=DeskPage.Play){
            DrawDesk(w,h);GUI.matrix=Matrix4x4.identity;return;
        }
        if(InOpening){
            OpeningHud(w,h);
            GUI.matrix=Matrix4x4.identity;return;
        }
        if(KilnActive){KilnHud(w,h,scale);GUI.matrix=Matrix4x4.identity;return;}
        if(ArchiveActive){ArchiveHud(w,h,scale);GUI.matrix=Matrix4x4.identity;return;}
        if(ServiceActive){ServiceHud(w,h,scale);GUI.matrix=Matrix4x4.identity;return;}
        if(RallyActive){RallyHud(w,h,scale);GUI.matrix=Matrix4x4.identity;return;}
        if(odvoz.Talking&&!paused){OdvozHud(w,h,scale);GUI.matrix=Matrix4x4.identity;return;}
        if(ranni.Talking&&!paused){RanniHud(w,h,scale);GUI.matrix=Matrix4x4.identity;return;}
        float border=Target.y>328&&Target.y<552?float.PositiveInfinity:driving?DriveZoneEdge(Target):ZoneEdge(Target);
        bool inStredova=StredovaPlace(Target)!=null;
        if(job!=Job.Active&&!ranni.Active&&!odvoz.Active&&border<(driving?20:8)){
            bool trailWalk=!driving&&OnVrsavaTrail(Target);
            bool trailCar=driving&&!inStredova&&StredovaDriveEdge(Target)<0&&vrsava!=null&&Target.x>881&&Target.x<901&&Target.y>1029&&Target.y<1066;
            if(inStredova&&driving&&NearStredovaCap(Target))
                Type(new(w/2-186,33,372,26),"Otočení přes Středovou",16,amber,true,TextAnchor.MiddleCenter);
            else if(trailCar)Type(new(w/2-170,33,340,26),"Dál k Vršavě pěšky",16,amber,true,TextAnchor.MiddleCenter);
            else if(trailWalk&&Target.x>2604&&D(Target,new V(2611.95f,1254.49f))<10)
                Type(new(w/2-156,33,312,26),"Konec pěšího úseku",16,amber,true,TextAnchor.MiddleCenter);
            else if(!trailWalk&&!inStredova)Type(new(w/2-120,33,240,26),"Hranice mapy · "+CeilToInt(border)+" m",16,amber,true,TextAnchor.MiddleCenter);
        }
        if(atlasOpen&&!paused&&job!=Job.Results){Map(w,h);GUI.matrix=Matrix4x4.identity;return;}
        StreetHeading(w);
        Map(w,h);
        StoryHandoffHud(w,h);
        if(driving)DrivingReadout(w,h);
        CivilianCaption(w,h,scale);
        void Hint(float x,float y,string key,string text,float width){
            Fill(new(x,y,width,29),dark);DispatchKey(new(x+4,y+4,22,21),key,amber);
            Caption(new(x+33,y,width-36,29),text,14,paper,true,TextAnchor.MiddleLeft);
        }
        if(warned>clock){
            float len=Max(212,warning.Length*8.2f+30);
            Fill(new(w/2-len/2,h-73,len,31),dark);Caption(new(w/2-len/2,h-73,len,31),warning,14,amber,true);
        }else if(driving&&!odvoz.Active&&ride.vel.sqrMagnitude<=1.3f*1.3f&&job!=Job.Results)Hint(w/2-57,h-74,"E","Vystoupit",114);
        if(!driving&&job!=Job.Results){
            var p=cam.WorldToScreenPoint(below?P(foot,LowLevel(foot.x,foot.y)+2.38f):P(foot,HeroFooting(foot)+2.27f));
            var pos=new V(p.x/scale,h-p.y/scale-5);
            // A compressed shoulder view can put the old above-head hint behind the lens.
            if(ShoulderView)pos=new(w*.5f,h-116);
            else {Icon(arrow,pos,16,dark,180);Icon(arrow,pos,12,amber,180);}
            if(TowerCanChoose&&towerCard==0)Hint(pos.x-78,pos.y-48,"E","Vybrat patro",156);
            else if(AtTowerExhibit&&towerCard==0)Hint(pos.x-96,pos.y-48,"E",tower.lift.Floor==1?"Prohlédnout výkres":"Rozhlédnout se",192);
            else if(AtDepartmentView&&towerCard==0)Hint(pos.x-95,pos.y-48,"E","Podívat se do atria",190);
            else if(TowerElevated||DepartmentRaised){}
            else if(storyJourney&&AtOdvozMuster)Hint(pos.x-108,pos.y-48,"G","Zahájit Odvoz",216);
            else if(AtCounter&&!ranni.Active&&!odvoz.Active){
                if(!storyJourney)Hint(pos.x-100,pos.y-112,"G","Příběh · Odvoz",200);
                Hint(pos.x-100,pos.y-80,"F","Příběh · Ranní",200);
                Hint(pos.x-100,pos.y-48,"E","Vzít poslední rozvoz",200);
            }
            else if(KilnCanStart)Hint(pos.x-121,pos.y-48,"L","Příběh · Kotelna",242);
            else if(ArchiveCanStart)Hint(pos.x-121,pos.y-48,"Y","Příběh · Myčka",242);
            else if(ServiceCanStart)Hint(pos.x-121,pos.y-48,"N","Příběh · Noční služební",242);
            else if(RallyCanStart)Hint(pos.x-121,pos.y-48,"B","Příběh · Barumka",242);
            else if(AtDoorway)Hint(pos.x-74,pos.y-48,"E","Předat balík",148);
            else if(!odvoz.Active&&NearCar&&!(AtRanniGoal&&ranni.DoorsOpen)){
                var r=NearRide();
                Hint(pos.x-80,pos.y-48,"E",Refuse(r)!=null?"Jen auto Ranní":r.Alive?"Nastoupit":"Nastoupit · na odpis",160);
            }
            else if(NearbyTakeover() is Ride next){
                bool occupied=next.trafficSource!=null;
                var anchor=Ground(occupied?next.trafficSource.p:next.p,profiles[next.style].height+.55f);
                if(!ShoulderView||cam.WorldToScreenPoint(anchor).z>cam.nearClipPlane)
                    Pin(Screen2(anchor,scale,h),offer==next?alarm:amber);
                string text=offer==next?(occupied?"Potvrdit převzetí":"Potvrdit krádež")
                    :(occupied?"Obsazené auto · ":"Prázdné auto · ")+next.label;
                Hint(pos.x-116,pos.y-48,"E",text,232);
                if(offer==next)Fill(new(pos.x-94,pos.y-21,188*Clamp01((offerUntil-clock)/confirmWindow),2),alarm);
            }
        }
        if(!gallery.active&&job==Job.None&&!ranni.Active&&!odvoz.Active&&!driving&&!AtCounter&&!PassActive&&!Inside&&!StoryGuidePinned&&!legend&&clock-shiftStarted>3&&clock-shiftStarted<15&&!rode){
            var tip=new Rect(w/2-241,h-122,482,37);
            Fill(tip,dark);
            Caption(tip,"U pultu:    F   Ranní    /    G   Odvoz    /    E   Poslední rozvoz",15,chalk,true);
        }
        if(gallery.active&&!paused)GalleryHud(w,h,scale);
        if(!TowerElevated&&!DepartmentRaised)PassportHud(w,h,scale);
        RanniHud(w,h,scale);
        OdvozHud(w,h,scale);
        MissionHud(w,h,scale);
        TowerHud(w,h);
        GUI.matrix=Matrix4x4.identity;
    }
}
