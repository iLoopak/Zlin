using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using WashBeat=Zlin.Story.Mycka.Beat;
using WashTo=Zlin.Story.Mycka.Recipient;

public partial class District {
    void ArchiveHud(float w,float h,float scale){
        if(!ArchiveActive||paused)return;
        if(archive.Talking){
            var page=archive.Current;
            CastDialogue(w,h,page.speaker,page.text,"MYČKA  /  23. LISTOPADU","E  Dál     Mezerník  Přeskočit     Backspace  Návrat",archive.HasProof);
            return;
        }
        if(archive.Comparing){ArchiveTable(w,h);return;}
        if(archive.Stage==WashBeat.Decide){
            CastDialogue(w,h,"VOJTA   /   KOPIE DÁRKY","Patrik neví, že kniha byla pro něho. Táta ví, proč je jeho jméno mezi dárky. Komu ji ukážeš jako první?",
                "MYČKA  /  PŘÍLOHA","1   Patrikovi osobně     2   Nejdřív Jindrovi",true);
            return;
        }
        string action=archive.Stage switch{
            WashBeat.Door=>ArchiveNear?"E   Vstoupit do předávacího boxu":"Jdi ke vstupu do servisního boxu",
            WashBeat.Folder=>ArchiveNear?"E   Vzít čistopis":"Vezmi složku ze vstupního regálu",
            WashBeat.Align=>ArchiveNear?"E   Přiložit různé listy k otlaku":"Vezmi čistopis k zelené lampě",
            WashBeat.Proof=>ArchiveNear?"E   Zvednout potvrzenou kopii":
                archivePulse>0?"Strojovna dojíždí · doklady jsou u jantarové lampy":"Obejdi dráhu a vezmi kopii vzadu",
            WashBeat.Recipient=>archive.SendTo==WashTo.Patrik?
                (ArchiveNear?"E   Ukázat kopii Patrikovi":"Patrik čeká u přední části boxu"):
                (ArchiveNear?"E   Zavolat Jindrovi":"Dojdi k telefonu u pravé stěny"),
            WashBeat.Exit=>ArchiveNear?"E   Předat popis a odejít":"Dokonči předání u otevřené strany",
            _=>""
        };
        float size=Min(552,w-38),x=(w-size)*.5f;
        DispatchCard(new(x,18,size,66),amber);
        Ledger(new(x+14,21,size-151,24),"MYČKA  /  ARCHIV NA SVITU",12,amber);
        Caption(new(x+size-148,23,132,22),"Backspace   Návrat",12,dim,false,TextAnchor.MiddleRight);
        Type(new(x+15,46,size-30,31),action,size<450?14:17,paper,true);
        if(!ArchiveNear)Marker(ArchiveGoal,w,h,scale);
    }

    void ArchiveTable(float w,float h){
        float width=Min(615,w-36),height=Min(381,h-45),top=(h-height)/2,left=(w-width)/2;
        float px=left+22,pw=width-44,row=top+.32f*height,step=pw*.117f;
        DispatchCard(new(left,top,width,height),teal);
        Ledger(new(px,top+14,pw,22),"MYČKA  /  OTLAK POD ČISTOPISEM",14,teal);
        Caption(new(px,top+39,pw,25),"Dvě vyražené rysky mají sedět do otlaku.",17,paper,true,TextAnchor.MiddleLeft);
        float tile=(pw-16)/3;
        for(int i=0;i<3;i++){
            float x=px+i*(tile+8);
            bool sel=archive.Candidate==i;
            Fill(new(x,top+73,tile,33),sel?Ink(0x456456):Ink(0x273b40));
            Caption(new(x+3,top+73,tile-6,33),$"{i+1}  {Zlin.Story.Mycka.Date(i)}",width<470?12:15,sel?paper:dim,true);
        }
        float band=Min(3.35f*step,238),baseX=px+pw*.462f,paperY=row+height*.15f,rubY=row+height*.34f;
        Fill(new(px,row+22,pw,height*.355f),Ink(0x13292d));
        Caption(new(px+6,paperY-12,pw*.28f,25),"OTLAK",13,teal,true,TextAnchor.MiddleLeft);
        Caption(new(px+6,rubY-12,pw*.28f,25),"LIST",13,paper,true,TextAnchor.MiddleLeft);
        float x0=baseX-band*.37f;
        bool good=archive.Rubbing==Zlin.Story.Mycka.PaperMask;
        for(int i=0;i<6;i++){
            float x=x0+i*step;
            Fill(new(x-1,paperY-22,2,rubY-paperY+44),Ink(0x37534f));
            Caption(new(x-11,paperY-37,22,17),(i+1).ToString(),11,dim,true);
            if((Zlin.Story.Mycka.PaperMask&(1<<i))!=0){
                Icon(disc,new UnityEngine.Vector2(x,paperY),19,teal);
                Icon(disc,new UnityEngine.Vector2(x,paperY),8,dark);
            }
            if((archive.Rubbing&(1<<i))!=0)Icon(disc,new UnityEngine.Vector2(x,rubY),13,paper);
        }
        string note=archive.Help?"Iva: „Je to 29. října 2019. Posuň ho k pravému okraji.“":
            good?"Obě rysky sedí nad sebou.":archive.Attempts>0?
            "Rysky se neshodují. Zkus jiný list nebo ho posuň.":"Najdi list se stejnou vzdáleností rysek.";
        Caption(new(px,row+height*.42f,pw,24),note,width<470?13:15,good?teal:paper,true);
        Caption(new(px,top+height-60,pw,23),"1–3  List     A / D  Posun     E  Ověřit",15,paper,true);
        Caption(new(px,top+height-34,pw,21),"F  Pomoc od Ivy     Backspace  Odstoupit",13,dim,false);
    }
}
