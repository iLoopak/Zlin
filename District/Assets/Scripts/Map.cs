using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    Texture2D chart,arrow,disc;
    byte[] chartBytes;
    const int mapW=(EastLimit+146)*2,mapH=(NorthLimit+192)*2;
    static V Chart(V p)=>new(270+p.x*2,360+p.y*2);
    void BakeChart(){
        KeepCivilianPavement();
        // Match the dispatch ink in linear IMGUI. Convert each survey index
        // once, not every texel. 213 is a map edge, not a highlighted route.
        var palette=new Color32[256];
        for(int i=0;i<palette.Length;i++){
            Color colour=Ink(i switch{
                0 or 16=>0x0e1921,88=>0x338599,35=>0x3e4c54,27=>0x22423e,56=>0x405058,54=>0x405350,
                137=>0x99acac,50=>0x354b46,80=>0x1b2b36,164=>0x824333,213=>0x5b797b,_=>0xecaf62},237);
            palette[i]=colour.linear;
        }
        Color32 rim=((Color)Ink(0x789394,166)).linear;
        var pixels=new Color32[mapW*mapH];
        for(int i=0;i<pixels.Length;i++){
            int u=i%mapW,v=i/mapW;
            float dx=Min(u,mapW-u),dy=Min(v,mapH-v);
            float edge=17-new V(Max(0,17-dx),Max(0,17-dy)).magnitude;
            if(edge<0)pixels[i]=Color.clear;
            else pixels[i]=edge<2?rim:palette[chartBytes[4*i]];
        }
        ColourBrezSplitPlan(pixels,palette);
        PrepareDevWarpStops();
        PrepareSignalSurveyCheck();
        PreparePodBabouAudit();
        PrepareCepkovBayAudit();
        PrepareCastleFitAudit();
        CaptureCastleCanopySurface();
        CaptureCastlePavingSurface();
        chartBytes=null;
        chart=new Texture2D(mapW,mapH,TextureFormat.RGBA32,true);
        chart.SetPixels32(pixels);chart.Apply(true,true);chart.wrapMode=TextureWrapMode.Clamp;
        BuildVrsavaChart();
        Texture2D Symbol(bool circle){
            var tex=new Texture2D(72,72,TextureFormat.RGBA32,true);
            for(int y=0;y<72;y++)for(int x=0;x<72;x++){
                float u=Abs(x-35.5f),v=y-35.5f;
                bool on=circle?u*u+v*v<1160:u<(34-v)*.405f&&v> -14-u*.54f;
                tex.SetPixel(x,y,on?Color.white:Color.clear);
            }
            tex.Apply(true,true);return tex;
        }
        disc=Symbol(true);arrow=Symbol(false);
    }
    void Icon(Texture2D tex,V p,float size,Color32 col,float angle=0){
        var old=GUI.matrix;
        GUI.matrix=old*Matrix4x4.TRS(p,Quaternion.Euler(0,0,angle),Vector3.one);
        GUI.color=((Color)col).linear;GUI.DrawTexture(new Rect(-size/2,-size/2,size,size),tex);GUI.color=Color.white;
        GUI.matrix=old;
    }
    // The survey stays at its native aspect. Keep the two margins available
    // for the key and the itinerary; don't print text over the street grid.
    void AtlasHeading(Rect area,float w,float h){
        float x=Max(28,area.x-348),span=area.x-x-34,y=area.y;
        Fill(new(0,0,w,h),Ink(0x071318,239));
        if(span>=235&&area.height>=456){
            Knight(x,y+3,34,deskBrass);
            Ledger(new(x+46,y+6,span-46,29),"ZLÍN",17,chalk);
            Display(new(x-1,y+39,span,73),"Plán města",51,chalk);
            Ledger(new(x,y+133,span,24),DistrictName,14,deskBrass);
            Display(new(x-1,y+150,span,49),StreetName,span<278?22:25,chalk);
            float top=y+239;
            void Entry(string name){
                Caption(new(x+34,top-16,span-34,32),name,16,chalk,false,TextAnchor.MiddleLeft);
                top+=37;
            }
            Icon(arrow,new(x+10,top),24,chalk);Entry("Tvoje poloha");
            Icon(disc,new(x+10,top),12,deskBrass);Entry("Místo");
            MapCar(new(x+10,top),false,Ink(0xff7857),12);Entry("Osobní vůz");
            MapCar(new(x+10,top),true,teal,12);Entry("Rozvoz Ranní");
            if(PassportAllowed&&!paused){
                PassSeal(new(x+10,top),14,false);Entry("Razítko do pasu");
                if(area.height>=545){
                    Ledger(new(x,top+23,span,27),"ZLÍNSKÝ PAS  "+stampCount+" / "+stamps.Count,14,passInk);
                    string tip=PassActive?(passMask==3?"Zpět do Ranní":"A + B, pak zpět do Ranní"):"J   U prvního stolu v Ranní";
                    Caption(new(x,top+53,span,27),tip,15,chalk,false,TextAnchor.MiddleLeft);
                }
            }
        }else Ledger(new(28,15,w-235,35),"ZLÍN   /   PLÁN MĚSTA",15,chalk);
        KeyHint(w-206,25,"Esc / M","Zavřít",89);
    }
    void MapCar(V pos,bool courier,Color32 color,float side){
        if(courier){
            Fill(new(pos.x-side*.5f-1,pos.y-side*.5f-1,side+2,side+2),deskInk);
            Fill(new(pos.x-side*.5f,pos.y-side*.5f,side,side),color);
        }else{
            Icon(disc,pos,side+3,deskInk);
            Icon(disc,pos,side,color);
            Icon(disc,pos,side*.4f,deskInk);
        }
    }

    // Reuse two small lists while the chart is open. First reserve the
    // player, compass, passport and active goals. Try both sides of each
    // symbol before letting lower-priority street names yield their place.
    readonly System.Collections.Generic.List<Rect> atlasInk=new(48);
    readonly System.Collections.Generic.List<(V dot,string text,Color32 color,bool left)> atlasPoints=new(36);
    void AtlasLabel(Rect area,V dot,string text,Color32 color,bool left=false,bool key=false,bool urgent=false){
        float width=key?18+text.Length*9.8f:14+text.Length*8.6f;
        float height=key?28:22;
        bool Try(float x,float y){
            if(x<area.x+2||x+width>area.xMax-2||y<area.y+2||y+height>area.yMax-2)return false;
            var box=new Rect(x,y,width,height);
            foreach(var r in atlasInk)
                if(box.x<r.xMax+2&&r.x<box.xMax+2&&box.y<r.yMax+2&&r.y<box.yMax+2)return false;
            if(key){
                // Link even an offset label to its station, never to the
                // neighbouring passport mark. This is a label, not a road.
                float dx=Clamp(dot.x,box.x,box.xMax)-dot.x;
                float dy=Clamp(dot.y,box.y,box.yMax)-dot.y;
                var stem=new Rect(dot.x+Min(0,dx)-2.5f,dot.y+Min(0,dy)-2.5f,Abs(dx)+5,Abs(dy)+5);
                atlasInk.Add(stem);
                Fill(stem,deskInk);
                Fill(new(stem.x+1,stem.y+1,stem.width-2,stem.height-2),deskBrass);
            }
            atlasInk.Add(box);
            Fill(box,key?deskBrass:Ink(0x0b181e,234));
            Caption(box,text,key?16:14,key?deskInk:color,true);
            return true;
        }
        float dx=key?23:urgent?12:9;
        float a=left?dot.x-dx-width:dot.x+dx,b=left?dot.x+dx:dot.x-dx-width;
        if(Try(a,dot.y-height*.5f)||Try(b,dot.y-height*.5f))return;
        float centre=Clamp(dot.x-width*.5f,area.x+2,area.xMax-width-2);
        if(Try(centre,dot.y-height-dx)||Try(centre,dot.y+dx))return;
        if(!key&&!urgent)return;
        // The player can stand on the selected stop. Make room for the
        // heading arrow rather than painting its label across the player.
        for(float space=key?29:21;space<=51;space+=11){
            if(Try(centre,dot.y-height-space)||Try(centre,dot.y+space))return;
            if(Try(dot.x+space,dot.y-height*.5f)||Try(dot.x-width-space,dot.y-height*.5f))return;
        }
    }

    bool atlasOpen;
    void ToggleCityPlan(){
        if(!shiftOpen||desk!=DeskPage.Play||paused||InOpening||KilnActive||ArchiveActive||ServiceActive||
            RallyActive||StoryTalking||job==Job.Results)return;
        atlasOpen=!atlasOpen;
        if(atlasOpen){PrepareStoryGuide();ResetDevWarpSheet();}
    }
    readonly struct AtlasView {
        public readonly Rect area;
        public readonly float ratio,left,bottom,sidebar;
        public AtlasView(Rect area,float ratio,float left,float bottom,float sidebar){
            this.area=area;this.ratio=ratio;this.left=left;this.bottom=bottom;this.sidebar=sidebar;
        }
        public V At(V p){
            V q=Chart(p);
            return new(area.x+(q.x-left)*ratio,area.yMax-(q.y-bottom)*ratio);
        }
        public bool Visible(V p)=>p.x>=area.x+7&&p.x<=area.xMax-7&&p.y>=area.y+7&&p.y<=area.yMax-7;
    }
    AtlasView CityAtlasView(float w,float h,bool full,bool warpSheet){
        float planW=PlanWidth,planH=PlanHeight;
        float width=full?Min(Max(1,w-114),Max(1,h-148)*planW/planH):208;
        float height=full?width*planH/planW:139;
        float x=full?(w-width)/2:23,y=full?(h-height)/2+6:h-height-47;
        float sidebar=full&&!warpSheet&&StoryGuideLayout(w,h)?Min(286,w*.33f):0;
        var area=warpSheet?DevWarpMapArea(w,h,planW,planH):StoryGuideMapRect(w,new Rect(x,y,width,height),sidebar);
        // A full atlas is an overview, not the player-centred minimap.
        if(full)return new(area,area.width/planW,0,0,sidebar);
        V focus=Chart(Target);
        float span=driving?469:337;
        float ratio=area.width/span;
        float left=Clamp(focus.x-span*.5f,0,planW-span);
        float bottom=Clamp(focus.y-area.height*.5f/ratio,0,Max(0,planH-area.height/ratio));
        return new(area,ratio,left,bottom,sidebar);
    }
    void Map(float w,float h){
        bool full=atlasOpen,warpSheet=full&&ShowDevWarpSheet;
        var view=CityAtlasView(w,h,full,warpSheet);
        var area=view.area;
        float sidebar=view.sidebar,ratio=view.ratio,x=area.x,y=area.y,width=area.width,height=area.height;
        V At(V p)=>view.At(p);
        bool Visible(V p)=>view.Visible(p);
        V pos=At(Target);
        if(full){
            AtlasHeading(area,w,h);
            atlasInk.Clear();atlasPoints.Clear();
            atlasInk.Add(new Rect(pos.x-17,pos.y-17,34,34));
            atlasInk.Add(new Rect(area.xMax-65,y,65,41));
            if(warpSheet)ReserveDevWarpMarkers(view);
            if(PassportAllowed&&!paused)foreach(var stamp in stamps){
                V spot=At(stamp.p);
                if(Visible(spot))atlasInk.Add(new Rect(spot.x-8,spot.y-8,16,16));
            }
        }
        Fill(new(x-2,y-2,width+4,height+4),dark);
        DrawMapSheets(area,view.left,view.bottom,ratio);
        void Point(V coord,Color32 c,string name,bool onLeft=false){
            V t=At(coord);
            if(!Visible(t))return;
            Icon(disc,t,full?13:12,dark);Icon(disc,t,full?8:7,c);
            if(full){
                atlasInk.Add(new Rect(t.x-6,t.y-6,12,12));
                atlasPoints.Add((t,name,c,onLeft));
            }
        }
        if(full){
            if(ranni.Active)Point(RanniGoal,amber,"Cíl");
            else if(odvoz.Active)Point(OdvozGoal,amber,"Odvoz");
        }
        bool compact=full&&ratio<.425f;
        void Stop(int i,string title){
            if(sidebar<=0||storyStop!=i&&!(i==0&&storyStop==1&&!storyJourney))
                Point(StoryAnchor(i),amber,title);
        }
        if(full){
            Stop(0,"Ranní");
            if(storyJourney)Stop(1,"Odvoz");
            Stop(2,"Barumka");
            Stop(3,"Myčka");
            Stop(5,"Kotelna");
            Stop(4,"Noční služební");
        }else{
            Point(new(-8,40),amber,"Ranní");
            Point(rallyEntry,amber,"Barumka");
            Point(archiveEntry,amber,"Myčka");
            Point(kilnEntry,amber,"Kotelna");
            Point(ServiceEntry,amber,"Noční služební");
        }
        Point(new(208,-74),amber,compact?"Práce":"náměstí Práce",true);
        Point(new(764,178),paper,"nám. Míru",true);
        Point(new(477,202),paper,"Zámek",true);
        Point(new(521.8f,131),amber,"Tisk");
        Point(new(446,-100),paper,compact?"KC":"Kongresové centrum");
        Point(new(382,451),paper,"Most");
        Point(new(363,589),paper,"Čepkov");
        if(HasCepkovRiver&&full)Point(new(329.92f,520.16f),paper,"Nábřeží · pěšky");
        Point(new(88,981),paper,"Pod Babou");
        Point(new(495,1240),paper,"Družstevní",true);
        Point(new(607,979),amber,"Slunečná");
        if(okruzniBlock)Point(new(835,966),paper,"Okružní");
        if(vrsava!=null){
            Point(new(901,1032),paper,"Pěšky k Vršavě",true);
            Point(new(1510,1374.5f),paper,"Centrální park",true);
            Point(new(1955.9f,1489.4f),paper,"Pohádkový les",true);
            Point(new(2611.95f,1254.49f),paper,"Horní Vršava IV",true);
        }
        if(!compact){
            Point(new(45,40),paper,"21");
            Point(new(150,101),paper,"12");
            Point(new(45,161),paper,"23");
            Point(new(150,162),paper,"13");
            Point(new(151,230),paper,"14 · Muzeum",true);
            Point(new(151,290),paper,"15 · Knihovna",true);
            Point(new(278,265),paper,"Autobusy",true);
            Point(new(-74,45),paper,"Atlas",true);
            Point(new(247,-49),paper,"Tržnice");
            Point(new(269,-109),paper,"Obchodní dům",true);
            Point(new(876,-41),paper,"Divadlo",true);
            Point(new(509,14),paper,"Park");
        }
        float pulse=reduceShake?.5f:.5f+.5f*Sin(clock*5);
        if(odvoz.Active&&Visible(At(OdvozGoal))){
            Icon(disc,At(OdvozGoal),15+pulse*7,Ink(0xffbd60,110));
            if(!full)Point(OdvozGoal,amber,"Odvoz");
        }else if(ranni.Active&&Visible(At(RanniGoal))){
            Icon(disc,At(RanniGoal),15+pulse*7,Ink(0xffbd60,110));
            if(!full)Point(RanniGoal,amber,"Cíl");
        }else if(!StoryGuidePinned&&!ranni.Active&&!odvoz.Active&&job==Job.None&&Visible(At(new(-8,40))))Icon(disc,At(new(-8,40)),8+pulse*7,Ink(0xffbd60,(byte)(120*(1-pulse))));
        foreach(var r in rides){
            if(driving&&r==ride||!Visible(At(r.p)))continue;
            if(r.bay!=null){
                if(r==ride&&!driving)Point(r.p,amber,"Poslední vůz");
                continue;
            }
            Color32 col=r.mission?Ink(0x5fd0c4):Ink(0xff6047);
            if(!r.Alive)col=Ink(0x6e767e);
            if(job==Job.Active&&carrying&&jobRide==null&&r.mission&&r.Alive)Icon(disc,At(r.p),9+pulse*6,Ink(0x5fd0c4,(byte)(150*(1-pulse))));
            V marker=At(r.p);
            MapCar(marker,r.mission,col,full?8:6);
            if(full)atlasInk.Add(new Rect(marker.x-5,marker.y-5,10,10));
        }
        if((job==Job.Active||job==Job.Results&&porterOn)&&Visible(At(doorway))){
            var goal=At(doorway);
            Icon(disc,goal,12+pulse*8,Ink(0xffbd60,(byte)(170*(1-pulse))));
            Icon(disc,goal,10,Ink(0x0c1721));Icon(disc,goal,7,amber);
        }
        if(patrol!=null&&Visible(At(patrol.p))){
            bool blink=!patrol.leaving&&(reduceShake||FloorToInt(clock*4)%2==0);
            Icon(disc,At(patrol.p),8,Ink(0x0c1721));Icon(disc,At(patrol.p),6,blink?Ink(0xff5a3c):Ink(0x3fd2e0));
        }
        if(full){
            float length=(compact?400:100)*ratio;
            float sx=area.xMax-length;
            Fill(new(sx,area.yMax+31,length,2),chalk);
            Fill(new(sx,area.yMax+26,2,7),chalk);
            Fill(new(area.xMax-2,area.yMax+26,2,7),chalk);
            Caption(new(sx-11,area.yMax+4,length+22,22),compact?"200 m":"50 m",13,chalk,true);
        }
        // A compact atlas still marks the active lead. On the full atlas
        // the next marker survives previewing another chapter.
        if(full&&StoryGuidePinned&&(sidebar<=0||storyStop!=DisplayedStoryPin)){
            V active=At(StoryAnchor(DisplayedStoryPin));
            if(Visible(active)){
                StorySeal(active,16);
                atlasInk.Add(new Rect(active.x-10,active.y-10,20,20));
            }
        }
        if(sidebar>0){
            V stop=At(StoryAnchor(storyStop));
            if(Visible(stop)){
                atlasInk.Add(new Rect(stop.x-12,stop.y-12,24,24));
                AtlasLabel(area,stop,storyStops[storyStop].Name,deskBrass,false,true);
            }
        }
        if(full||PassActive)PassportMap(At,area,full);
        if(full)foreach(var entry in atlasPoints)
            AtlasLabel(area,entry.dot,entry.text,entry.color,entry.left);
        bool together=false;
        if(sidebar>0||!full&&StoryGuidePinned){
            V story=At(full?StoryAnchor(storyStop):StoryStreetGoal(DisplayedStoryPin));
            if(Visible(story)){
                // The first two stops share the café. At street scale the
                // player arrow can cover the whole seal. Keep its outer ring.
                together=(story-pos).sqrMagnitude<(full?121:64);
                if(together){
                    float d=full?35:27;
                    Icon(disc,story,d+5,deskInk);
                    Icon(disc,story,d,deskBrass);
                    Icon(disc,story,d-7,deskInk);
                }else StorySeal(story,full?19:13);
            }
            if(full)StoryGuideCard(StoryGuidePanelRect(area,w,h,sidebar));
        }
        if(full&&!warpSheet&&PassActive)PassportItinerary(area,w);
        float angle=driving?yaw:facing;
        Icon(arrow,pos,together?(full?26:21):(full?34:27),dark,angle);
        Icon(arrow,pos,together?(full?21:16):(full?25:20),paper,angle);
        Icon(disc,new(x+width-20,y+20),32,dark);
        Icon(arrow,new(x+width-20,y+20),22,amber,21.801f);
        if(full)Caption(new(x+width-63,y+9,24,24),"S",13,paper,true);
        if(!full){
            Fill(new(x-2,y-31,width+4,31),deskInk);
            DispatchKey(new(x+4,y-26,25,21),"M",deskBrass);
            string label=StoryGuidePinned?storyStops[DisplayedStoryPin].Name:StoryGuideVisible?"Plán a příběh":"Plán města";
            Caption(new(x+40,y-30,width-43,28),label,15,StoryGuidePinned?deskBrass:chalk,true,TextAnchor.MiddleLeft);
            if(StoryGuidePinned)StorySeal(new(x+width-14,y-16),14);
            Fill(new(x-2,y+height+2,width+4,22),dark);
            // Retain the pin in the map header, never draw a floating distance over H help.
            if(!legend)StoryGuideTrail(w,h);
        }
        if(warpSheet)DrawDevWarpSheet(view,w,h);
        else if(full&&devMapWarp)Caption(new(28,h-42,220,26),"Tab · Testovací přesun",15,warpInk,true,TextAnchor.MiddleLeft);
        float creditWidth=full?Max(245,width-100):width;
        float creditY=area.yMax+(full&&width<352?34:2);
        Caption(new(x,creditY,creditWidth,full?35:22),"© OpenStreetMap contributors · ČÚZK",full?13:11,paper,false,full?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter);
    }
}
