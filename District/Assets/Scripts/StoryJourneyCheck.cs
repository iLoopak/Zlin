using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using Zlin.Dispatch;
using V=UnityEngine.Vector2;

public partial class District {
    bool journeyCheck;
    sealed class JourneyProof {
        public string saveFolder;
        public bool reloading;
        public int wait=8;
        public bool captured;
        public ShiftCheckpoint saved;
    }
    static JourneyProof journeyProof;
    void PrepareJourneyProof(){
        journeyProof??=new JourneyProof{saveFolder=Path.Combine(folder,"test-journey-"+Guid.NewGuid().ToString("N"))};
        shiftStore=new ShiftStore(journeyProof.saveFolder);
    }
    void JourneyFrames(){
        if(!journeyProof.reloading){MissionFrames();return;}
        if(desk==DeskPage.Loading||journeyProof.wait-->0)return;
        var proof=journeyProof;
        if(proof.captured){
            Debug.Log(failures==0?"ROUTE PASS – story journey and Continue":$"JOURNEY FAIL {failures} checks");
            journeyProof=null;Application.Quit(failures==0?0:2);return;
        }
        Expect(!shiftOpen&&desk==DeskPage.Title&&LatestShift()==0,"saved campaign available at a real clean title");
        DeskChoose(DeskKey.Continue);
        Expect(shiftOpen&&desk==DeskPage.Play&&!InOpening&&!StoryTalking&&!ranni.Active&&!odvoz.Active,
            "Continue restores free roam, not the teaser or an unfinished conversation");
        Expect((foot-new V(proof.saved.x,proof.saved.z)).sqrMagnitude<.0001f,"stored position after scene reload");
        Expect(storyJourney&&storyTrail.OdvozDone&&storyTrail.Programme&&ranni.TookEnvelope==false&&DisplayedStoryPin==2,
            "Ranní choice, Odvoz programme and next live Barumka marker survive reload");
        Expect(!SoundFromOpening(),"no retained cinematic sound after scene transition");
        atlasOpen=true;PrepareStoryGuide();
        CaptureFrame(Path.Combine(folder,"j09-continue-barumka.png"));
        proof.captured=true;proof.wait=4;
    }
    bool SoundFromOpening()=>openingVoice!=null&&openingVoice.s.clip&&openingVoice.s.isPlaying;
    void FinishJourney(){
        if(failures!=0||shiftStore.Read(0).state!=SlotStatus.Ready){
            Debug.LogError($"JOURNEY FAIL {failures} checks");Application.Quit(2);return;
        }
        journeyProof.saved=shiftStore.Read(0).checkpoint;
        journeyProof.reloading=true;journeyProof.wait=12;
        ReloadShift(new Launch{title=true});
        if(desk!=DeskPage.Loading){Debug.LogError("JOURNEY could not reload clean title");Application.Quit(2);}
    }
    IEnumerable<Controls> StoryJourneyScript(){
        const float w=1313,h=760;
        Expect(desk==DeskPage.Boot&&!InOpening,"boot waits for title action");
        DeskBack();
        DeskChoose(DeskKey.Free);
        Expect(shiftOpen&&!InOpening&&!ranni.Active&&!storyJourney&&!StoryGuidePinned,"explicit Volná jízda never starts an intro");
        SetDesk(DeskPage.Title);shiftOpen=false;
        DeskChoose(DeskKey.New);
        Expect(storyJourney&&InOpening&&ranni.Active&&AtCounter,"Nová hra starts camera and story in the actual café");
        if(!InOpening||!ranni.Talking)yield break;
        string first=ranni.Current.text;
        V at=foot;float start=clock;
        foreach(var c in Idle(.74f))yield return c;
        Snap("j01-svit-at-dawn");yield return default;
        PauseShift();float held=dawnTime;OpeningStep();
        Expect(dawnTime==held&&desk==DeskPage.Pause&&!SoundFromOpening(),"pause holds the cinematic and its own cue");
        ResumeShift();
        foreach(var c in Idle(2.07f))yield return c;
        Snap("j02-unpaid-receipt");yield return default;
        for(int i=0;i<750&&InOpening;i++)yield return new Controls{use=true,axes=V.right};
        Expect(!InOpening&&!SoundFromOpening()&&!receipt.gameObject.activeSelf&&foot==at&&clock==start&&
            ranni.Talking&&ranni.Current.text==first,"natural handoff restores input and sound without swallowing a story page");

        // Start another title session in this proof only; no gameplay warp
        // after either mission starts and no existing player slot is opened.
        EndOpening(true);
        SetDesk(DeskPage.Title);shiftOpen=false;
        DeskChoose(DeskKey.New);
        Expect(InOpening,"another explicit New has its own cinematic");
        interact=true;
        Expect(OpeningCommand(true,false)&&!InOpening&&!interact&&!SoundFromOpening()&&ranni.Current.text==first&&
            !ranni.Completed&&storySeen==0&&LatestShift()==-1,"skip changes no completion or file and never advances dialogue");
        Snap("j03-first-playable-beat");yield return default;
        foreach(var c in RanniWorkScript())yield return c;
        RefreshStoryGuide();
        Expect(!ranni.Active&&storyJourney&&DisplayedStoryPin==1&&storyHandoff==1&&StoryGuideVisible&&AtCounter,
            "finish Ranní: immediately explore, with Odvoz as automatic next lead");
        Expect(!StartOdvoz()&&!odvoz.Active&&StoryAnchor(1)==odvozMuster,
            "G at the old counter cannot start the campaign's night chapter");
        Expect(RanniExtra()&&!InOpening,"explicit replay does not rerun New Game cinematic");
        EndOpening(true);RefreshStoryGuide();
        Expect(StoryEnvelope==false&&DisplayedStoryPin==1,"aborting replay preserves the finished decision and next lead");
        atlasOpen=true;PrepareStoryGuide();
        Expect(storyStop==1&&StoryStreetGoal(1)==odvozMuster,"map names and marks the actual outside start");
        Snap("j04-plan-odvoz");yield return default;
        Expect(ApplyStoryGuideKey(false,false,true,w,h)&&!atlasOpen&&!StoryGuidePinned,"automatic guidance can be dismissed");
        atlasOpen=true;PrepareStoryGuide();
        Expect(ApplyStoryGuideKey(false,false,true,w,h)&&!atlasOpen&&DisplayedStoryPin==1,"player can mark the same stop again");
        foreach(var c in WalkPath(false,new V(-7.7f,44),new V(-7.7f,36),new V(-.5f,36),
            new V(-.5f,22.4f),odvozMuster))yield return c;
        Expect(AtOdvozStart&&!odvoz.Active&&StoryGuidePinned,"walking onto the marker never starts the chapter");
        Snap("j05-odvoz-on-site");yield return default;
        int fleet=rides.Count;var previous=ride;
        atlasOpen=true;
        Expect(!StartOdvoz(),"open plan does not allow starting the story below it");
        DismissCityPlan();
        Expect(StartOdvoz()&&odvoz.Active&&odvoz.Current.speaker.Contains("TELEFON"),
            "G there starts the actual Odvoz phone dialogue, not a placeholder");
        if(!odvoz.Active)yield break;
        foreach(var c in DriveNightScript(fleet,previous,true))yield return c;
        RefreshStoryGuide();
        Expect(!odvoz.Active&&storyTrail.OdvozDone&&storyTrail.Programme&&DisplayedStoryPin==2,
            "three accepted fares lead to real Barumka on Náměstí Míru");
        if(SaveRestriction()!=null)
            foreach(var c in WalkPath(false,new V(253,91.4f),new V(242,94)))yield return c;
        PauseShift();DeskChoose(DeskKey.Save);DeskChoose(DeskKey.Slot1);
        Expect(shiftStore.Read(0).state==SlotStatus.Ready&&shiftStore.Read(1).state==SlotStatus.Empty,
            "save works outside the story and does not touch the second slot");
        ResumeShift();
        atlasOpen=true;PrepareStoryGuide();
        Snap("j08-namesti-on-plan");yield return default;
        DismissCityPlan();
    }
}
