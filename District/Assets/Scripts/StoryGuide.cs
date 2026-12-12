using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    readonly struct StoryStop {
        public readonly string Name,Place,Approach,Key;
        public StoryStop(string name,string place,string approach,string key){
            Name=name;Place=place;Approach=approach;Key=key;
        }
    }
    static readonly StoryStop[] storyStops={
        new("Ranní","Kavárna Ranní","Dojdi k pultu uvnitř.","F"),
        new("Odvoz","Kavárna Ranní","Dojdi k pultu uvnitř.","G"),
        new("Barumka","Náměstí Míru","Ke stánku s programem.","B"),
        new("Myčka","Svit · mezi budovami 14 a 15","Pěšky k servisnímu boxu.","Y"),
        new("Noční služební","Zastávka u Jednadvacítky","Pěšky na nástupiště.","N"),
        new("Kotelna","Výdejní dvůr na Svitu","Pěšky k červeným sloupkům.","L"),
    };
    static readonly Color32 storyInk=Ink(0xedca83);
    int storyStop,storyPin=-1,storySeen;

    // These are hints, not unlocks. The actual chapter code decides whether
    // a start is possible, and all five starts can be visited out of order.
    static V StoryAnchor(int stop)=>stop switch{2=>rallyEntry,3=>archiveEntry,4=>ServiceEntry,5=>kilnEntry,_=>counter};
    static V StoryDoor=>new(-7.7f,39.85f);
    V StoryStreetGoal(int stop)=>stop<2&&!Inside?StoryDoor:StoryAnchor(stop);
    bool AtStoryStop(int stop)=>stop switch{
        2=>RallyCanStart,3=>ArchiveCanStart,4=>ServiceCanStart,5=>KilnCanStart,_=>AtCounter
    };

    bool StoryGuideFree=>job==Job.None&&!ranni.Active&&!odvoz.Active&&!RallyActive&&!ArchiveActive&&!ServiceActive&&!KilnActive&&!StoryTalking
        &&!PassActive&&!gallery.active&&!TowerElevated&&!DepartmentRaised&&towerCard==0;
    bool StoryGuideVisible=>StoryGuideFree&&desk==DeskPage.Play&&!paused&&!hideHud&&!below&&(!atmosphere||!atmosphere.PanelOpen);
    bool StoryGuideLayout(float w,float h)=>StoryGuideVisible&&w>=760&&h>=440;
    bool StoryGuidePinned=>storyPin>=0&&StoryGuideVisible;
    int NextStoryStop(){
        for(int i=0;i<storyStops.Length;i++)if((storySeen&(1<<i))==0)return i;
        return 0; // Every authored stop remains replayable.
    }
    void RefreshStoryGuide(){
        if(ranni.Completed)storySeen|=1;
        if(!odvoz.Active&&odvoz.Settled)storySeen|=2;
        if(rally.LastReply!=Zlin.Story.Barumka.Answer.None)storySeen|=4;
        if(archive.LastRecipient!=Zlin.Story.Mycka.Recipient.None)storySeen|=8;
        if(nocni.LastHandover!=Zlin.Story.Nocni.Receipt.None)storySeen|=16;
        if(kiln.LastLoad!=Zlin.Story.Kotelna.Cargo.None)storySeen|=32;
        // A lasting interruption, unlike briefly pausing/map closing.
        if(!StoryGuideFree)storyPin=-1;
    }
    void PrepareStoryGuide(){
        RefreshStoryGuide();
        storyStop=storyPin>=0?storyPin:NextStoryStop();
    }
    bool DismissCityPlan(){
        if(!atlasOpen)return false;
        atlasOpen=false;interact=false;
        return true;
    }
    bool ApplyStoryGuideKey(bool previous,bool next,bool confirm,float w,float h){
        if(!atlasOpen||!StoryGuideLayout(w,h))return false;
        if(previous||next){
            if(previous!=next){
                storyStop=(storyStop+(next?1:storyStops.Length-1))%storyStops.Length;
                UiSound("ui.tick");
            }
            return true;
        }
        if(!confirm)return false;
        storyPin=storyPin==storyStop?-1:storyStop;
        DismissCityPlan();
        UiSound("ui.confirm");
        return true;
    }
    bool StoryGuideInput(Keyboard k){
        if(!atlasOpen)return false;
        float scale=HudScale;
        return ApplyStoryGuideKey(k.upArrowKey.wasPressedThisFrame,k.downArrowKey.wasPressedThisFrame,
            k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame,Screen.width/scale,Screen.height/scale);
    }

    // Only borrow the atlas's spare space; leave its full habitual map size
    // at a typical landscape play resolution. Compact charts get no card.
    static Rect StoryGuideMapRect(float w,Rect plain,float sidebar){
        if(sidebar<=0)return plain;
        float width=Min(plain.width,w-sidebar-104);
        return new Rect(Min((w-width)*.5f,w-width-sidebar-53),plain.center.y-width*mapH/mapW*.5f,width,width*mapH/mapW);
    }
    void StorySeal(V p,float size){
        Icon(disc,p,size+4,dark);
        Icon(disc,p,size,storyInk);
        Icon(disc,p,size-5,dark);
        Icon(disc,p,size*.30f,storyInk);
    }
    void StoryGuideCard(Rect box){
        var s=storyStops[storyStop];
        float x=box.x+16,y=box.y,w=box.width-32;
        bool pinned=storyPin==storyStop,seen=(storySeen&(1<<storyStop))!=0;
        DispatchCard(box,storyInk);
        Ledger(new(x,y+9,w,23),"STOPY PŘÍBĚHU",12,storyInk);
        Caption(new(x,y+9,w,23),$"{storyStop+1} / {storyStops.Length}",12,dim,true,TextAnchor.MiddleRight);
        Type(new(x,y+37,w,29),s.Name,23,paper,true);
        Caption(new(x,y+67,w,22),s.Place,14,paper,true,TextAnchor.MiddleLeft);
        Caption(new(x,y+92,w-47,25),s.Approach,13,dim,false,TextAnchor.MiddleLeft);
        DispatchKey(new(x+w-30,y+92,30,25),s.Key,storyInk);
        Fill(new(x,y+126,w,1),Ink(0x415059));
        Ledger(new(x,y+134,w,18),pinned?"OZNAČENO":seen?"PŘEHRÁNO":storyStop==NextStoryStop()?"DOPORUČENÁ STOPA":"VOLITELNÁ STOPA",10,storyInk);
        Caption(new(x,y+156,w,20),"↑ / ↓   Projít stopy",13,paper,false,TextAnchor.MiddleLeft);
        Caption(new(x,y+179,w,21),pinned?"Enter   Odebrat značku":"Enter   Označit na plánu",14,storyInk,true,TextAnchor.MiddleLeft);
    }
    void StoryGuideTrail(float w,float h){
        if(!StoryGuidePinned||AtStoryStop(storyPin)||w<560||h<380)return;
        V goal=StoryStreetGoal(storyPin),delta=goal-Target;
        float distance=delta.magnitude,scale=HudScale;
        var q=cam.WorldToScreenPoint(Ground(goal,2.1f));
        V p=new(q.x/scale,h-q.y/scale);
        var safe=new Rect(w*.20f,116,w*.60f,h-254);
        if(q.z>0&&safe.Contains(p))StorySeal(p,17);
        else{
            if(distance<.1f)return;
            V f=F(bearing),d=new(V.Dot(delta,Right(f)),-V.Dot(delta,f));
            p=safe.center+d*Min((safe.width*.5f)/Max(.001f,Abs(d.x)),(safe.height*.5f)/Max(.001f,Abs(d.y)));
            float angle=Atan2(d.x,-d.y)*Rad2Deg;
            Icon(arrow,p,23,dark,angle);Icon(arrow,p,16,storyInk,angle);
        }
        if(distance>5)Type(new(p.x-42,p.y-31,84,20),$"{RoundToInt(distance)} m",12,paper,true,TextAnchor.MiddleCenter);
    }
}
