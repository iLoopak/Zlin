using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly Color32 deskInk=Ink(0x1f2c29),deskRust=Ink(0x824832),deskNote=Ink(0x515e53),
        deskLine=Ink(0x9b624c,128),deskDust=Ink(0xcbc8aa),deskBrass=Ink(0xe5b455);
    static Font dispatchTitle,dispatchMono,dispatchBody,dispatchBold;
    static Texture2D dispatchPaper,dispatchRing;
    static bool dispatchFonts;
    static void GetDispatchFonts(){
        if(dispatchFonts)return;
        dispatchFonts=true;
        dispatchTitle=Resources.Load<Font>("Dispecink/BarlowCondensed_700Bold");
        dispatchMono=Resources.Load<Font>("Dispecink/DMMono_400Regular");
        dispatchBody=Resources.Load<Font>("Dispecink/IBMPlexSans_400Regular");
        dispatchBold=Resources.Load<Font>("Dispecink/IBMPlexSans_700Bold");
    }
    static Font BodyFace(string s,bool bold){
        GetDispatchFonts();
        var font=bold?dispatchBold:dispatchBody;
        if(!font||s==null)return null;
        // The small gameplay symbols (stars, for example) keep Unity's fallback.
        foreach(char c in s)if(c>127&&!font.HasCharacter(c))return null;
        return font;
    }
    void Ledger(Rect r,string s,int size,Color32 color,TextAnchor anchor=TextAnchor.MiddleLeft)
        =>Caption(r,s,size,color,false,anchor,dispatchMono);
    void Display(Rect r,string s,int size,Color32 color)
        =>Caption(r,s,size,color,true,TextAnchor.MiddleLeft,dispatchTitle);
    Color32 ShellPaper=>Ink(0xf3e7c7);
    void TinyRule(Rect box,Color32 line){
        Fill(new(box.x,box.y,box.width,1),line);
    }
    void FrameLine(Rect box,Color32 line){
        Fill(new(box.x,box.y,box.width,1),line);
        Fill(new(box.x,box.yMax-1,box.width,1),line);
        Fill(new(box.x,box.y,1,box.height),line);
        Fill(new(box.xMax-1,box.y,1,box.height),line);
    }
    void DispatchCard(Rect box,Color32 signal){
        Fill(new(box.x+2,box.y+3,box.width,box.height),Ink(0x091416,112));
        Fill(box,dark);
        FrameLine(box,Ink(0x829184,145));
        Fill(new(box.x,box.y,3,box.height),signal);
    }
    void DispatchKey(Rect box,string key,Color32 accent){
        Fill(box,accent);
        Caption(box,key,13,deskInk,true);
    }
    static void DeskTextures(){
        if(dispatchPaper)return;
        const int pw=432,ph=672;
        dispatchPaper=new Texture2D(pw,ph,TextureFormat.RGBA32,false){name="Dispečink / lístek",wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
        var pixels=new Color32[pw*ph];
        uint seed=2106;
        float Dust(){
            seed^=seed<<13;seed^=seed>>17;seed^=seed<<5;
            return (seed&65535u)/65535f;
        }
        for(int y=0;y<ph;y++)for(int x=0;x<pw;x++){
            float u=(float)y/(ph-1),margin=pw-1-x;
            float diff=(Dust()-.5f)*3.1f+(Dust()>.994f?-16:0);
            pixels[y*pw+x]=new Color32((byte)(231+u*13+diff),(byte)(219+u*14+diff),(byte)(185+u*16+diff),
                (byte)(255*Clamp01(Min(y,ph-1-y)+margin-16)));
        }
        dispatchPaper.SetPixels32(pixels);dispatchPaper.Apply(false,true);
        const int side=112;
        dispatchRing=new Texture2D(side,side,TextureFormat.RGBA32,false){name="Dispečink / razítko",wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
        pixels=new Color32[side*side];
        for(int y=0;y<side;y++)for(int x=0;x<side;x++){
            float u=x-55.5f,v=y-55.5f,rad=Sqrt(u*u+v*v);
            float a=1-Clamp01((Abs(rad-49)-.52f)*.8f);
            if(Sin(Atan2(v,u)*80)>-.25f)a=Max(a,1-Clamp01((Abs(rad-43)-.25f)*1.1f));
            var c=deskRust;c.a=(byte)(a*(128+LiftDust(Dust())));pixels[y*side+x]=c;
        }
        dispatchRing.SetPixels32(pixels);dispatchRing.Apply(false,true);
    }
    static float LiftDust(float value)=>value*100;

    Rect DeskSheet(float w,float h){
        bool start=!shiftOpen;
        float width=Clamp(w*.367f,426,535);
        float height=start?Min(692,h-82):Min(637,h-102);
        return new Rect(Max(32,w*.035f),(h-height)*.5f,width,height);
    }
    float RowY(Rect r)=>desk switch{
        DeskPage.Boot or DeskPage.Title=>r.y+235,
        DeskPage.Controls=>r.yMax-124,
        DeskPage.Confirm=>r.y+265,
        _=>r.y+159
    };
    float RowStep(Rect r){
        if(!shiftOpen&&(desk==DeskPage.Title||desk==DeskPage.Boot))return 57;
        return desk switch{
            DeskPage.Confirm=>61,DeskPage.Controls=>32,
            _=>Min(53,(r.yMax-119-RowY(r))/Max(1,deskRows.Count))
        };
    }
    Rect DeskRowRect(Rect panel,int i)=>new(panel.x+25,RowY(panel)+i*RowStep(panel),panel.width-50,RowStep(panel)-3);

    void DrawDesk(float w,float h,float scale){
        GetDispatchFonts();DeskTextures();
        var r=DeskSheet(w,h);
        Fill(new(0,0,w,h),Ink(0x15282b,!shiftOpen?(byte)111:(byte)171));
        if(!shiftOpen)CityWindow(r,w,h,scale);
        else if(desk!=DeskPage.Loading)PauseTicket(r,w,h);
        var shadow=r;shadow.x+=7;shadow.y+=8;
        GUI.color=((Color)Ink(0x091718,208)).linear;GUI.DrawTexture(shadow,dispatchPaper);GUI.color=Color.white;
        GUI.DrawTexture(r,dispatchPaper);
        FrameLine(new(r.x+16,r.y+16,r.width-32,r.height-32),deskLine);

        float left=r.x+29,right=r.xMax-29;
        Fill(new(left,r.y+28,7,21),deskRust);
        Ledger(new(left+15,r.y+24,r.width-92,30),"NOČNÍ DISPEČINK",14,deskRust);
        Ledger(new(left,r.y+24,r.width-58,30),"LIST "+(desk switch{
           DeskPage.Save or DeskPage.Load=>"03",DeskPage.Settings or DeskPage.Controls=>"04",DeskPage.Pause or DeskPage.Confirm=>"02",_=>"01"
        }),13,deskRust,TextAnchor.MiddleRight);
        TinyRule(new(left,r.y+63,right-left,1),deskLine);
        if(desk==DeskPage.Boot||desk==DeskPage.Title){
            Display(new(left,r.y+56,r.width-58,130),"ZLÍN",102,deskInk);
            Ledger(new(left+4,r.y+172,r.width-66,31),"POD JEDNADVACÍTKOU",18,deskRust);
            Stamp21(right-53,r.y+130);
            TinyRule(new(left,r.y+210,right-left,1),deskLine);
        }else{
            Display(new(left,r.y+68,r.width-58,61),desk switch{
                DeskPage.Pause=>"Přestávka", DeskPage.Settings=>"Nastavení", DeskPage.Controls=>"Ovládání",
                DeskPage.Save=>"Uložit hru",DeskPage.Load=>"Načíst hru",
                DeskPage.Loading=>"Přepínám směnu",_=>"Potvrdit změnu"
            },46,deskInk);
            Ledger(new(left+2,r.y+127,right-left,23),desk switch{
                DeskPage.Settings=>"HLADINY ZVUKU   /   OBRAZ",DeskPage.Pause=>"SMĚNA JE POZASTAVENA",
                DeskPage.Save=>"KNIHA JÍZD   /   MÍSTNÍ POZICE",DeskPage.Load=>"KNIHA JÍZD   /   MÍSTNÍ POZICE",
                DeskPage.Controls=>"KLÁVESNICE A MYŠ",DeskPage.Confirm=>"PŘED POKRAČOVÁNÍM",_=>"OTVÍRÁM MĚSTO"
            },11,deskRust);
        }
        if(desk==DeskPage.Boot){
            float y=r.y+276;
            Ledger(new(left,y-38,right-left,27),"PŘÍJEM HLÁŠENÍ",12,deskNote);
            var prompt=new Rect(left,y,right-left,84);
            Fill(prompt,dark);
            Fill(new(left,y,4,84),deskBrass);
            Caption(new(left+16,y+11,right-left-32,32),"Stiskni libovolnou klávesu",23,ShellPaper,true,TextAnchor.MiddleLeft);
            Caption(new(left+17,y+44,right-left-32,23),"Můžeš také kliknout.",15,deskDust,false,TextAnchor.MiddleLeft);
            BreakBand(r,y+145);
            Ledger(new(left,y+166,right-left,19),"ZLÍN   /   SEKTOR SVIT",13,deskRust);
            Caption(new(left,y+189,right-left,48),"Město je vzhůru. Směna začíná u Ranní.",17,deskInk,false,TextAnchor.MiddleLeft);
        }
        if(desk==DeskPage.Controls)ControlLedger(r);
        if(desk==DeskPage.Confirm){
            string reason=pendingChoice switch{
                DeskKey.Save=>"Původní soubor zůstane jako záloha. Nová pozice se stane aktuálním záznamem.",
                DeskKey.Load=>"Načtením přijdeš o neuložené změny z této směny. Uložené pozice zůstanou.",
                DeskKey.ToTitle or DeskKey.Quit=>"Neuložené změny se ztratí. Uložené pozice zůstanou beze změny.",
                DeskKey.Retry=>"Tuhle zásilku začneš znovu u pultu. Auta se vrátí na původní stání.",
                _=>"Rozvoz skončí. Ve volné jízdě můžeš pokračovat."
            };
            bool wrap=textStyle.wordWrap;textStyle.wordWrap=true;
            Caption(new(left,r.y+158,right-left,88),reason,18,deskNote,false,TextAnchor.UpperLeft);
            textStyle.wordWrap=wrap;
        }
        if(desk==DeskPage.Loading)
            Caption(new(left,r.y+168,right-left,42),"Ještě chvilku…",19,deskNote,false,TextAnchor.MiddleLeft);
        for(int i=0;i<deskRows.Count;i++)DrawDeskRow(r,deskRows[i],i);

        float yBottom=r.yMax-53;
        BreakBand(r,r.yMax-80);
        if(!string.IsNullOrEmpty(deskMessage))
            Caption(new(left,r.yMax-111,right-left,27),deskMessage,14,deskRust,true,TextAnchor.MiddleLeft);
        if(desk==DeskPage.Boot)Ledger(new(left,yBottom-8,right-left,25),"00   /   ÚVOD",13,deskRust);
        else if(desk!=DeskPage.Loading){
            Ledger(new(left,yBottom-13,right-left,20),desk==DeskPage.Settings?"W/S VÝBĚR   A/D ZMĚNA   ESC ZPĚT":"W/S VÝBĚR   ENTER POTVRDIT   ESC ZPĚT",12,deskInk);
            Caption(new(left,yBottom+8,right-left,22),"Ovládat můžeš i šipkami, tabulátorem a myší.",13,deskNote,false,TextAnchor.MiddleLeft);
        }
    }
    void BreakBand(Rect r,float y){
        for(float x=r.x+28;x<r.xMax-30;x+=8)Fill(new(x,y,3,1),deskLine);
    }
    void Stamp21(float x,float y){
        var old=GUI.matrix;
        GUI.matrix=old*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,-12),Vector3.one);
        GUI.DrawTexture(new Rect(-53,-53,106,106),dispatchRing);
        Ledger(new(-50,-37,100,21),"VÝJEZD",10,deskRust,TextAnchor.MiddleCenter);
        TinyRule(new(-27,-15,54,1),deskLine);
        Caption(new(-50,-20,100,41),"21",34,deskRust,true,TextAnchor.MiddleCenter,dispatchTitle);
        TinyRule(new(-27,20,54,1),deskLine);
        Ledger(new(-50,20,100,18),"SVIT",10,deskRust,TextAnchor.MiddleCenter);
        GUI.matrix=old;
    }
    Rect DeskOptionRect(Rect row,bool plus)=>new(row.xMax-(plus?40:150),row.y+(row.height-26)*.5f,26,26);
    void DrawDeskRow(Rect panel,DeskRow row,int i){
        var r=DeskRowRect(panel,i);
        bool selected=i==deskIndex&&row.enabled,note=!string.IsNullOrEmpty(row.note);
        if(selected){
            Fill(r,dark);
            Fill(new(r.x,r.y,4,r.height),deskBrass);
        }else TinyRule(new(r.x,r.yMax,r.width,1),deskLine);
        var main=selected?ShellPaper:row.enabled?deskInk:deskNote;
        var sub=selected?deskDust:deskNote;
        bool option=IsOption(row.key);
        if(!option)Ledger(new(r.x+12,r.y+(note?1:0),25,note?28:r.height),(i+1).ToString("00"),12,selected?deskBrass:deskRust);
        float x=r.x+(option?13:44),end=r.xMax-(option?157:34);
        Caption(new(x,r.y+(note?0:1),end-x,note?31:r.height-2),row.title,
            desk==DeskPage.Title?23:desk==DeskPage.Settings?16:21,main,true,TextAnchor.MiddleLeft);
        if(note&&r.height>37)Caption(new(x,r.y+27,r.xMax-x-7,r.height-27),row.note,13,sub,false,TextAnchor.MiddleLeft);
        else if(note&&!row.enabled&&r.height>31)
            Caption(new(x,r.y+22,r.xMax-x-7,r.height-22),row.note,11,sub,false,TextAnchor.MiddleLeft);
        if(option&&row.enabled){
            float y=r.y+(r.height-26)*.5f;
            var minus=DeskOptionRect(r,false);var plus=DeskOptionRect(r,true);
            Fill(minus,selected?deskBrass:Ink(0xddcfaa));Fill(plus,selected?deskBrass:Ink(0xddcfaa));
            Ledger(minus,"-",15,deskInk,TextAnchor.MiddleCenter);Ledger(plus,"+",15,deskInk,TextAnchor.MiddleCenter);
            string value=row.key switch {
                DeskKey.Window=>(windowChoice<0?Screen.fullScreen:windowChoice==1)?"Celá plocha":"Okno",
                DeskKey.Shake=>reduceShake?"Vypnuté":"Zapnuté",
                _=>$"{RoundToInt(bus[(int)row.key-(int)DeskKey.Master]*100)} %"
            };
            bool volume=row.key<=DeskKey.Ambience;
            Ledger(new(r.xMax-120,y-(volume?2:0),76,26),value,12,main,TextAnchor.MiddleCenter);
            if(volume){
                Fill(new(r.xMax-111,y+25,58,2),selected?Ink(0x465b56):Ink(0xc5ac86));
                Fill(new(r.xMax-111,y+25,58*bus[(int)row.key-(int)DeskKey.Master],2),selected?deskBrass:deskRust);
            }
        }else if(selected)Ledger(new(r.xMax-28,r.y,20,r.height),"›",19,deskBrass,TextAnchor.MiddleCenter);
    }
    void ControlLedger(Rect r){
        float x=r.x+30,y=r.y+159;
        void Entry(string k,string action){
            Ledger(new(x,y,127,23),k,12,deskRust);
            Caption(new(x+127,y,r.width-186,23),action,15,deskInk,false,TextAnchor.MiddleLeft);
            y+=28;
        }
        Entry("W A S D","Chůze / jízda a řízení");
        Entry("SHIFT","Běh");
        Entry("MEZERNÍK","Ruční brzda / přeskočit dialog");
        Entry("E","Nastoupit / vystoupit / interakce");
        Entry("F / G","Ranní / Odvoz u pultu");
        Entry("J","Zlínský pas");
        Entry("PRAVÁ MYŠ","Otáčení; kolečko přibližuje");
        Entry("R / M","Srovnat kameru / městský plán");
        Entry("K / Q","Světelné terče / dobít");
        Entry("P / ESC","Pauza / zpět");
        Entry("H / F9","Nápověda / skrýt rozhraní");
    }
    void CityWindow(Rect paperPanel,float w,float h,float scale){
        float x=paperPanel.xMax+33,y=paperPanel.y+3;
        var view=new Rect(x,y,w-x-paperPanel.x,h-y-paperPanel.y);
        if(view.width<210)return;
        var line=Ink(0xcdc6a9,101);
        FrameLine(view,line);
        Fill(new(view.x,view.y,view.width,32),dark);
        Fill(new(view.x,view.yMax-37,view.width,37),dark);
        Icon(disc,new V(view.x+16,view.y+16),8,deskBrass);
        Ledger(new(view.x+28,view.y+1,view.width-49,31),"OBRAZ Z MĚSTA",13,deskBrass);
        Ledger(new(view.x+14,view.y+1,view.width-28,31),"SVIT  /  01",12,ShellPaper,TextAnchor.MiddleRight);
        float top=view.y+44,btm=view.yMax-49;
        for(float yy=top;yy<btm;yy+=49)Fill(new(view.x+13,yy,view.width-26,1),Ink(0xe1d8b8,15));
        for(float xx=view.x+14;xx<view.xMax-13;xx+=49)Fill(new(xx,top,1,btm-top),Ink(0xe1d8b8,15));
        void Corner(float xx,float yy,int dirX,int dirY){
            Fill(new(dirX>0?xx:xx-13,yy,13,1),ShellPaper);
            Fill(new(xx,dirY>0?yy:yy-13,1,13),ShellPaper);
        }
        Corner(view.x+13,top,1,1);Corner(view.xMax-14,top,-1,1);
        Corner(view.x+13,btm,1,-1);Corner(view.xMax-14,btm,-1,-1);
        var point=cam.WorldToScreenPoint(Ground(new V(48,38),8));
        float sx=point.x/scale,sy=h-point.y/scale;
        if(point.z>0&&sx>view.x+26&&sx<view.xMax-123&&sy>top+18&&sy<btm-26){
            Icon(disc,new V(sx,sy),10,dark);Icon(disc,new V(sx,sy),6,deskBrass);
            Fill(new(sx,sy+4,1,13),ShellPaper);Fill(new(sx,sy+17,19,1),ShellPaper);
            Fill(new(sx+18,sy+8,92,20),dark);
            Ledger(new(sx+24,sy+8,79,20),"BUDOVA 21",11,ShellPaper);
        }
        Ledger(new(view.x+15,view.yMax-37,view.width-30,37),"01   BAŤŮV MRAKODRAP",13,ShellPaper);
        if(view.width>=480)Caption(new(view.x+15,view.yMax-37,view.width-30,37),"© OpenStreetMap contributors · ČÚZK",11,deskDust,false,TextAnchor.MiddleRight);
    }
    void PauseTicket(Rect panel,float w,float h){
        var ticket=new Rect(w-235,panel.y+12,203,62);
        DispatchCard(ticket,deskBrass);
        Ledger(new(ticket.x+15,ticket.y+5,ticket.width-26,22),"STAV   /   PAUZA",12,deskBrass);
        Caption(new(ticket.x+14,ticket.y+27,ticket.width-24,27),PlaceLabel(Target,Inside,PlayerUnderpass),17,paper,true,TextAnchor.MiddleLeft);
        if(atmosphere){
            var footnote=new Rect(w-234,h-63,202,29);
            Fill(footnote,dark);
            Ledger(footnote,"ZLÍN  /  "+Zlin.Atmosphere.AtmosphereState.Clock(atmosphere.HourOfDay),12,deskDust,TextAnchor.MiddleCenter);
        }
    }
}
