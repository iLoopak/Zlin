using UnityEngine;
using static UnityEngine.Mathf;
using Zlin.Dispatch;
using Zlin.Story;
using V=UnityEngine.Vector2;

public partial class District {
    static readonly V odvozMuster=new(-6f,22.4f);
    bool storyJourney,storyLeadHidden;
    byte storyMemory;
    StoryTrail storyTrail;
    int storyHandoff=-1,storyPreviousLead=-1;
    float storyHandoffUntil;

    int FirstUnplayedStory(){
        for(int i=0;i<storyStops.Length;i++)if((storySeen&(1<<i))==0)return i;
        return -1;
    }
    int DisplayedStoryPin=>storyPin>=0?storyPin:storyJourney&&!storyLeadHidden?FirstUnplayedStory():-1;
    bool AtOdvozMuster=>StoryGuideFree&&!atlasOpen&&!paused&&!driving&&!below&&!Inside&&D(foot,odvozMuster)<2.06f;
    bool AtOdvozStart=>storyJourney?AtOdvozMuster:AtCounter;
    bool? StoryEnvelope=>ranni.Completed?ranni.TookEnvelope:(storyMemory&1)==0?null:(storyMemory&2)!=0;

    void BeginStoryJourney(){
        storyJourney=true;
        storyTrail=StoryTrail.Pack(true,false,false,0,0,0,0);
        storyPreviousLead=0;storyLeadHidden=false;
        // First authored conversation happens in the actual room. The
        // following objectives always run through the normal foot/car sim.
        foot=counter;velocity=walkMotion=V.zero;facing=180;SnapView();
        StartRanni(true);
    }

    void ResumeStoryJourney(in ShiftCheckpoint cp){
        storyMemory=cp.memory;
        storyTrail=cp.trail;storyJourney=storyTrail.Journey;
        storyPin=-1;storyLeadHidden=false;storyHandoff=-1;
        ranni.RestoreCheckpoint(cp.RanniDone,cp.Envelope,cp.Recipe,cp.Board);
        odvoz.RestoreCheckpoint(storyTrail.OdvozDone,storyTrail.Programme);
        rally.RestoreChoice((Barumka.Answer)storyTrail.Barumka);
        archive.RestoreChoice((Mycka.Recipient)storyTrail.Mycka);
        nocni.RestoreChoice((Nocni.Receipt)storyTrail.Nocni);
        kiln.RestoreChoice((Kotelna.Cargo)storyTrail.Kotelna);
        storySeen=storyTrail.Seen(cp.RanniDone);
        storyPreviousLead=FirstUnplayedStory(); // no fresh completion toast on load
    }

    void RecordStoryProgress(){
        if(ranni.Completed)storyMemory=(byte)(1+(ranni.TookEnvelope==true?2:0)+(ranni.ReadRecipe?4:0)+(ranni.ReadBoard?8:0));
        bool odvozDone=!odvoz.Active&&odvoz.Settled;
        storyTrail=StoryTrail.Pack(storyJourney,odvozDone||storyTrail.OdvozDone,
            odvozDone?odvoz.SawProgramme:storyTrail.Programme,(int)rally.LastReply,
            (int)archive.LastRecipient,(int)nocni.LastHandover,(int)kiln.LastLoad);
        storySeen|=storyTrail.Seen((storyMemory&1)!=0);

        int next=FirstUnplayedStory();
        if(storyJourney&&storyPreviousLead>=0&&next!=storyPreviousLead){
            if(storyPin==storyPreviousLead)storyPin=-1;
            storyHandoff=next;
            storyHandoffUntil=clock+7.5f;
            storyLeadHidden=false;
        }
        storyPreviousLead=next;
    }

    void StoryHandoffHud(float w,float h){
        if(!storyJourney||!StoryGuideVisible||atlasOpen||legend||storyHandoff<0||clock>=storyHandoffUntil)return;
        var s=storyStops[storyHandoff];
        float width=Min(440,w-52),x=(w-width)*.5f,y=109;
        DispatchCard(new(x,y,width,78),deskBrass);
        Ledger(new(x+14,y+8,width-29,23),"MĚSTO JE TVOJE   /   DALŠÍ STOPA",13,deskBrass);
        Caption(new(x+14,y+29,width-28,27),s.Name+" · "+StoryPlace(storyHandoff),18,chalk,true,TextAnchor.MiddleLeft);
        Caption(new(x+14,y+53,width-28,20),"M   Plán     ·     Začni kdykoli přímo na místě",13,smoke,false,TextAnchor.MiddleLeft);
    }
}
