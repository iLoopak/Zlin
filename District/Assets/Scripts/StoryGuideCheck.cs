using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    static bool StoryGuideCheck=>System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-storyGuideCheck")>=0;

    IEnumerable<Controls> StoryGuideScript(){
        const float w=1313,h=760; // logical 1440 × 833 at the gameplay HUD scale
        void Open(){atlasOpen=true;PrepareStoryGuide();}
        bool Key(bool up=false,bool down=false,bool enter=false)=>ApplyStoryGuideKey(up,down,enter,w,h);

        V home=foot;float firstClock=clock,firstOrbit=desiredOrbit;
        int cars=rides.Count,
            landmarks=stamps.Count;
        Expect(!Key(enter:true)&&!StoryGuidePinned,"guide never takes an action key outside the open free-roam atlas");
        Open();
        Expect(StoryGuideVisible&&storyStop==0&&storyPin<0&&StoryStreetGoal(0)==StoryDoor,
            "fresh atlas recommends Ranní and can point to its actual entrance without an automatic pin");
        Snap("g00-stopy-v-planu");yield return default;

        foreach(var size in new[]{new V(1342,760),new V(1313,760),new V(1760,780),
                new V(1250,938),new V(790,1150),new V(760,440)}){
            var view=CityAtlasView(size.x,size.y,true,false);
            var map=view.area;
            var panel=StoryGuidePanelRect(map,size.x,size.y,view.sidebar);
            V westSouth=view.At(new V(-135,-180));
            V eastNorth=view.At(new V((PlanWidth-270)*.5f,(PlanHeight-360)*.5f));
            V centre=view.At(V.zero);
            V east=view.At(new V(200,0)),north=view.At(new V(0,200));
            Expect(view.sidebar>0&&map.x>=20&&map.y>=54&&map.yMax+35<=size.y&&
                panel.x>=map.xMax+26&&panel.xMax<=size.x-26+.01f&&panel.y>=54&&
                panel.yMax<=size.y-42+.01f&&panel.height>=262,
                $"actual atlas extent, heading, bottom credit and story panel fit {size.x} by {size.y}");
            Expect(D(westSouth,new V(map.xMin,map.yMax))<.03f&&D(eastNorth,new V(map.xMax,map.yMin))<.03f&&
                Abs(east.x-centre.x-(centre.y-north.y))<.01f&&north.y<centre.y,
                "complete atlas origin/extent and square metres hold at the actual UI scale");
            float width=Min(size.x-114,(size.y-148)*mapW/mapH),height=width*mapH/mapW;
            var original=new Rect((size.x-width)/2,(size.y-height)/2+6,width,height);
            float sidebar=Min(286,size.x*.33f);
            var revised=StoryGuideMapRect(size.x,original,sidebar);
            Expect(revised.x>=20&&revised.xMax+26+sidebar<=size.x-26&&revised.y>=48&&revised.y+214<size.y,
                $"atlas card and map fit {size.x} by {size.y} without overlap");
            if(size.x>=1250)Expect(Abs(revised.width-original.width)<.01f&&Abs(revised.x-original.x)<.01f,
                "same full map size and placement at laptop aspect");
        }

        // Open and move focus without a gameplay action or provisional pin.
        Expect(Key(up:true)&&storyStop==storyStops.Length-1&&storyPin<0&&StoryAnchor(storyStop)==kilnEntry,"previous wraps to the real Kotelna start");
        Expect(Key(down:true)&&storyStop==0,"next wraps to Ranní from Kotelna");
        for(int i=1;i<storyStops.Length;i++)
            Expect(Key(down:true)&&storyStop==i&&storyPin<0,"arrow only previews "+storyStops[i].Name);
        Expect(Key(up:true,down:true)&&storyStop==storyStops.Length-1&&storyPin<0,"opposing arrow inputs cannot select or mark");
        Expect(foot==home&&clock>firstClock&&desiredOrbit==firstOrbit&&job==Job.None&&!StoryTalking,
            "preview does not move Vojta or the camera, start a chapter, or stop live time");
        Expect(Key(up:true)&&Key(up:true)&&Key(up:true)&&storyStop==2&&Key(enter:true)&&!atlasOpen&&storyPin==2&&!RallyActive,
            "mark Barumka and close the map without starting it");
        Snap("g10-oznacena-stopa");yield return default;
        Open();Key(down:true);
        Expect(DismissCityPlan()&&!atlasOpen&&storyPin==2&&!Key(enter:true),
            "Esc dismissal leaves the previous pin and gives normal input focus back");
        Open();
        Expect(storyStop==2&&Key(enter:true)&&storyPin<0&&!atlasOpen,"same action explicitly clears a selected pin");
        Expect(!Key(down:true)&&!Key(enter:true),"movement and action keys returned to normal after close");

        Open();
        hideHud=true;
        Expect(!Key(down:true)&&!Key(enter:true)&&storyPin<0,"hidden HUD cannot steal keyboard focus");
        hideHud=false;
        Expect(Key(enter:true)&&storyPin==0,"can pick the first recommendation");
        foreach(var c in WalkPath(false,new V(-7.7f,38),new V(-7.7f,43.6f),new V(-12.6f,44.1f),counter))yield return c;
        Expect(AtCounter&&AtStoryStop(0)&&StoryStreetGoal(0)==counter,"walk from the common spawn through the actual door to the counter");
        Open();
        interact=true;
        Expect(Key(enter:true)&&!interact&&job==Job.None&&!ranni.Active,"atlas Enter at the counter does not start parcel or story work");
        Open();Key(enter:true);
        Expect(RanniExtra()&&ranni.Active&&!StoryGuidePinned,"normal F branch still starts the story and hides the pin");
        RefreshStoryGuide();
        Expect(storyPin<0&&!Key(enter:true),"mission owns prompt focus and clears pending route");
        EndOpening(true);

        ranni.RestoreCheckpoint(true,true,false,false);
        Open();
        Expect(storyStop==1&&StoryAnchor(1)==counter&&!StoryGuidePinned,"existing completed Ranní checkpoint recommends Odvoz at the same counter");
        Snap("g20-navazujici-odvoz");yield return default;
        Key(enter:true);
        Expect(StartOdvoz(),"normal G branch still works after atlas and starts its own scene");
        RefreshStoryGuide();
        Expect(storyPin<0&&!StoryGuideVisible,"Odvoz owns focus while running");
        EndNight(null);

        for(int i=2;i<storyStops.Length;i++){
            // Use each already-authored arrival point; long city edges are
            // tested by the route suite, not by jumping the live player.
            foot=StoryAnchor(i);SnapView();
            Expect(CheckpointReachable(foot)&&AtStoryStop(i),"guide marker uses the actual reachable start for "+storyStops[i].Name);
            Open();
            for(int j=0;storyStop!=i&&j<storyStops.Length;j++)Key(down:true);
            Expect(storyStop==i&&Key(enter:true)&&foot==StoryAnchor(i)&&storyPin==i,"pin never changes the arrival pose");
            bool started=i==2?StartRally():i==3?StartArchive():i==4?StartService():StartKiln();
            Expect(started,"native chapter start still works for "+storyStops[i].Name);
            RefreshStoryGuide();
            Expect(!StoryGuideVisible&&storyPin<0&&!Key(down:true)&&!Key(enter:true),"chapter hides card, clears guidance and retains input");
            if(i==2)LeaveRally(false);else if(i==3)LeaveArchive(false);else if(i==4)LeaveService(false);else LeaveKiln(false);
        }

        Open();Key(enter:true);
        Expect(StoryGuidePinned,"return to a map-ready free roam");
        PauseShift();
        Expect(!StoryGuidePinned&&!Key(enter:true),"pause keeps its normal menu focus");
        ResumeShift();
        Expect(StoryGuidePinned,"resume keeps an intentional free-roam pin");
        Open();gallery.active=true;RefreshStoryGuide();
        Expect(!StoryGuidePinned&&storyPin<0&&!Key(down:true)&&!Key(enter:true),"gallery layers own their UI and remove guidance");
        gallery.active=false;
        Open();Key(enter:true);Open();
        circuit=circuits.Find(c=>c.id=="six");RefreshStoryGuide();
        Expect(PassActive&&storyPin<0&&!Key(enter:true),"an active passport circuit keeps its own route and focus");
        circuit=null;
        storySeen=(1<<storyStops.Length)-1;atlasOpen=false;PrepareStoryGuide();
        Expect(storyStop==0&&job==Job.None&&stamps.Count==landmarks&&rides.Count==cars,
            "all-played atlas is still replayable and shared registries are untouched");
    }
}
