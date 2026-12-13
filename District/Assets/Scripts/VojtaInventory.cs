using UnityEngine;

public partial class District {
    // A personal copy of the fictional SVIT light prop. The arcade owns all
    // target input, scoring and effects; this one is just part of the costume.
    Transform carriedSvit;
    const string SvitOut="SVIT v ruce · K pro terče",SvitAway="SVIT v pouzdře";
    bool SvitInHand=>carriedSvit&&carriedSvit.gameObject.activeSelf;
    bool SvitAvailable=>shiftOpen&&desk==DeskPage.Play&&!paused&&!atlasOpen
        &&(!atmosphere||!atmosphere.PanelOpen)&&!InOpening&&StoryGuideFree
        &&!driving&&clock-doorStart>.48f&&!below&&!Inside&&!InLandmarkRoom&&PrintDepth(foot)<0;

    void PrepareCarriedSvit(){
        // Standard equipment on both new and restored shifts. Never persist an
        // animation state, and never require a new version of a save slot.
        if(!carriedSvit){
            carriedSvit=MakeSvitLight(hero.arm[1]);
            carriedSvit.localPosition=new(.018f,-.35f,.067f);
            carriedSvit.localRotation=Quaternion.Euler(72,0,0);
            carriedSvit.localScale=Vector3.one*.86f;
        }
        carriedSvit.gameObject.SetActive(false);
    }

    void ToggleCarriedSvit(){
        if(!carriedSvit||!SvitAvailable)return;
        bool show=!SvitInHand;
        carriedSvit.gameObject.SetActive(show);
        if(testing)return;
        UiSound("ui.tick");
        if(warned<=clock||warning==SvitOut||warning==SvitAway)Warn(show?SvitOut:SvitAway);
    }

    // Run after the district frame, including early exits to menus and story.
    // Ending an interaction must never draw the prop again automatically.
    void ReconcileCarriedSvit(){
        if(!SvitInHand||SvitAvailable)return;
        carriedSvit.gameObject.SetActive(false);
        if(warning==SvitOut)warned=clock;
    }
}
