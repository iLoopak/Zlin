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
            float size=26+name.Length*7.8f;
            var r=new Rect(Clamp(p.x-size/2,area.x+3,area.xMax-size-3),p.y>area.y+43?p.y-38:p.y+14,size,20);
            Fill(r,dark);Caption(r,name,12,passInk,true);
        }
        if(full&&area.width>610){
            string tip=PassActive?(passMask==3?"Zpět do Ranní":"A + B, pak zpět do Ranní"):"J  ·  u prvního stolu v Ranní";
            Caption(new(area.center.x-128,area.y-49,338,44),$"PAS  {stampCount}/{stamps.Count}   /   {tip}",13,passInk,true);
        }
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
        if(target!=null&&target!=near)PassDirection(target,w,h,scale);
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
