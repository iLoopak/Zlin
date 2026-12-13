using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

// Zlínský pas. A permanent collection and a voluntary two-stop circuit share the same
// stations. An old souvenir never counts as a visit in a new circuit.
public partial class District {
    const string PassPrefix="zlin.passport.v1.";
    sealed class Stamp {
        public string id,label;
        public V p;
        public bool found;
        public string mark=>id switch {
            "svit.ranni"=>"R","svit.6"=>"6","svit.20"=>"20","svit.12"=>"12",
            "prace.od"=>"OD","centrum.kastany.tisk"=>"T","tower21-service"=>"21",
            "trznice-stall"=>"TR",_=>"Z"
        };
    }
    sealed class Circuit {
        public Stamp a,b;
        public string id,name;
        public int onFoot,withCar; // tenths, 0 = not yet completed without a collision
        public int Best(bool drove)=>drove?withCar:onFoot;
        public string Key(bool drove)=>PassPrefix+"best."+id+(drove?".drive":".walk");
    }
    readonly List<Stamp> stamps=new();
    readonly List<Circuit> circuits=new();
    Stamp passDesk,lastStamp;
    Circuit circuit;
    int passSelection,passMask,passHits,stampCount;
    bool passDrove;
    float passStart,stampAt=-10,passPreviewUntil;
    string stampLine,stampDetail;
    bool PassportAllowed=>job==Job.None&&!KilnActive&&!ArchiveActive&&!ServiceActive&&!RallyActive&&!ranni.Active&&!odvoz.Active&&!StoryTalking&&!gallery.active&&!ranni.Talking;
    bool PassActive=>circuit!=null;
    bool CanStamp=>PassportAllowed&&!driving&&!below&&!paused&&!atlasOpen;
    bool PassStampReady=>clock-stampAt>=.4f;
    bool PassRoutePreview=>clock<passPreviewUntil;

    // World builders register their own visitor-facing stops, including optional interiors.
    partial void RegisterDiscovery(string key,V position,string label){
        if(stamps.Exists(s=>s.id==key))return;
        stamps.Add(new Stamp{id=key,p=position,label=label});
    }
    void BuildPassport(){
        RegisterDiscovery("svit.ranni",new V(-7.2f,44.7f),"Ranní");
        RegisterDiscovery("svit.6",new V(39.78f,BusZ(39.78f)+2.65f),"Zastávka u 21");
        RegisterDiscovery("svit.20",modulFront,"Dvacátá");
        RegisterDiscovery("svit.12",doorway+new V(-.9f,-.1f),"Budova 12");
        RegisterDiscovery("prace.od",new V(280,-99),"Obchodní dům");
        passDesk=stamps.Find(s=>s.id=="svit.ranni");
        foreach(var s in stamps){
            s.found=!testing&&PlayerPrefs.GetInt(PassPrefix+"stamp."+s.id)==1;
            if(s.found)stampCount++;
        }
        void Add(string id,string name,string first,string second){
            var route=new Circuit{id=id,name=name,a=stamps.Find(s=>s.id==first),b=stamps.Find(s=>s.id==second)};
            if(route.a==null||route.b==null)return; // A region not installed must never strand a run.
            if(!testing){
                route.onFoot=PlayerPrefs.GetInt(route.Key(false));
                route.withCar=PlayerPrefs.GetInt(route.Key(true));
            }
            circuits.Add(route);
        }
        Add("six","Od šestky k dílně","svit.6","svit.20");
        Add("square","Přes náměstí","svit.12","prace.od");
        Add("press","Čerstvé vydání","svit.12","centrum.kastany.tisk");
        Add("halls","Za dvěma dveřmi","tower21-service","trznice-stall");
    }
    Stamp NearbyStamp(){
        if(!CanStamp)return null;
        foreach(var s in stamps){
            if(D(foot,s.p)>1.4f||s==passDesk&&!Inside)continue;
            if(!Solid(V.Lerp(foot,s.p,.5f),.1f))return s;
        }
        return null;
    }
    int StampBit(Stamp s)=>!PassActive?0:s==circuit.a?1:s==circuit.b?2:0;
    bool Wanted(Stamp s)=>PassActive&&(passMask==3?s==passDesk:(StampBit(s)&~passMask)!=0);
    static string PassTime(int t)=>t<=0?"–":$"{t/600}:{t/10%60:00},{t%10}";
    int PassElapsed=>Max(1,RoundToInt((clock-passStart)*10));
    void PassportStep(){
        if(!PassportAllowed){circuit=null;stampAt=-10;passPreviewUntil=0;return;}
        if(PassActive&&driving)passDrove=true;
    }
    void PassportInput(Keyboard k){
        if(!PassportAllowed||paused||atlasOpen)return;
        if(k.backspaceKey.wasPressedThisFrame&&PassActive){
            circuit=null;stampAt=-10;Warn("Okruh zrušen · razítka zůstávají");UiSound("ui.tick");
        }else if(k.tabKey.wasPressedThisFrame)NextCircuit();
        else if(k.jKey.wasPressedThisFrame)StampHere();
    }
    void NextCircuit(){
        if(PassActive||circuits.Count<2||passDesk==null||NearbyStamp()!=passDesk)return;
        passSelection=(passSelection+1)%circuits.Count;
        passPreviewUntil=clock+8;
        stampAt=-10;UiSound("ui.tick");
    }
    void StampHere(){
        if(!CanStamp||!PassStampReady)return;
        var s=NearbyStamp();
        if(s==null){
            Warn(PassActive?"Dojdi ke značce na mapě (M).":"Okruh začíná u prvního stolu v Ranní. M ukáže razítka.");
            return;
        }
        if(s==passDesk){
            if(PassActive&&passMask!=3){Warn("Nejdřív posbírej obě razítka z plánu (M).");return;}
            if(!PassActive&&circuits.Count==0)return;
        }
        if(s!=passDesk&&s.found&&!Wanted(s)){Warn("Tohle razítko už máš");return;}
        bool save=!s.found;
        if(save){
            s.found=true;stampCount++;
            if(!testing)PlayerPrefs.SetInt(PassPrefix+"stamp."+s.id,1);
        }
        lastStamp=s;stampAt=clock;
        Play2D("passport.stamp",.76f);
        if(s!=passDesk){
            passMask|=StampBit(s);
            stampLine=s.label;
            stampDetail=(save?"Nové razítko":"Otisk do trasy")+$"  ·  sbírka {stampCount}/{stamps.Count}";
        }else if(!PassActive){
            circuit=circuits[passSelection];passStart=clock;passMask=0;passDrove=false;passHits=collisions;
            // The active HUD now gives the next step immediately.
            stampLine=null;passPreviewUntil=0;
        }else{
            int t=PassElapsed,best=circuit.Best(passDrove);
            bool clean=collisions==passHits,record=clean&&(best==0||t<best);
            if(record){
                if(passDrove)circuit.withCar=t;else circuit.onFoot=t;
                if(!testing)PlayerPrefs.SetInt(circuit.Key(passDrove),t);
                save=true;
            }
            stampLine=$"Hotovo  ·  {(passDrove?"s autem":"pěšky")}  {PassTime(t)}";
            stampDetail=clean?(record?"Nový osobní rekord bez nárazu!":"Bez nárazu  ·  rekord "+PassTime(best)):
                $"Nárazy: {collisions-passHits}  ·  do rekordů jen bez nárazu";
            circuit=null;
            UiSound("ui.confirm");
        }
        if(save&&!testing)PlayerPrefs.Save();
    }
}
