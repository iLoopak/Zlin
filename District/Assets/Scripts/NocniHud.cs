using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using NightRun=Zlin.Story.Nocni.Beat;

public partial class District {
    void ServiceHud(float w,float h,float scale){
        if(!ServiceActive||paused)return;
        if(nocni.Speaking){
            var page=nocni.Current;
            CastDialogue(w,h,page.who,page.text,"NOC  /  24. LISTOPADU","E  Dál     Mezerník  Přeskočit     Backspace  Návrat",nocni.Stage==NightRun.Test);
        }else if(nocni.Stage==NightRun.Ask){
            CastDialogue(w,h,"VOJTA   /   KOPIE Z MYČKY","Stejný řádek osm let za sebou. Jak se zeptáš?",
                "NOC  /  U KABINY","1   Zeptat se na výšku     2   Ukázat týmovou fotku",true);
        }else if(ServiceAtDesk){
            CastDialogue(w,h,"ATLAS   /   SLUŽEBNÍ VĚCI","Důkaz zůstane u tebe. Klíče a kartu můžeš vrátit tady, nebo je předat až písemně s Ivou.",
                "NOC  /  PŘEVZETÍ","1   Vrátit na místě     2   Zapsat s Ivou",true);
        }else{
            string prompt=nocni.Stage switch {
                NightRun.Stop=>"E   Nastoupit do služebního vozu",
                NightRun.Rear=>ServiceAtRear?"E   Vzít desky":"Projdi kloubem k zadní lavici",
                NightRun.Cab=>ServiceAtCab?"E   Položit kopii u kabiny":"Vrať se s deskami ke kabině",
                NightRun.Coast=>"Trolejbus zpomaluje · další pokyn od Jindry",
                NightRun.Test=>ServiceAtCab?"E   Potvrdit světlo     F   Nechat to na Jindrovi":"Vrať se k panelu u kabiny",
                NightRun.Out=>"Jízda k Atlasu",
                NightRun.Door=>ServiceAtDoor?"E   Vystoupit":"Přejdi k předním dveřím",
                NightRun.Handoff=>"Zastav se u předávacího místa",
                NightRun.Final=>"E   Pokračovat pěšky",
                _=>""
            };
            float width=Min(w-34,540),x=(w-width)*.5f;
            DispatchCard(new(x,18,width,66),amber);
            Ledger(new(x+14,21,width-140,24),"NOČNÍ SLUŽEBNÍ  /  01:38",12,amber);
            Caption(new(x+width-148,23,132,22),"Backspace   Návrat",12,dim,false,TextAnchor.MiddleRight);
            Type(new(x+15,46,width-30,31),prompt,width<460?14:17,paper,true);
            if(nocni.Stage==NightRun.Handoff)Marker(ServiceDesk,w,h,scale);
            if(ServiceAboard){
                float band=Min(280,w-34),l=(w-band)*.5f,y=h-102;
                DispatchCard(new(l,y,band,54),teal);
                Fill(new(l+16,y+28,band-32,3),Ink(0x687a77));
                for(int i=1;i<=5;i++)Fill(new(l+16+i*(band-32)/6,y+24,1,10),dim);
                float needle=InverseLerp(-7.2f,7.36f,serviceLocal.y);
                Fill(new(l+16+needle*(band-32)-2,y+22,4,14),amber);
                Caption(new(l+16,y+8,band-32,14),"Kloub a lavice                         Kabina",11,dim,true);
            }
            if(nocni.Stage==NightRun.Test&&ServiceAtCab){
                float bar=Min(372,w-34),l=(w-bar)*.5f,y=97,span=bar-36;
                DispatchCard(new(l,y,bar,74),teal);
                string cue=serviceSignalHit<0?"Vedle · můžeš to zkusit znovu":
                    nocni.Needle>=nocni.Left&&nocni.Needle<=nocni.Right?"SVĚTLO   /   E":"PŘÍJEM   "+nocni.Pulses+" / 2";
                Caption(new(l+12,y+5,bar-24,28),cue,15,paper,true);
                Fill(new(l+18,y+47,span,6),Ink(0x42565b));
                Fill(new(l+18+nocni.Left*span,y+43,(nocni.Right-nocni.Left)*span,14),teal);
                Fill(new(l+16+nocni.Needle*span,y+39,4,22),paper);
            }
        }
        if(serviceFade>0){
            float fade=Sin(PI*Clamp01(1-serviceFade/.79f));
            Fill(new(0,0,w,h),Ink(0x0b1217,(byte)(Clamp01(fade)*225)));
        }
    }
}
