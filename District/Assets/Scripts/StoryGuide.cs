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
    // a start is possible, and all six starts can be visited out of order.
    V StoryAnchor(int stop)=>stop switch{1 when storyJourney=>odvozMuster,2=>rallyEntry,3=>archiveEntry,4=>ServiceEntry,5=>kilnEntry,_=>counter};
    string StoryPlace(int stop)=>stop==1&&storyJourney?"Parkoviště u Ranní":storyStops[stop].Place;
    string StoryApproach(int stop)=>stop==1&&storyJourney?"K východnímu vjezdu na parkoviště.":storyStops[stop].Approach;
    static V StoryDoor=>new(-7.7f,39.85f);
    V StoryStreetGoal(int stop)=>(stop==0||stop==1&&!storyJourney)&&!Inside?StoryDoor:StoryAnchor(stop);
    bool AtStoryStop(int stop)=>stop switch{
        1=>AtOdvozStart,2=>RallyCanStart,3=>ArchiveCanStart,4=>ServiceCanStart,5=>KilnCanStart,_=>AtCounter
    };

    bool StoryGuideFree=>job==Job.None&&!ranni.Active&&!odvoz.Active&&!RallyActive&&!ArchiveActive&&!ServiceActive&&!KilnActive&&!StoryTalking
        &&!PassActive&&!gallery.active&&!TowerElevated&&!DepartmentRaised&&towerCard==0;
    bool StoryGuideVisible=>StoryGuideFree&&desk==DeskPage.Play&&!paused&&!hideHud&&!below&&(!atmosphere||!atmosphere.PanelOpen);
    bool StoryGuideLayout(float w,float h)=>StoryGuideVisible&&w>=760&&h>=440;
    bool StoryGuidePinned=>DisplayedStoryPin>=0&&StoryGuideVisible;
    int NextStoryStop()=>Max(0,FirstUnplayedStory()); // Finished chapters remain replayable.
    void RefreshStoryGuide(){
        RecordStoryProgress();
        // A lasting interruption, unlike briefly pausing/map closing.
        if(!StoryGuideFree)storyPin=-1;
    }
    void PrepareStoryGuide(){
        RefreshStoryGuide();
        storyStop=DisplayedStoryPin>=0?DisplayedStoryPin:NextStoryStop();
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
        if(DisplayedStoryPin==storyStop){
            storyPin=-1;storyLeadHidden=true;
        }else{
            storyPin=storyStop;storyLeadHidden=false;
        }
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

    // Borrow room for the story panel without changing the aspect of the
    // loaded atlas. Its full extent can be much wider than the first sheet.
    static Rect StoryGuideMapRect(float w,Rect plain,float sidebar){
        if(sidebar<=0)return plain;
        float width=Min(plain.width,Max(1,w-sidebar-104));
        float height=plain.height*width/plain.width;
        return new Rect(Min((w-width)*.5f,w-width-sidebar-53),plain.center.y-height*.5f,width,height);
    }
    static Rect StoryGuidePanelRect(Rect map,float w,float h,float sidebar){
        // The narrow version still needs space for its text and key hints
        // even when a wide survey is fitted into a nearly square window.
        float height=Max(262,map.height);
        float x=map.xMax+Min(57,w-map.xMax-sidebar-26);
        return new Rect(x,Clamp(map.center.y-height*.5f,54,h-height-42),sidebar,height);
    }
    void StorySeal(V p,float size){
        Icon(disc,p,size+4,dark);
        Icon(disc,p,size,storyInk);
        Icon(disc,p,size-5,dark);
        Icon(disc,p,size*.30f,storyInk);
    }
    void StoryGuideCard(Rect box){
        var s=storyStops[storyStop];
        float x=box.x,y=box.y,w=box.width;
        bool pinned=DisplayedStoryPin==storyStop,seen=(storySeen&(1<<storyStop))!=0;
        bool list=box.height>=500;
        if(list){
            Display(new(x,y-8,w,61),"Stopy příběhu",41,chalk);
            float step=Min(49,(box.height-270)/storyStops.Length);
            float first=y+73;
            Fill(new(x+12,first,2,step*(storyStops.Length-1)),Ink(0x9caeaa,150));
            for(int i=0;i<storyStops.Length;i++){
                float top=first+i*step;
                bool selected=i==storyStop;
                Station(new(x+13,top),selected,(storySeen&(1<<i))!=0);
                if(selected)Fill(new(x+25,top-1,10,2),deskBrass);
                Caption(new(x+42,top-21,w-43,42),storyStops[i].Name,selected?23:19,selected?deskBrass:chalk,selected,TextAnchor.MiddleLeft);
                if(i==DisplayedStoryPin)Ledger(new(x+w-56,top-13,56,26),"CÍL",13,deskBrass,TextAnchor.MiddleRight);
            }
            y=first+storyStops.Length*step+4;
        }else{
            Ledger(new(x,y,w,24),"STOPY PŘÍBĚHU  "+(storyStop+1)+" / "+storyStops.Length,14,deskBrass);
            Wordmark(new(x,y+21,w,49),s.Name,25,chalk);
            y+=70;
        }
        Ledger(new(x,y,w,24),pinned?(storyPin<0?"DALŠÍ STOPA":"OZNAČENO"):seen?"PŘEHRÁNO":storyStop==NextStoryStop()?"DOPORUČENÁ STOPA":"VOLITELNÁ STOPA",14,deskBrass);
        Caption(new(x,y+29,w,26),StoryPlace(storyStop),16,chalk,true,TextAnchor.MiddleLeft);
        Caption(new(x,y+56,w,24),StoryApproach(storyStop),15,smoke,false,TextAnchor.MiddleLeft);
        Caption(new(x,y+88,w,24),"Na místě stiskni",15,smoke,false,TextAnchor.MiddleLeft);
        DispatchKey(new(x+127,y+88,27,24),s.Key,deskBrass);

        float action=box.yMax-26;
        Caption(new(x,action-41,w,31),"↑  /  ↓     Vybrat stopu",15,chalk,false,TextAnchor.MiddleLeft);
        KeyHint(x,action,"Enter",pinned?"Odebrat značku":"Označit na plánu",w-70);
    }
    void StoryGuideTrail(float w,float h){
        if(!StoryGuidePinned||AtStoryStop(DisplayedStoryPin)||w<560||h<380)return;
        // The map still marks the parking entrance. Only the on-foot
        // trail leads out through the real café door before pointing there.
        V goal=storyJourney&&Inside&&DisplayedStoryPin==1?StoryDoor:StoryStreetGoal(DisplayedStoryPin);
        V delta=goal-Target;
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
