using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly Color32 deskInk=Ink(0x102126),deskBrass=Ink(0xffac55);
    static Font dispatchTitle,dispatchWordmark,dispatchMono,dispatchBody,dispatchBold;
    GUIStyle wordmarkMeasure;
    readonly System.Collections.Generic.Dictionary<string,float> wordmarkWidths=new();
    static bool dispatchFonts;
    static void GetDispatchFonts(){
        if(dispatchFonts)return;
        dispatchFonts=true;
        dispatchTitle=Resources.Load<Font>("Dispecink/BarlowCondensed_700Bold");
        dispatchWordmark=Resources.Load<Font>("Dispecink/Unbounded_800ExtraBold");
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
    void Wordmark(Rect r,string s,int maxSize,Color32 color){
        GetDispatchFonts();
        if(!dispatchWordmark){Display(r,s,maxSize,color);return;}
        if(!wordmarkWidths.TryGetValue(s,out var unit)){
            if(wordmarkMeasure==null)wordmarkMeasure=new GUIStyle(GUIStyle.none){
                font=dispatchWordmark,fontSize=100,fontStyle=FontStyle.Normal,wordWrap=false
            };
            unit=Max(1,wordmarkMeasure.CalcSize(new GUIContent(s)).x)*.01f;
            wordmarkWidths.Add(s,unit);
        }
        int size=Max(10,Min(maxSize,FloorToInt((r.width-12)/unit)));
        Caption(r,s,size,color,false,TextAnchor.MiddleLeft,dispatchWordmark);
    }
    void DispatchCard(Rect box,Color32 stripe){
        Fill(new(box.x+2,box.y+3,box.width,box.height),Ink(0x091416,112));
        Fill(box,dark);
        Fill(new(box.x,box.y,3,box.height),stripe);
    }
    void DispatchKey(Rect box,string key,Color32 accent){
        Fill(box,accent);
        Caption(box,key,13,deskInk,true);
    }
    // A single left-facing scrim over the moving city. The same mask is
    // mirrored behind the map; don't frame the world like another widget.
    static Texture2D dispatchShade,dispatchHorse,dispatchCorner;
    static readonly Color32 chalk=Ink(0xfff3d9),smoke=Ink(0xc0caca);
    static void DeskTextures(){
        if(dispatchShade)return;
        Texture2D Mask(string label,int width,int height,Color32[] data,bool mip){
            var t=new Texture2D(width,height,TextureFormat.RGBA32,mip){
                name="Noční dispečink / "+label,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave
            };
            t.SetPixels32(data);t.Apply(mip,true);
            return t;
        }
        var fade=new Color32[128];
        for(int i=0;i<fade.Length;i++)
            fade[i]=Ink(0xffffff,(byte)RoundToInt(255*SmoothStep(1,0,i/127f)));
        dispatchShade=Mask("stín",128,1,fade,false);

        var corner=new Color32[128*64];
        for(int y=0;y<64;y++)for(int x=0;x<128;x++){
            float a=SmoothStep(1,0,InverseLerp(42,127,x))*SmoothStep(0,1,InverseLerp(0,37,y));
            corner[y*128+x]=Ink(0xffffff,(byte)RoundToInt(255*a));
        }
        dispatchCorner=Mask("nároží",128,64,corner,false);

        // A chess knight cut from one piece of stencil. Scan once at 2x;
        // the eye and the slash behind the cheek are unprinted paper.
        const int n=256;
        var pixels=new Color32[n*n];
        for(int i=0;i<pixels.Length;i++)pixels[i]=Ink(0xffffff,0);
        void Cut(byte alpha,params V[] path){
            var paint=Ink(0xffffff,alpha);
            var crosses=new float[path.Length];
            for(int y=0;y<n;y++){
                float scan=(y+.5f)*.5f;
                int count=0;
                V a=path[path.Length-1];
                foreach(V b in path){
                    if((a.y>scan)!=(b.y>scan))crosses[count++]=a.x+(scan-a.y)*(b.x-a.x)/(b.y-a.y);
                    a=b;
                }
                System.Array.Sort(crosses,0,count);
                for(int i=1;i<count;i+=2)
                    for(int x=CeilToInt(2*crosses[i-1]-.5f);x<2*crosses[i]-.5f;x++)pixels[(n-y-1)*n+x]=paint;
            }
        }
        Cut(255,new V(3,60),new(42,23),new(69,18),new(71,3),new(84,17),new(99,7),new(95,26),
            new(123,62),new(118,78),new(103,84),new(83,68),new(71,67),new(58,88),new(87,119),
            new(9,119),new(23,87),new(48,62),new(10,83),new(42,44));
        Cut(0,new V(77,34),new(91,37),new(83,43));
        Cut(0,new V(75,63),new(40,100),new(52,74));
        dispatchHorse=Mask("jezdec",n,n,pixels,true);
    }
    void Knight(float x,float y,float side,Color32 color){
        DeskTextures();
        GUI.color=((Color)color).linear;
        GUI.DrawTexture(new(x,y,side,side),dispatchHorse);
        GUI.color=Color.white;
    }
    void CornerShade(Rect r,bool right=false,bool bottom=false){
        DeskTextures();
        GUI.color=((Color)Ink(0x071318,213)).linear;
        GUI.DrawTextureWithTexCoords(r,dispatchCorner,new Rect(right?1:0,bottom?1:0,right?-1:1,bottom?-1:1));
        GUI.color=Color.white;
    }
    // Timetable marks: an empty station, a completed one, or a larger
    // double ring. The shape identifies focus even without the amber ink.
    void Station(V p,bool selected,bool filled=false){
        Icon(disc,p,selected?23:12,selected?deskBrass:smoke);
        Icon(disc,p,selected?16:7,deskInk);
        if(selected||filled)Icon(disc,p,selected?9:5,selected?deskBrass:smoke);
    }

    Rect DeskSheet(float w,float h){
        float margin=Clamp(w*.06f,45,138),height=Min(h-34,695);
        return new Rect(margin,(h-height)*.5f,Min(w-margin*2,548),height);
    }
    float RowY(Rect r)=>desk switch{
        DeskPage.Title=>r.y+263,DeskPage.Confirm=>r.y+294,
        DeskPage.Controls=>r.yMax-164,_=>r.y+165
    };
    float RowStep(Rect r){
        float step=desk switch{
            DeskPage.Title=>60,DeskPage.Confirm=>63,DeskPage.Save or DeskPage.Load=>81,_=>56
        };
        return Min(step,(r.yMax-119-RowY(r))/Max(1,deskRows.Count));
    }
    Rect DeskRowRect(Rect panel,int i)=>new(panel.x,RowY(panel)+i*RowStep(panel),panel.width,RowStep(panel));
    Rect DeskOptionRect(Rect row,bool plus)=>new(row.xMax-(plus?36:206),row.center.y-17,34,34);

    void DrawDesk(float w,float h){
        GetDispatchFonts();DeskTextures();
        var r=DeskSheet(w,h);
        float x=r.x,y=r.y,span=r.width;
        bool title=desk==DeskPage.Boot||desk==DeskPage.Title;
        var shade=Ink(0x071318,245);
        Fill(new(0,0,w,h),Ink(0x081721,shiftOpen?(byte)144:(byte)52));
        float cutoff=r.xMax-209;
        Fill(new(0,0,cutoff,h),shade);
        GUI.color=((Color)shade).linear;
        GUI.DrawTexture(new(cutoff,0,Max(520,w*.43f),h),dispatchShade);
        GUI.color=Color.white;

        Knight(x,y+15,42,deskBrass);
        Ledger(new(x+58,y+16,span-62,40),"ZLÍN   /   NOČNÍ DISPEČINK",16,chalk);
        if(title){
            Wordmark(new(x-5,y+46,span+15,198),"BÍLÝ KŮŇ",134,chalk);
        }else{
            Display(new(x-2,y+52,span+4,98),desk switch{
                DeskPage.Pause=>"Přestávka",DeskPage.Settings=>"Nastavení",DeskPage.Controls=>"Ovládání",
                DeskPage.Save=>"Uložit hru",DeskPage.Load=>"Načíst hru",
                DeskPage.Loading=>"Přepínám směnu",_=>"Potvrdit změnu"
            },68,chalk);
        }
        if(!shiftOpen){
            // Complement the city camera without hiding the tower or its illuminated windows.
            CornerShade(new(w-535,h-154,535,154),true,true);
            Ledger(new(w-390,h-96,342,36),"21   /   BAŤŮV MRAKODRAP",16,chalk,TextAnchor.MiddleRight);
            Caption(new(w-390,h-61,342,26),"© OpenStreetMap contributors · ČÚZK",13,smoke,false,TextAnchor.MiddleRight);
        }else if(desk!=DeskPage.Loading){
            CornerShade(new(w-500,0,500,164),true);
            if(atmosphere)Ledger(new(w-435,41,390,24),Zlin.Atmosphere.AtmosphereState.Clock(atmosphere.HourOfDay),16,deskBrass,TextAnchor.MiddleRight);
            Caption(new(w-435,67,390,38),StreetName,23,chalk,true,TextAnchor.MiddleRight);
        }
        if(desk==DeskPage.Boot){
            float yy=r.yMax-113;
            var p=new V(x+15,yy);
            if(!reduceShake)Icon(disc,p,33+7*Sin(deskClock*3),Ink(0xffb05c,45));
            Station(p,true);
            Caption(new(x+47,yy-23,span-47,46),"Stiskni libovolnou klávesu nebo klikni",22,chalk,true,TextAnchor.MiddleLeft);
            return;
        }
        if(desk==DeskPage.Loading){
            Caption(new(x,r.y+166,span,45),"Ještě chvilku…",20,smoke,false,TextAnchor.MiddleLeft);
            return;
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
            Caption(new(x+3,y+164,span-33,107),reason,20,chalk,false,TextAnchor.UpperLeft);
            textStyle.wordWrap=wrap;
        }

        if(deskRows.Count>1){
            float first=DeskRowRect(r,0).center.y,last=DeskRowRect(r,deskRows.Count-1).center.y;
            Fill(new(x+14,first,2,last-first),Ink(0x9caeaa,150));
        }
        for(int i=0;i<deskRows.Count;i++)DrawDeskRow(r,deskRows[i],i);

        float bottom=r.yMax;
        string feedback=deskMessage;
        if(string.IsNullOrEmpty(feedback)&&deskRows.Count>0&&(desk==DeskPage.Title||desk==DeskPage.Pause))
            feedback=deskRows[deskIndex].note;
        if(!string.IsNullOrEmpty(feedback))
            Caption(new(x+2,bottom-110,span,40),feedback,16,string.IsNullOrEmpty(deskMessage)?smoke:deskBrass,false,TextAnchor.MiddleLeft);

        KeyHint(x+2,bottom-42,"W/S","Výběr");
        if(desk==DeskPage.Settings){
            KeyHint(x+125,bottom-42,"A/D","Změna");
            KeyHint(x+255,bottom-42,"Enter","Zvolit");
            KeyHint(x+394,bottom-42,"Esc","Zpět");
        }else{
            KeyHint(x+139,bottom-42,"Enter","Potvrdit");
            KeyHint(x+303,bottom-42,"Esc",desk==DeskPage.Title?"Ukončit":desk==DeskPage.Pause?"Pokračovat":"Zpět");
        }
    }
    void KeyHint(float x,float y,string key,string text,float width=115){
        float keyWidth=Max(25,12+key.Length*9);
        Fill(new(x,y,keyWidth,24),Ink(0xdfe4d8));
        Ledger(new(x,y,keyWidth,24),key,14,deskInk,TextAnchor.MiddleCenter);
        Caption(new(x+keyWidth+10,y-2,width,28),text,15,chalk,false,TextAnchor.MiddleLeft);
    }
    void DrawDeskRow(Rect panel,DeskRow row,int i){
        var r=DeskRowRect(panel,i);
        bool selected=i==deskIndex&&row.enabled;
        bool option=IsOption(row.key);
        bool slot=row.key>=DeskKey.Slot1&&row.key<=DeskKey.Slot3;
        bool inline=!row.enabled&&desk==DeskPage.Title;
        bool detail=slot||!row.enabled&&!inline&&!string.IsNullOrEmpty(row.note);
        var main=selected?deskBrass:row.enabled?chalk:Ink(0x9caaa8);
        float x=r.x+45,y=r.center.y;
        Station(new(r.x+15,y),selected);
        if(selected){
            Fill(new(r.x+27,y-1,12,2),deskBrass);
            x+=5;
        }
        float end=r.xMax-(option&&row.enabled?214:inline?305:0);
        int size=desk==DeskPage.Title?selected?32:25:option?20:22;
        Caption(new(x,y-(detail?27:23),end-x,detail?31:46),row.title,size,main,selected||slot,TextAnchor.MiddleLeft);
        if(detail)
            Caption(new(x,y+2,r.xMax-x,22),row.note,15,smoke,false,TextAnchor.MiddleLeft);
        if(inline)Caption(new(end+5,y-14,296,28),row.note,15,smoke,false,TextAnchor.MiddleLeft);
        if(!option||!row.enabled)return;
        var minus=DeskOptionRect(r,false);var plus=DeskOptionRect(r,true);
        void Change(Rect button,string sign){
            Fill(button,selected?deskBrass:Ink(0x354548));
            Ledger(button,sign,24,selected?deskInk:chalk,TextAnchor.MiddleCenter);
        }
        Change(minus,"-");Change(plus,"+");
        string value=row.key switch {
            DeskKey.Window=>(windowChoice<0?Screen.fullScreen:windowChoice==1)?"Celá plocha":"Okno",
            DeskKey.Shake=>reduceShake?"Vypnuté":"Zapnuté",
            _=>$"{RoundToInt(bus[(int)row.key-(int)DeskKey.Master]*100)} %"
        };
        bool volume=row.key<=DeskKey.Ambience;
        Ledger(new(minus.xMax,y-(volume?20:15),plus.x-minus.xMax,30),value,16,main,TextAnchor.MiddleCenter);
        if(volume){
            Fill(new(minus.xMax+17,y+12,102,3),Ink(0x495757));
            Fill(new(minus.xMax+17,y+12,102*bus[(int)row.key-(int)DeskKey.Master],3),selected?deskBrass:chalk);
        }
    }
    void ControlLedger(Rect r){
        float x=r.x+2,y=r.y+166;
        void Entry(string k,string action){
            Ledger(new(x,y,152,28),k,15,deskBrass);
            Caption(new(x+152,y,r.width-155,28),action,17,chalk,false,TextAnchor.MiddleLeft);
            y+=29;
        }
        Entry("W A S D","Chůze / jízda a řízení");
        Entry("SHIFT","Běh");
        Entry("MEZERNÍK","Ruční brzda / přeskočit dialog");
        Entry("E","Nastoupit / vystoupit / interakce");
        Entry("F / G","Ranní / Odvoz u pultu");
        Entry("J","Zlínský pas");
        Entry("PRAVÁ MYŠ","Otáčení; kolečko přibližuje");
        Entry("R / M","Srovnat kameru / městský plán");
        Entry("V","Vytáhnout / schovat pistoli");
        Entry("K / Q","Světelné terče / dobít");
        Entry("P / ESC","Pauza / zpět");
        Entry("H / F9","Nápověda / skrýt rozhraní");
    }
}
