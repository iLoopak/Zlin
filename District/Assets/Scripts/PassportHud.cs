using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly Color32 passInk=Ink(0x9fe5cd);
    void PassSeal(V p,float d,bool filled,string mark=null){
        Icon(disc,p,d+4,dark);Icon(disc,p,d,passInk);
        Icon(disc,p,d-4,Ink(0x16352f));
        if(mark!=null)Caption(new(p.x-d/2,p.y-d/2,d,d),mark,Min(16,RoundToInt(d*.49f)),passInk,true);
        else if(filled)Icon(disc,p,d*.48f,passInk);
    }
    void PassportMap(System.Func<V,V> at,Rect area,bool full){
        if(!PassportAllowed||paused)return;
        foreach(var s in stamps){
            if(!full&&!Wanted(s))continue;
            var p=at(s.p);
            if(p.x<area.xMin+10||p.x>area.xMax-10||p.y<area.yMin+10||p.y>area.yMax-10)continue;
            bool next=Wanted(s);
            PassSeal(p,next?17:11,s.found&&!next);
            if(!full||!next)continue;
            string name=(s==passDesk?"Cíl":s==circuit.a?"A":"B")+" · "+s.label;
            AtlasLabel(area,p,name,passInk,urgent:true);
        }
    }

    // Use the itinerary margin when a two-stop outing replaces the story
    // guide. It also names each destination if the two symbols coincide.
    void PassportItinerary(Rect area,float w){
        if(!PassportAllowed||!PassActive||paused||w-area.xMax<338||area.height<487)return;
        float x=area.xMax+Min(57,w-area.xMax-312),y=area.y;
        Display(new(x,y-8,286,61),"Zlínský pas",41,chalk);
        Caption(new(x,y+64,286,36),circuit.name,22,chalk,true,TextAnchor.MiddleLeft);
        Caption(new(x,y+102,286,27),passMask==3?"Vrať se k prvnímu stolu v Ranní.":"U obou míst stiskni J, pořadí je na tobě.",15,smoke,false,TextAnchor.MiddleLeft);
        float line=y+178;
        Fill(new(x+12,line,2,146),Ink(0x9caeaa,150));
        void Stop(Stamp stop,string tag,bool collected){
            bool active=Wanted(stop);
            Station(new(x+13,line),active,collected);
            Ledger(new(x+42,line-25,244,23),tag+(collected?"  /  HOTOVO":""),14,active?deskBrass:smoke);
            Caption(new(x+42,line-2,244,31),stop.label,18,active?chalk:smoke,true,TextAnchor.MiddleLeft);
            line+=73;
        }
        Stop(circuit.a,"A",(passMask&1)!=0);
        Stop(circuit.b,"B",(passMask&2)!=0);
        Stop(passDesk,"CÍL",false);
        int record=circuit.Best(passDrove);
        Ledger(new(x,area.yMax-101,286,28),(passDrove?"S AUTEM":"PĚŠKY")+"    "+PassTime(PassElapsed),16,passInk);
        Caption(new(x,area.yMax-69,286,27),record>0?"Rekord bez nárazu: "+PassTime(record):"Do rekordů jen bez nárazu.",15,smoke,false,TextAnchor.MiddleLeft);
        Caption(new(x,area.yMax-26,286,24),"M zavře plán · pak pokračuj v okruhu",15,chalk,false,TextAnchor.MiddleLeft);
    }

    // One world marker: the nearest uncollected visit. M shows both, either order works.
    // Aim the edge arrow in camera space even when a far target is behind the view.
    void PassDirection(Stamp s,float w,float h,float scale){
        V delta=s.p-Target;
        float d=delta.magnitude;
        var q=cam.WorldToScreenPoint(Ground(s.p,1.9f));
        V p=new(q.x/scale,h-q.y/scale);
        if(q.z>0&&new Rect(35,110,w-70,h-252).Contains(p)){
            PassSeal(p,reduceShake?25:25+2*Sin(clock*5),true,s.mark);
            if(d<5)return;
        }else{
            if(!PassActive)return;
            V f=F(bearing),dir=new(V.Dot(delta,Right(f)),-V.Dot(delta,f));
            p=new V(w/2,h/2)+dir*Min((w/2-50)/Max(.001f,Abs(dir.x)),(h/2-154)/Max(.001f,Abs(dir.y)));
            float a=Atan2(dir.x,-dir.y)*Rad2Deg;
            Icon(arrow,p,28,dark,a);Icon(arrow,p,21,passInk,a);
        }
        Type(new(p.x-43,p.y-32,86,18),$"{RoundToInt(d)} m",13,paper,true,TextAnchor.MiddleCenter);
    }
    static int PassStamps(int mask)=>(mask&1)+(mask>>1&1);
    Stamp PassNext(Stamp near){
        if(!PassActive)return null;
        if(passMask==3)return passDesk;
        if(near!=null&&Wanted(near))return near;
        if(!Wanted(circuit.a))return circuit.b;
        if(!Wanted(circuit.b))return circuit.a;
        return (circuit.a.p-Target).sqrMagnitude<=(circuit.b.p-Target).sqrMagnitude?circuit.a:circuit.b;
    }
    // Keep the optional offer a little like a paper ticket. Only show the two
    // actual places after Tab, not a row of route indices or empty records.
    void PassKey(float x,float y,float width,string key,string text,bool primary=false){
        float cap=Max(23,14+key.Length*8);
        Fill(new(x,y,cap,22),primary?passInk:Ink(0x2a4a44));
        Caption(new(x,y,cap,22),key,13,primary?deskInk:passInk,true);
        Caption(new(x+cap+8,y-2,width-cap-8,26),text,15,chalk,primary,TextAnchor.MiddleLeft);
    }
    void PassportOffer(float w,float h){
        float width=414,height=PassRoutePreview?80:55,x=(w-width)*.5f,y=h-height-43;
        DispatchCard(new(x,y,width,height),passInk);
        Caption(new(x+13,y+3,width-26,23),"Zlínský pas · volitelný okruh",15,passInk,true,TextAnchor.MiddleLeft);
        if(PassRoutePreview){
            var r=circuits[passSelection];
            Caption(new(x+13,y+26,width-26,23),r.a.label+" + "+r.b.label,15,paper,false,TextAnchor.MiddleLeft);
        }
        float actions=y+height-29;
        PassKey(x+13,actions,240,"J","Získat 2 razítka a vrátit se",true);
        if(circuits.Count>1)PassKey(x+263,actions,137,"Tab","Jiná trasa");
    }
    void PassportProgress(float w,Stamp target,bool ready){
        float width=462,x=(w-width)*.5f,y=19;
        DispatchCard(new(x,y,width,80),passInk);
        Caption(new(x+13,y+3,180,22),"Zlínský pas",14,passInk,true,TextAnchor.MiddleLeft);
        Caption(new(x+width-124,y+3,111,22),$"Razítka {PassStamps(passMask)}/2",14,passInk,false,TextAnchor.MiddleRight);
        string title=target==passDesk?(ready?"První stůl v Ranní":"Vrať se k prvnímu stolu v Ranní"):target.label;
        if(target!=passDesk&&!ready){
            string walk=driving?((target.p-Target).sqrMagnitude<=36?"Vystup pro razítko: ":"Dojeď pro razítko: "):"Dojdi pro razítko: ";
            title=walk+title;
        }
        Caption(new(x+13,y+24,width-26,28),title,19,chalk,true,TextAnchor.MiddleLeft);
        if(ready){
            PassKey(x+13,y+52,181,"J",target==passDesk?"Dokončit okruh":"Vzít razítko",true);
            PassKey(x+187,y+52,74,"M","Mapa");
        }else PassKey(x+13,y+52,224,"M","Místa na mapě");
        PassKey(x+269,y+52,width-282,"Backspace","Zrušit okruh");
    }
    void PassportHud(float w,float h,float scale){
        if(paused||!PassportAllowed||passDesk==null||!PassActive&&(legend||StoryGuidePinned||AtCounter))return;
        float mid=w*.5f,t=clock-stampAt;
        bool toast=stampLine!=null&&lastStamp!=null&&t>=0&&t<3.5f;
        Stamp near=NearbyStamp();
        if(PassActive&&PassNext(near) is Stamp target){
            if(!legend&&target!=near)PassDirection(target,w,h,scale);
            PassportProgress(w,target,target==near&&PassStampReady);
        }else if(near!=null&&!toast&&warned<=clock&&PassStampReady){
            if(near==passDesk&&circuits.Count>0)PassportOffer(w,h);
            else if(near!=passDesk&&!near.found){
                Fill(new(mid-137,h-83,274,35),dark);
                PassKey(mid-129,h-77,259,"J","Přidat razítko do sbírky",true);
            }
        }
        if(!toast||warned>clock)return;
        float punch=reduceShake?0:Clamp01(1-t/.12f);
        float y=h-127-punch*18+(reduceShake?0:18*Clamp01((t-3.23f)/.27f));
        Fill(new(mid-211,y,422,56),dark);
        PassSeal(new(mid-181,y+28),34+18*punch,true,lastStamp.mark);
        Type(new(mid-153,y+4,354,25),stampLine,17,passInk,true);
        Type(new(mid-153,y+29,354,20),stampDetail,13,paper);
    }
}
