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
        var pixels=new Color32[mapW*mapH];
        for(int i=0;i<pixels.Length;i++)pixels[i]=new(chartBytes[4*i],chartBytes[4*i+1],chartBytes[4*i+2],255);
        chartBytes=null;
        for(int i=0;i<pixels.Length;i++){
            int u=i%mapW,v=i/mapW;
            pixels[i]=Ink(pixels[i].r switch{
                0=>0x0e1921,16=>0x0e1921,88=>0x338599,35=>0x3e4c54,27=>0x22423e,56=>0x405058,54=>0x405350,
                137=>0x99acac,50=>0x354b46,80=>0x1b2b36,164=>0x824333,_=>0xecaf62});
            float dx=Min(u,mapW-u),dy=Min(v,mapH-v);
            float edge=17-new V(Max(0,17-dx),Max(0,17-dy)).magnitude;
            if(edge<0)pixels[i]=Color.clear;
            else if(edge<2)pixels[i]=Ink(0xffead1,166);
            else pixels[i].a=237;
        }
        chart=new Texture2D(mapW,mapH,TextureFormat.RGBA32,true);
        chart.SetPixels32(pixels);chart.Apply(true,true);chart.wrapMode=TextureWrapMode.Clamp;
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
        GUI.color=col;GUI.DrawTexture(new Rect(-size/2,-size/2,size,size),tex);GUI.color=Color.white;
        GUI.matrix=old;
    }
    bool atlasOpen;
    void Map(float w,float h){
        bool full=atlasOpen;
        float width=full?Min(w-114,(h-148)*mapW/mapH):208;
        float height=full?width*mapH/mapW:139;
        float x=full?(w-width)/2:23,y=full?(h-height)/2+6:h-height-47;
        float sidebar=full&&StoryGuideLayout(w,h)?Min(286,w*.33f):0;
        var area=StoryGuideMapRect(w,new Rect(x,y,width,height),sidebar);
        x=area.x;y=area.y;width=area.width;height=area.height;
        V focus=Chart(Target);
        float span=full?mapW:driving?469:337;
        float ratio=width/span;
        float left=Clamp(focus.x-span*.5f,0,mapW-span),bottom=Clamp(focus.y-height*.5f/ratio,0,Max(0,mapH-height/ratio));
        V At(V p){var v=Chart(p);return new(x+(v.x-left)*ratio,y+height-(v.y-bottom)*ratio);}
        if(full){
            Fill(new(0,0,w,h),Ink(0x071018,197));
            DispatchCard(new(x-4,y-50,width+8,height+92),amber);
            Ledger(new(x+14,y-50,width-22,46),"PLÁN MĚSTA  /  ZLÍN",17,paper);
            Caption(new(x+5,y-50,width-20,46),"Esc / M  Zavřít",15,amber,true,TextAnchor.MiddleRight);
        }
        Fill(new(x-2,y-2,width+4,height+4),dark);
        GUI.DrawTextureWithTexCoords(new(x,y,width,height),chart,new(left/mapW,bottom/mapH,span/mapW,height/ratio/mapH));
        void Point(V coord,Color32 c,string name,float ox=10,float oy=-10){
            V t=At(coord);
            if(t.x<x+6||t.x>x+width-6||t.y<y+6||t.y>y+height-6)return;
            Icon(disc,t,full?16:12,dark);Icon(disc,t,full?10:7,c);
            if(!full)return;
            float size=9+name.Length*7.9f;
            Fill(new(t.x+ox,t.y+oy,size,21),dark);
            Caption(new(t.x+ox,t.y+oy,size,21),name,13,c,true);
        }
        bool compact=full&&ratio<.425f;
        if(compact){
            Point(new(-8,40),amber,"Ranní");
            Point(new(151,258),paper,"14 · 15",-67,-21);
            Point(new(208,-74),amber,"Práce",-21,-11);
        }else{
            Point(new(-8,40),amber,"Ranní",-54,-29);
            Point(new(45,40),paper,"21");
            Point(new(150,101),paper,"12");
            Point(new(45,161),paper,"23");
            Point(new(150,162),paper,"13");
            Point(new(151,230),paper,"14 · Muzeum",-95,-10);
            Point(new(151,290),paper,"15 · Knihovna",-116,-10);
            Point(new(278,265),paper,"Autobusy",-72,-10);
            Point(new(-74,45),paper,"Atlas",-50,-13);
            Point(new(247,-49),paper,"Tržnice");
            Point(new(208,-74),amber,"náměstí Práce",-121,-11);
            Point(new(269,-109),paper,"Obchodní dům",-86,12);
        }
        Point(new(521.8f,131),amber,"Tisk",-37,5);
        Point(new(477,202),paper,"Zámek",-62,-23);
        Point(new(764,178),paper,"nám. Míru",-40,-15);
        Point(rallyEntry,amber,"B · Barumka",-99,0);
        Point(archiveEntry,amber,"Y · Myčka",14,12);
        Point(kilnEntry,amber,"L · Kotelna",-101,-27);
        Point(ServiceEntry,amber,"N · Noční služební",-37,12);
        Point(new(446,-100),paper,compact?"KC":"Kongresové centrum",-17,-12);
        if(!compact){
            Point(new(876,-41),paper,"Divadlo",-78,-11);
            Point(new(509,14),paper,"Park",-12,-12);
        }
        Point(new(382,451),paper,"Most",10,-10);
        Point(new(363,589),paper,"Čepkov",10,-10);
        Point(new(88,981),paper,"Pod Babou",10,-10);
        Point(new(495,1240),paper,"Družstevní",-98,-10);
        Point(new(607,979),amber,"Slunečná",10,-10);
        bool Visible(V t)=>t.x>=x+7&&t.x<=x+width-7&&t.y>=y+7&&t.y<=y+height-7;
        float pulse=.5f+.5f*Sin(clock*5);
        if(odvoz.Active&&Visible(At(OdvozGoal))){
            Icon(disc,At(OdvozGoal),15+pulse*7,Ink(0xffbd60,110));
            Point(OdvozGoal,amber,"Odvoz",-15,12);
        }else if(ranni.Active&&Visible(At(RanniGoal))){
            Icon(disc,At(RanniGoal),15+pulse*7,Ink(0xffbd60,110));
            Point(RanniGoal,amber,"Cíl",-15,12);
        }else if(!ranni.Active&&!odvoz.Active&&job==Job.None&&Visible(At(new(-8,40))))Icon(disc,At(new(-8,40)),8+pulse*7,Ink(0xffbd60,(byte)(120*(1-pulse))));
        foreach(var r in rides){
            if(driving&&r==ride||!Visible(At(r.p)))continue;
            if(r.bay!=null){
                if(r==ride&&!driving)Point(r.p,amber,"Poslední vůz");
                continue;
            }
            Color32 col=r.mission?Ink(0x5fd0c4):Ink(0xff6047);
            if(!r.Alive)col=Ink(0x6e767e);
            if(job==Job.Active&&carrying&&jobRide==null&&r.mission&&r.Alive)Icon(disc,At(r.p),9+pulse*6,Ink(0x5fd0c4,(byte)(150*(1-pulse))));
            Icon(disc,At(r.p),7,Ink(0x0c1721));Icon(disc,At(r.p),5.5f,col);
        }
        if((job==Job.Active||job==Job.Results&&porterOn)&&Visible(At(doorway))){
            var goal=At(doorway);
            Icon(disc,goal,12+pulse*8,Ink(0xffbd60,(byte)(170*(1-pulse))));
            Icon(disc,goal,10,Ink(0x0c1721));Icon(disc,goal,7,amber);
        }
        if(patrol!=null&&Visible(At(patrol.p))){
            bool blink=FloorToInt(clock*4)%2==0&&!patrol.leaving;
            Icon(disc,At(patrol.p),8,Ink(0x0c1721));Icon(disc,At(patrol.p),6,blink?Ink(0xff5a3c):Ink(0x3fd2e0));
        }
        if(full){
            if(!compact){
                Caption(new(At(new(83,83)).x-75,At(new(83,83)).y-11,150,22),"J. A. BATI",12,dark,true);
                Caption(new(At(new(55,2)).x-97,At(new(55,2)).y-12,194,24),"TŘÍDA TOMÁŠE BATI",12,dark,true);
                Caption(new(At(new(15,200)).x-75,At(new(15,200)).y-11,150,22),"VAVREČKOVA",12,dark,true);
            }
            // Keep the key inside the unplayable southwest corner.
            float sy=y+height*.73f;
            if(compact&&x>214){
                float kx=x-198;
                Fill(new(kx-14,y+4,186,154),dark);
                Caption(new(kx,y+11,169,22),"VYSVĚTLIVKY",12,amber,true,TextAnchor.MiddleLeft);
                for(int j=0;j<4;j++){
                    float ly=y+49+27*j;
                    if(j==0)Icon(arrow,new(kx+8,ly),19,paper);
                    else Icon(disc,new(kx+8,ly),10,j==1?amber:j==2?Ink(0xff7857):teal);
                    Caption(new(kx+27,ly-12,145,24),j==0?"Vaše poloha":j==1?"Místa":j==2?"Osobní vůz":"Rozvoz Ranní",14,paper,false,TextAnchor.MiddleLeft);
                }
            }
            if(ratio>.45f)for(int j=0;j<4;j++){
                float ly=sy+8+19*j;
                if(j==0)Icon(arrow,new(x+29,ly),19,paper);
                else Icon(disc,new(x+29,ly),10,j==1?amber:j==2?Ink(0xff7857):teal);
                Caption(new(x+48,ly-12,156,24),j==0?"Vaše poloha":j==1?"Místa":j==2?"Osobní vůz":"Rozvoz Ranní",14,paper,false,TextAnchor.MiddleLeft);
            }
            Fill(new(x+18,y+height-19,(compact?400:100)*ratio,3),paper);
            Caption(new(x+18,y+height-44,(compact?400:100)*ratio,22),compact?"200 m":"50 m",14,paper,true);
            if(width>535)Caption(new(x,y+height+6,width,28),"Zlín   /   centrum a Jižní Svahy",14,paper,true,TextAnchor.MiddleRight);
        }
        if(full||PassActive)PassportMap(At,area,full);
        if(sidebar>0||!full&&StoryGuidePinned){
            V story=At(full?StoryAnchor(storyStop):StoryStreetGoal(storyPin));
            if(Visible(story))StorySeal(story,full?19:13);
            if(full)StoryGuideCard(new Rect(area.xMax+26,y,sidebar,214));
        }
        V pos=At(Target);float angle=driving?yaw:facing;
        Icon(arrow,pos,full?34:27,dark,angle);Icon(arrow,pos,full?25:20,paper,angle);
        Icon(disc,new(x+width-20,y+20),32,dark);
        Icon(arrow,new(x+width-20,y+20),22,amber,21.801f);
        if(full)Caption(new(x+width-63,y+9,24,24),"S",13,paper,true);
        if(!full){
            DispatchCard(new(x-2,y-22,width+4,22),deskBrass);
            if(StoryGuidePinned){
                Ledger(new(x+8,y-22,width-39,22),"STOPA  /  "+storyStops[storyPin].Name,11,storyInk);
                DispatchKey(new(x+width-24,y-19,18,16),"M",storyInk);
            }else Ledger(new(x+8,y-22,width-16,22),StoryGuideVisible?"PLÁN A PŘÍBĚH    /    M":"PLÁN ULICE    /    M",11,amber);
            Fill(new(x-2,y+height+2,width+4,22),dark);
            StoryGuideTrail(w,h);
        }
        Caption(new(x,y+height+2,full?290:width,full?35:22),"© OpenStreetMap contributors · ČÚZK",full?13:11,paper);
    }
}
