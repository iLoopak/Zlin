using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using Fare=Zlin.Story.Odvoz.Client;
using Night=Zlin.Story.Odvoz.Leg;

public partial class District {
    string OdvozPrompt(){
        switch(odvoz.Goal){
            case Night.Meet:
                if(AtClient)return odvoz.Rider==Fare.Patrik&&!odvoz.SawProgramme?
                    "E   Převzít klíče      F   Program Barumky":"E   Převzít klíče";
                return odvoz.Rider switch {
                Fare.Vlasta=>"Najdi Vlastu před Ranní",
                Fare.Barina=>"Vyzvedni Bařinu na Dvacáté",
                _=>"Najdi Patrika před dvanáctkou"
            };
            case Night.Board:return BesideNightCar?"E   Nastoupit":"Dojdi k autu klienta";
            case Night.Seat:return odvoz.Rider==Fare.Barina?"2   Paměť řidiče":"E   Posunout sedadlo o jeden zub";
            case Night.Road:
                if(odvoz.NeedsRest)return odvoz.Rider==Fare.Barina?"Zastav. Bařina hledá telefon.":"Zastav. Vlastě je zle.";
                if(odvoz.WantsRest)return "Vlasta: „Nemůžem chvilku stát?“";
                if(AtNightDrop&&odvoz.Tail>0)return "REVA je za tebou. Jeď dál.";
                if(AtNightDrop)return NightStationary?"E   Zaparkovat":"Zastav u cíle";
                return odvoz.Rider switch {
                    Fare.Vlasta=>"Na Dvacátou přes třídu T. Bati",
                    Fare.Barina=>"J. A. Bati • před dvanáctku",
                    _=>"K bráně u Domu kultury"
                };
            case Night.Keys:
                if(odvoz.Rider==Fare.Patrik)return "E   Vystoupit a pustit Patrika za volant";
                if(!odvoz.CanLeave)return "1   Vrátit sedadlo";
                if(odvoz.Notch==odvoz.Original)return "E   Předat klíče";
                return "F   Vrátit sedadlo     E   Předat klíče";
            case Night.Exchange:return "Patrik přebírá řízení";
            case Night.Witness:return BesideNightCar?"E   Sednout za volant":"Vrať se k Patrikovu autu";
            case Night.Proof:return "F   Vrátit sedadlo";
            default:return "Auto je na odpis. G   Zkusit tuto jízdu znovu";
        }
    }

    void OdvozHud(float w,float h,float scale){
        if(!odvoz.Active||paused)return;
        if(odvoz.Talking){
            var page=odvoz.Current;
            string keys=odvoz.Invitation?"1   Jako rande?      2   Jako kamarádi":
                odvoz.Choosing?"1   Říct jméno      2   Mlčet":
                odvoz.FinalCard?"E   Volná jízda":"E   Dál            Mezerník   Přeskočit rozhovor";
            CastDialogue(w,h,page.speaker,page.text,"DOMA    /    01.2",keys,odvoz.Choosing);
            return;
        }

        string who=odvoz.Rider switch {Fare.Vlasta=>"VLASTA",Fare.Barina=>"BAŘINA",_=>"PATRIK"};
        float x=w*.5f-262;
        Fill(new(x,18,524,62),dark);Fill(new(x,18,4,62),amber);
        Type(new(x+14,21,286,20),$"ODVOZ    /    0{FareIndex+1}     {who}",13,amber,true);
        Type(new(x+14,42,389,30),OdvozPrompt(),16,paper,true);
        string help=odvoz.Goal is Night.Road or Night.Keys?"G  opakovat     Backspace  konec":"Backspace  konec";
        Type(new(x+284,21,223,20),help,11,dim,false,TextAnchor.MiddleRight);
        string detail=odvoz.CanDrive&&odvoz.Rider!=Fare.Patrik?$"Klid  {CeilToInt(odvoz.Comfort)} %":$"{odvoz.Paid} Kč";
        Type(new(x+403,42,104,30),detail,15,teal,true,TextAnchor.MiddleRight);
        if(odvoz.WantsRest||odvoz.NeedsRest){
            Fill(new(x,80,524,4),Ink(0x354854));
            Fill(new(x,80,524*Clamp01(odvoz.Rest/1.5f),4),teal);
        }
        if(odvoz.Goal==Night.Meet&&!AtClient||odvoz.Goal==Night.Road&&!AtNightDrop||
            (odvoz.Goal is Night.Board or Night.Witness)&&!BesideNightCar)Marker(OdvozGoal,w,h,scale);
        if(odvoz.CanDrive&&odvoz.Tail>0)Mirror(w*.5f-108,92);
        if(odvoz.Goal is Night.Seat or Night.Keys or Night.Exchange or Night.Proof)SeatRail(w*.5f-163,h-164);
    }

    // One diegetic cue in three cars. White is the owner's mark; gold is the
    // current seat. Patrik's wagon initially has no rail prompt at all.
    void SeatRail(float x,float y){
        Fill(new(x,y,326,76),dark);
        string line=odvoz.Goal==Night.Proof?"Kolena narážejí do volantu.":
            odvoz.Rider==Fare.Barina?(odvoz.Notch==odvoz.Original?"1   Majitel":"2   Řidič"):
            odvoz.Rider==Fare.Vlasta?"Bílá ryska na ližině":"Pružina pod sedadlem";
        Caption(new(x+14,y+7,298,23),line,14,paper,true,TextAnchor.MiddleLeft);
        Fill(new(x+31,y+51,264,3),Ink(0x677978));
        for(int i=0;i<5;i++){
            float pos=x+31+i*66;
            bool mark=i==odvoz.Original;
            Fill(new(pos-2,y+(mark?39:45),4,mark?25:13),mark?paper:dim);
            if(i==odvoz.Notch){
                Fill(new(pos-13,y+40,26,6),amber);
                Fill(new(pos-13,y+31,5,15),amber);
            }
        }
    }

    // Stylised rear-view inset; no spawned chase actor on top of ordinary traffic.
    void Mirror(float x,float y){
        float t=odvoz.Tail;
        Fill(new(x,y,216,49),Ink(0x637370));
        Fill(new(x+2,y+2,212,45),dark);
        float centre=x+108+Clamp(ride.steer*17,-17,17);
        for(int i=-1;i<=1;i+=2){
            float p=centre+i*(6+24*t);
            Icon(disc,new(p,y+16),10+t*18,Ink(0xffcb70,68));
            Icon(disc,new(p,y+16),3+t*7,paper);
        }
        Caption(new(x+8,y+26,200,20),"REVA   /   ztrať doprovod",12,amber,true);
    }
}
