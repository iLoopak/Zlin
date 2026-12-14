using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;
using Beat=Zlin.Story.Barumka.Beat;

public partial class District {
    void RallyHud(float w,float h,float scale){
        if(!RallyActive||paused)return;
        if(rally.Talking){
            var page=rally.Current;
            CastDialogue(w,h,page.speaker,page.line,"BARUMKA  /  14. SRPNA","E  Dál     Mezerník  Přeskočit     Backspace  Návrat",rally.Monitor);
            return;
        }
        if(rally.Stage==Beat.Response){
            CastDialogue(w,h,"DŘEVNICE   /   SOUKROMÝ ZÁZNAM","Nebylo to do rádia. Patrik to nechal jen tobě.",
                "BARUMKA","1   Zavolat mu      2   Napsat mu",true);
            return;
        }

        string prompt=rally.Stage switch{
            Beat.PickUp=>AtRally(rallyBox)?"E   Vzít oranžový mikrofon":"Vezmi mikrofon ze stánku Ranní",
            Beat.Carry=>AtRally(rallyFront)||AtRally(rallyBack)?"E   Předat mikrofon":
                AtRally(rallyZanka,2.4f)&&!rally.Danced?"F   Žanka · jeden refrén":"U zábrany je to kratší. Druhá cesta vede za stánky.",
            Beat.Fence=>AtRally(rallyView,2.4f)?"E   Ohlásit ukázkové jízdy":"Dojdi k pultu u zábrany",
            Beat.Run=>rally.Pass==0?"14   /   Hatchback • veřejná stopa":
                rally.Pass==1?"27   /   Kompakt • [motory přehluší hlas]":"Ukázkové jízdy · zůstaň za zábranou",
            Beat.Listen=>!AtRally(rallyView,2.4f)?"Vrať se k pultu · porovnej stopy":
                rally.HeardPublic&&rally.HeardPrivate?"E   Co s Patrikovým vzkazem?":"1   Veřejný přenos     2   Odposlech",
            Beat.Return=>"E   Vrátit se do volné jízdy",
            _=>""
        };
        if(rally.ReadLength>0)prompt="Na pár taktů zůstane jen rytmus.";
        float width=Min(w-34,560),x=(w-width)*.5f;
        DispatchCard(new(x,18,width,66),amber);
        Ledger(new(x+14,21,width-140,24),"BARUMKA  /  ZLÍN · NÁMĚSTÍ MÍRU",12,amber);
        Caption(new(x+width-148,23,132,22),"Backspace   Návrat",12,dim,false,TextAnchor.MiddleRight);
        Type(new(x+15,46,width-30,31),prompt,width<455?14:17,paper,true);
        if(rally.Stage==Beat.PickUp&&!AtRally(rallyBox))Marker(rallyBox,w,h,scale);
        if(rally.Stage==Beat.Carry&&!AtRally(rallyFront)&&!AtRally(rallyBack)&&rally.ReadLength<=0){
            void RoutePin(V p,string label,Color32 colour){
                V screen=Screen2(Ground(p,2.6f),scale,h);
                if(screen.x<34||screen.y<109||screen.x>w-34||screen.y>h-63)return;
                Pin(screen,colour);
                Fill(new(screen.x-57,screen.y-36,114,22),dark);
                Caption(new(screen.x-57,screen.y-36,114,22),label,13,colour,true);
            }
            RoutePin(rallyFront,"DAVEM U ZÁBRANY",amber);
            RoutePin(rallyBack,"ZA STÁNKY",teal);
            Marker(D(foot,rallyFront)<D(foot,rallyBack)?rallyFront:rallyBack,w,h,scale);
        }
        if((rally.Stage==Beat.Fence||rally.Stage==Beat.Listen)&&!AtRally(rallyView,2.4f))
            Marker(rallyView,w,h,scale);
        if(rally.Stage==Beat.Listen)
            Caption(new(x,88,width,22),
                (rally.HeardPublic?"✓ ":"○ ")+"Vysílání      "+(rally.HeardPrivate?"✓ ":"○ ")+"Odposlech",
                14,teal,true);
        if(rally.Stage==Beat.Run){
            Fill(new(x,83,width,4),Ink(0x39464d));
            Fill(new(x,83,width*Clamp01(rally.Elapsed/Zlin.Story.Barumka.RunLength),4),amber);
        }
    }
}
