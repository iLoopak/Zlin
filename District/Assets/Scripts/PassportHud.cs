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
        Caption(new(x,y+102,286,27),passMask==3?"Vrať se k prvnímu stolu v Ranní.":"Obě místa v libovolném pořadí.",16,smoke,false,TextAnchor.MiddleLeft);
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
        KeyHint(x,area.yMax-26,"J",passMask==3?"U stolu ukončit okruh":"Na místě získat razítko",244);
    }

    // One world marker: the nearest uncollected visit. M shows both, either order works.
    // Aim the edge arrow in camera space even when a far target is behind the view.
    void PassDirection(Stamp s,float w,float h,float scale){
        V delta=s.p-Target;
        float d=delta.magnitude;
        var q=cam.WorldToScreenPoint(Ground(s.p,1.9f));
        V p=new(q.x/scale,h-q.y/scale);
        if(q.z>0&&new Rect(35,110,w-70,h-252).Contains(p)){
            PassSeal(p,25+2*Sin(clock*5),true,s.mark);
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
    void PassportHud(float w,float h,float scale){
        if(paused||!PassportAllowed||passDesk==null)return;
        if(legend&&!PassActive){
            Fill(new(w/2-168,62,336,31),dark);
            Caption(new(w/2-168,62,336,31),"J   Zlínský pas u prvního stolu v Ranní",14,passInk,true);
            return;
        }
        float mid=w/2;
        Stamp near=NearbyStamp(),target=null;
        foreach(var s in stamps){
            if(PassActive){if(!Wanted(s))continue;}
            else if(driving||below||s!=passDesk&&s.found||D(s.p,Target)>10)continue;
            if(target==null||D(s.p,Target)<D(target.p,Target))target=s;
        }
        if(!legend&&target!=null&&target!=near)PassDirection(target,w,h,scale);
        void Row(float y,string line,int size,Color32 col)=>Caption(new(mid-207,y,414,21),line,size,col,true);
        if(PassActive){
            string left=(passMask&1)!=0?"A hotovo":"A · "+circuit.a.label;
            string right=(passMask&2)!=0?"B hotovo":"B · "+circuit.b.label;
            Fill(new(mid-212,19,424,65),dark);
            Row(21,$"ZLÍNSKÝ PAS    {PassTime(PassElapsed)}   /   {(passDrove?"s autem":"pěšky")}",13,passInk);
            Row(40,passMask==3?"Zpět k prvnímu stolu v Ranní":left+"    /    "+right,16,paper);
            Row(60,"M   mapa     ·     Backspace   ukončit okruh",11,dim);
        }
        if(near==passDesk&&!PassActive&&warned<=clock){
            var r=circuits[passSelection];
            Fill(new(mid-212,h-131,424,89),dark);
            Row(h-128,$"ZLÍNSKÝ PAS   /   {r.name}   {passSelection+1}/{circuits.Count}",14,passInk);
            Row(h-108,r.a.label+"   +   "+r.b.label+"   +   návrat",15,paper);
            Row(h-87,$"Rekord bez nárazu    pěšky {PassTime(r.onFoot)}   /   s autem {PassTime(r.withCar)}",12,dim);
            Row(h-66,"J   vyrazit     ·     Tab   jiná trasa",14,amber);
        }else if(near!=null&&(Wanted(near)||near!=passDesk&&!near.found)){
            Fill(new(mid-176,h-122,352,30),dark);
            Row(h-117,near==passDesk?"J   uzavřít okruh v Ranní":"J   razítko · "+near.label,15,passInk);
        }
        float t=clock-stampAt;
        if(t<0||t>3.5f)return;
        float punch=Clamp01(1-t/.12f);
        float y=h-206-punch*18+18*Clamp01((t-3.23f)/.27f);
        Fill(new(mid-211,y,422,56),dark);
        PassSeal(new(mid-181,y+28),34+18*punch,true,lastStamp.mark);
        Type(new(mid-153,y+4,354,25),stampLine,17,passInk,true);
        Type(new(mid-153,y+29,354,20),stampDetail,13,paper);
    }
}
