using System;
using System.IO;
using UnityEngine;
using Zlin.Dispatch;
using V=UnityEngine.Vector2;

public partial class District {
    bool shellCheck;
    sealed class ShellProof {
        public int stage,wait=10,n;
        public string saveFolder;
        public V savedAt;
        public float heading,speed;
    }
    static ShellProof shellProof;
    void ConfigureShellCheck(string[] args){
        shellCheck=Array.IndexOf(args,"-shellCheck")>=0;
    }
    void PrepareShellProof(){
        shellProof??=new ShellProof{saveFolder=Path.Combine(folder,"test-slots-"+Guid.NewGuid().ToString("N"))};
        shiftStore=new ShiftStore(shellProof.saveFolder);
    }
    // Drives the same action and focus paths as the keyboard/mouse handling.
    // Includes one real scene reload. No PlayerPrefs writes or real saves.
    void CheckShell(){
        var proof=shellProof;
        if(proof.wait-->0)return;
        proof.wait=8;
        void Need(bool ok,string s){
            if(!ok)throw new InvalidOperationException(s);
            proof.n++;
        }
        void Frame(string name)=>CaptureFrame(Path.Combine(folder,name+".png"));
        try{
            switch(proof.stage++){
                case 0:
                    Need(desk==DeskPage.Boot&&!shiftOpen,"cold start waits for input");
                    Need(LatestShift()==-1,"test slots are empty");
                    Frame("00-press-any-key");break;
                case 1:
                    DeskBack();
                    Need(desk==DeskPage.Title,"boot goes to main menu");
                    GetDispatchFonts();
                    Need(dispatchWordmark&&Array.TrueForAll("BÍLÝ KŮŇ ČĚŘŠŽ".ToCharArray(),
                        c=>c==' '||dispatchWordmark.HasCharacter(c)),"unbounded title embeds Czech glyphs");
                    Need(deskRows[deskIndex].key==DeskKey.New,"disabled Continue not focused");
                    MoveDeskFocus(-1);Need(deskRows[deskIndex].key==DeskKey.Quit,"focus loops past disabled Continue");
                    MoveDeskFocus(1);Need(deskRows[deskIndex].key==DeskKey.New,"focus loops back");
                    Frame("01-main-menu");break;
                case 2:
                    DeskChoose(DeskKey.Settings);
                    Need(desk==DeskPage.Settings&&!shiftOpen,"title settings open");
                    var gain=bus[0];SetOption(DeskKey.Master,-1);
                    Need(bus[0]<gain,"audio slider changes actual master bus");
                    SetOption(DeskKey.Shake,1);Need(reduceShake,"camera-shake setting toggles");
                    Need(ShiftStore.SafeGain(float.NaN,.9f)==.9f&&ShiftStore.SafeSwitch(18,-1)==-1,"invalid preferences sanitized");
                    Frame("02-settings");break;
                case 3:
                    DeskChoose(DeskKey.Controls);Need(desk==DeskPage.Controls,"controls page");
                    DeskBack();Need(desk==DeskPage.Settings&&deskRows[deskIndex].key==DeskKey.Controls,"back restores focus");
                    DeskBack();Need(desk==DeskPage.Title&&deskRows[deskIndex].key==DeskKey.Settings,"back from settings");
                    DeskChoose(DeskKey.Free);Need(desk==DeskPage.Play&&shiftOpen&&!paused&&!InOpening&&!ranni.Active,"quick free roam enters normal HUD");
                    Need(carriedSvit&&!SvitInHand&&SvitAvailable,"free roam equips the holstered sidearm");
                    ToggleCarriedSvit();
                    Need(SvitInHand&&!gallery.active,"draw without starting the gallery");
                    Need(carriedSvit.name=="Pistole / herní rekvizita","carry model is independent from the gallery");
                    PoseCarriedSvit(hero,0,0);
                    Frame("03a-pistole-v-ruce");
                    break;
                case 4:
                    ToggleCarriedSvit();
                    Need(!SvitInHand&&!gallery.active,"second press holsters");
                    Frame("03-gameplay");
                    ToggleCarriedSvit();
                    proof.speed=Time.timeScale;PauseShift();
                    ReconcileCarriedSvit();ToggleCarriedSvit();
                    Need(!SvitInHand&&!SvitAvailable,"pause stows and blocks the sidearm");
                    Need(paused&&Time.timeScale==0&&desk==DeskPage.Pause,"pause freezes runtime");
                    float t=clock;DeskIdle(.045f);Need(t==clock,"pause holds simulation clock");
                    ResumeShift();
                    Need(!paused&&desk==DeskPage.Play&&Time.timeScale==proof.speed,"resume restores clock");
                    Need(!SvitInHand,"resume never redraws");
                    ToggleCarriedSvit();driving=true;
                    ReconcileCarriedSvit();ToggleCarriedSvit();
                    Need(!SvitInHand&&!SvitAvailable,"vehicle stows and blocks the sidearm");
                    PauseShift();Need(!deskRows.Find(r=>r.key==DeskKey.Save).enabled,"no in-car save");
                    ResumeShift();driving=false;ToggleCarriedSvit();ranni.Start();
                    ReconcileCarriedSvit();ToggleCarriedSvit();
                    Need(!SvitInHand&&!SvitAvailable,"story stows and blocks the sidearm");
                    PauseShift();
                    Need(!deskRows.Find(r=>r.key==DeskKey.Save).enabled,"no active mission save");
                    ResumeShift();ranni.RestoreCheckpoint(true,false,true,true);
                    PauseShift();Need(SaveRestriction()==null,"outdoor free roam save");
                    Frame("04-pause");break;
                case 5:
                    proof.savedAt=foot;proof.heading=facing;
                    DeskChoose(DeskKey.Save);Need(desk==DeskPage.Save,"save slots available");
                    DeskChoose(DeskKey.Slot1);Need(desk==DeskPage.Pause,"write feedback");
                    var saved=shiftStore.Read(0);
                    Need(saved.state==SlotStatus.Ready&&saved.checkpoint.RanniDone&&!saved.checkpoint.Envelope.Value,
                        "save retains finished story choice");
                    Need(LatestShift()==0,"most recent valid slot");
                    DeskChoose(DeskKey.Save);DeskChoose(DeskKey.Slot1);
                    Need(desk==DeskPage.Confirm&&deskRows[deskIndex].key==DeskKey.Back,"overwrites require explicit choice");
                    DeskBack();Need(shiftStore.Read(0).revision==saved.revision,"cancel leaves primary unchanged");
                    var before=File.ReadAllBytes(Path.Combine(proof.saveFolder,"smena-1.zls"));
                    DeskChoose(DeskKey.Slot1);DeskChoose(DeskKey.Yes);
                    Need(desk==DeskPage.Pause&&shiftStore.Read(0).state==SlotStatus.Ready,"confirmed overwrite succeeds");
                    var backups=Directory.GetFiles(proof.saveFolder,"smena-1.zls.*.bak");
                    Need(backups.Length==1&&Convert.ToBase64String(File.ReadAllBytes(backups[0]))==Convert.ToBase64String(before),
                        "confirmed overwrite preserves the original");
                    Directory.CreateDirectory(proof.saveFolder);
                    File.WriteAllBytes(Path.Combine(proof.saveFolder,"smena-2.zls"),new byte[]{1,2,3});
                    File.WriteAllBytes(Path.Combine(proof.saveFolder,"smena-3.zls"),new byte[]{0x5a,0x4c,0x53,0x31,0x71,0});
                    DeskChoose(DeskKey.Load);
                    Need(desk==DeskPage.Load&&deskRows[deskIndex].key==DeskKey.Slot1,"load selects valid slot");
                    Need(!deskRows[1].enabled&&slots[1].state==SlotStatus.Broken,"broken slot appears but cannot load");
                    Need(!deskRows[2].enabled&&slots[2].state==SlotStatus.Newer,"incompatible slot appears but cannot load");
                    Frame("05-load-slots");break;
                case 6:
                    DeskChoose(DeskKey.Slot1);
                    Need(desk==DeskPage.Confirm&&deskRows[deskIndex].key==DeskKey.Back,"reload request defaults to safe action");
                    ranni.RestoreCheckpoint(false,null,false,false);foot+=new V(2,0);
                    DeskChoose(DeskKey.Yes);proof.wait=180;
                    Need(launch is {load:true}&&desk==DeskPage.Loading,"load requested in fresh scene");
                    break;
                case 7:
                    Need(desk==DeskPage.Play&&shiftOpen&&!paused,"loaded scene enters play");
                    Need(carriedSvit&&!SvitInHand&&SvitAvailable,"load restores default equipment holstered");
                    Need((foot-proof.savedAt).sqrMagnitude<.0001f&&Mathf.Abs(facing-proof.heading)<.001f,"saved pose restored");
                    Need(ranni.Completed&&ranni.TookEnvelope==false&&ranni.ReadRecipe&&ranni.ReadBoard&&!ranni.Active,"only completed story flags restored");
                    Need(Time.timeScale==proof.speed,"no pause leaked across reload");
                    Need(File.ReadAllBytes(Path.Combine(proof.saveFolder,"smena-2.zls")).Length==3,"damaged entry still untouched");
                    Frame("06-loaded");
                    proof.wait=12;break;
                default:
                    Debug.Log($"SHELL PASS {proof.n} checks");Debug.Log("ROUTE PASS – dispatch shell");
                    shellProof=null;Application.Quit();break;
            }
        }catch(Exception e){
            Debug.LogError($"SHELL FAIL stage {proof.stage}: {e}");
            ResumeClock();Application.Quit(2);
        }
    }
}
