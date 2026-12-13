using UnityEngine;

public partial class District {
    // The carried sidearm is a fictional costume mesh. The separate arcade
    // owns its own projector, target input and scoring.
    Transform carriedSvit;
    const string SvitOut="Pistole v ruce",SvitAway="Pistole v pouzdře";
    bool SvitInHand=>carriedSvit&&carriedSvit.gameObject.activeSelf;
    bool SvitAvailable=>shiftOpen&&desk==DeskPage.Play&&!paused&&!atlasOpen
        &&(!atmosphere||!atmosphere.PanelOpen)&&!InOpening&&StoryGuideFree
        &&!driving&&clock-doorStart>.48f&&!below&&!Inside&&!InLandmarkRoom&&PrintDepth(foot)<0;

    void PrepareCarriedSvit(){
        // Standard equipment on both new and restored shifts. Never persist an
        // animation state, and never require a new version of a save slot.
        if(!carriedSvit){
            carriedSvit=MakeCarriedSidearm(hero.arm[1]);
            carriedSvit.localPosition=new(.067f,-.415f,.076f);
            carriedSvit.localRotation=Quaternion.Euler(72,0,0);
            carriedSvit.localScale=Vector3.one*.70f;
        }
        carriedSvit.gameObject.SetActive(false);
    }

    static Transform MakeCarriedSidearm(Transform parent){
        // A matte game silhouette only, inside the old carry envelope; no
        // mechanical model, luminous insert or shared arcade presentation.
        var b=new Forms();
        b.Box(0,.034f,.003f,.075f,.057f,.245f,0x44484c,0);
        b.Box(0,.001f,-.013f,.064f,.040f,.190f,0x24262a,0);
        b.Box(0,-.041f,-.062f,.061f,.091f,.059f,0x303136,0,0,0,.92f);
        b.Box(0,-.039f,.009f,.044f,.017f,.077f,0x2a2c30,0);
        b.Box(0,.063f,-.073f,.051f,.012f,.026f,0x303438,0);
        return b.Finish("Pistole / herní rekvizita",parent,false,false);
    }

    void ToggleCarriedSvit(){
        if(!carriedSvit||!SvitAvailable)return;
        bool show=!SvitInHand;
        carriedSvit.gameObject.SetActive(show);
        if(testing)return;
        UiSound("ui.tick");
        if(warned<=clock||warning==SvitOut||warning==SvitAway)Warn(show?SvitOut:SvitAway);
    }

    void PoseCarriedSvit(Figure f,float sway,float run){
        if(f!=hero||!SvitInHand||!SvitAvailable)return;
        // The small silhouette should read against the street, not swing through the
        // jeans. Keep some gait in the right arm; the rest of the pose is stock.
        f.sleeve[1].localRotation=Quaternion.Euler(14+5*run+sway*(5+3*run),-6,14+4*run);
        f.arm[1].localRotation=Quaternion.Euler(-43-13*run+3.5f*sway,0,-6);
    }

    // Run after the district frame, including early exits to menus and story.
    // Ending an interaction must never draw the prop again automatically.
    void ReconcileCarriedSvit(){
        if(!SvitInHand||SvitAvailable)return;
        carriedSvit.gameObject.SetActive(false);
        if(warning==SvitOut)warned=clock;
    }
}
