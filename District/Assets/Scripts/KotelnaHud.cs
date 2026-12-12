using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;
using Beat=Zlin.Story.Kotelna.Beat;
using Cargo=Zlin.Story.Kotelna.Cargo;

public partial class District {
    V KilnCrossing(){
        if(foot.x>130.08f)return kilnReceiver;
        float z=kiln.Load==Cargo.House||foot.y>261.3f?264.85f:257.54f;
        return foot.x<127.67f&&Abs(foot.y-z)>.17f?new V(127.71f,z):new V(130.21f,z);
    }

    void KilnHud(float w,float h,float scale){
        if(!KilnActive||paused)return;
        if(kiln.Intro){
            float band=Min(56,h*.072f);
            Fill(new(0,0,w,band),Ink(0x0b191e));
            Fill(new(0,h-band,w,band),Ink(0x0b191e));
            Caption(new(23,h-band,w-410,band),"KOTELNA   /   VÝDEJNÍ DVŮR   /   05:51",15,paper,true,TextAnchor.MiddleLeft);
            Caption(new(w-382,h-band,350,band),"Mezerník   Přeskočit úvod    Backspace   Konec",13,dim,false,TextAnchor.MiddleRight);
            return;
        }
        if(kiln.Talking){
            var page=kiln.Current;
            CastDialogue(w,h,page.who,page.text,"KOTELNA  /  30. LISTOPADU","E  Dál     Mezerník  Přeskočit     Backspace  Návrat",kiln.Closed);
            return;
        }
        V goal=kiln.Stage switch{
            Beat.Intake=>kilnIntake,Beat.Bench=>kilnBench,Beat.Carry=>KilnCrossing(),Beat.Exit=>kilnExit,
            _=>D(foot,kilnHouse)<D(foot,kilnSeveral)?kilnHouse:kilnSeveral
        };
        bool near=KilnAt(goal);
        string line=kiln.Stage switch{
            Beat.Intake=>!near?"Dojdi k výdeji označenému BÍLÁ":kiln.InReach?"E   Vzít bílou přepravku":
                kiln.Misses==0?"Počkej, až bude přepravka u světla":"Přepravka se vrátí v dalším kole",
            Beat.Bench=>near?"E   Položit před Ivu":"Dones bílou přepravku k Ivě",
            Beat.Pick=>near?(goal!=kilnHouse?"E   Vzít přehledy více adres":KilnWalkable(foot,.59f)?"E   Vzít bednu pro jeden dům":"Ustup kousek od regálu, ať máš místo na bednu"):"Vyber jednu z označených beden",
            Beat.Carry=>KilnAt(kilnReceiver)?"E   Položit bednu ve výdeji":KilnAt(KilnShelf(kiln.Load))?"E   Vrátit na regál":
                kiln.Load==Cargo.House?"S velkou bednou na široký ochoz":"Přenes přehledy přes suchou lávku nebo ochoz",
            Beat.Exit=>near?"E   Uzavřít výdej a odejít":"Vyjdi východní stranou dvora",_=>""
        };
        float size=Min(563,w-38),x=(w-size)*.5f;
        DispatchCard(new(x,18,size,74),kiln.Closed?teal:amber);
        Ledger(new(x+14,21,size-165,24),"KOTELNA  /  VÝDEJNÍ DVŮR",12,amber);
        Caption(new(x+size-158,23,142,22),"Backspace   Návrat",12,dim,false,TextAnchor.MiddleRight);
        Type(new(x+15,45,size-30,29),line,size<460?15:17,paper,true);
        string help=kiln.Stage==Beat.Intake&&near&&!kiln.Assisted?"F   Pomoct s přepravkou":kiln.Stage==Beat.Pick?
            "Velká: široký ochoz   ·   Malá: projde i po lávce":"";
        Caption(new(x+15,69,size-30,19),help,12,dim,false,TextAnchor.MiddleLeft);
        if(kiln.Stage==Beat.Pick){
            var safe=new Rect(30,124,w-60,h-220);
            foreach(var p in new[]{kilnHouse,kilnSeveral}){
                V spot=Screen2(Ground(p,1.3f),scale,h);
                if(safe.Contains(spot))Pin(spot,p==kilnHouse?amber:teal);
            }
        }
        if(!near)Marker(goal,w,h,scale);
    }
}
