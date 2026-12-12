using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using Leg=Zlin.Story.Ranni.Leg;
using Handoff=Zlin.Story.Ranni.Handoff;

public partial class District {
    string RanniObjective(){
        switch(ranni.Goal){
            case Leg.Coffee:
                if(driving&&D(Target,RanniGoal)<12)return "Zastav u chodníku a vystup";
                if(AtRanniGoal)return ranni.DoorsOpen?"E   Podat tátovi kafe":RanniCanCall?"Čekej na šestku   /   F   Zavolat tátovi":"Počkej na šestku směr Kocanda";
                return ranni.SecondStop?"Chyť šestku na další zastávce":"Dones tátovi kafe k Jednadvacítce";
            case Leg.Pickup:
                if(AtCounter)return "E   Vzít zakázku     F   Přečíst recept";
                return ranni.Coffee==Handoff.Missed?"Šestka je pryč. Vrať se k Žance":"Vrať se k pultu pro koláče";
            case Leg.Site:
                if(AtRanniGoal)return "E   Předat     F   Prohlédnout tabuli";
                if(driving&&D(Target,modulFront)<14)return "Zaparkuj a dojdi ke stolku MODUL";
                return "Doruč objednávku na Dvacátou";
            default:return AtCounter?"E   Vyúčtovat u Žanky":"Odnes tržbu k pultu v Ranní";
        }
    }

    void RanniHud(float w,float h,float scale){
        if(!ranni.Active||paused)return;
        if(ranni.Talking){
            var page=ranni.Current;
            float width=Min(720,w-54),left=(w-width)/2,top=h-182;
            Fill(new(left,top,width,152),Ink(0x0b161b,249));
            Fill(new(left,top,5,152),page.offer?teal:amber);
            Caption(new(left+22,top+11,width-44,22),page.speaker,14,amber,true,TextAnchor.MiddleLeft);
            Caption(new(left+width-180,top+11,158,22),"DOMA    /    01.1",12,dim,true,TextAnchor.MiddleRight);
            bool wrap=textStyle.wordWrap;
            textStyle.wordWrap=true;
            Caption(new(left+22,top+38,width-44,65),page.text,21,paper,false,TextAnchor.MiddleLeft);
            textStyle.wordWrap=wrap;
            Fill(new(left+22,top+108,width-44,1),Ink(0x354854));
            string keys=page.offer?"1   Vzít obálku           2   Odmítnout":ranni.FinalCard?"E   Volná jízda":"E   Dál            Mezerník   Přeskočit rozhovor";
            Caption(new(left+22,top+115,width-44,27),keys,15,page.offer?teal:paper,true,TextAnchor.MiddleLeft);
            return;
        }
        float x=w*.5f-238;
        Fill(new(x,18,476,62),dark);
        Fill(new(x,18,4,62),amber);
        Type(new(x+14,21,330,20),"BÍLÝ KŮŇ   /   RANNÍ",13,amber,true);
        Type(new(x+14,42,349,30),RanniObjective(),16,paper,true);
        Type(new(x+316,21,145,20),"Backspace   ukončit",11,dim,false,TextAnchor.MiddleRight);
        string info=ranni.Goal switch {
            Leg.Coffee=>ranni.DoorsOpen?$"6   •   {CeilToInt(lineSix.dwell-1.9f)} s":"6   Kocanda",
            Leg.Site=>$"Káva  {CeilToInt(ranni.CoffeeLeft)} %",
            Leg.Home=>$"+{ranni.Tip} Kč",
            _=>"Kavárna"
        };
        Type(new(x+359,42,102,30),info,15,ranni.Goal==Leg.Site&&ranni.CoffeeLeft<50?alarm:teal,true,TextAnchor.MiddleRight);
        if(ranni.Goal==Leg.Site){
            Fill(new(x,80,476,3),Ink(0x354854));
            Fill(new(x,80,476*ranni.CoffeeLeft/100,3),ranni.CoffeeLeft>=50?teal:alarm);
        }
        if(!AtRanniGoal)Marker(RanniGoal,w,h,scale);
    }
}
