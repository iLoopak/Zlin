using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Zlin.Dispatch;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    enum DeskPage {Play,Boot,Title,Pause,Save,Load,Settings,Controls,Confirm,Loading}
    enum DeskKey {
        Unset,Continue,New,Resume,Save,Load,Settings,Controls,ToTitle,Quit,
        Retry,Abort,Back,Yes,Slot1,Slot2,Slot3,Master,Music,Effects,Ambience,Window,Shake,Free
    }
    readonly struct DeskRow {
        public readonly DeskKey key;
        public readonly string title,note;
        public readonly bool enabled;
        public DeskRow(DeskKey key,string title,string note,bool enabled){
            this.key=key;this.title=title;this.note=note;this.enabled=enabled;
        }
    }
    // A one-shot transfer into a clean scene, not persistent session state.
    sealed class Launch {
        public bool title,load;
        public ShiftCheckpoint checkpoint;
    }
    static Launch launch;
    DeskPage desk=DeskPage.Play,confirmFrom;
    DeskKey pendingChoice;
    int deskIndex,writeSlot=-1,windowChoice=-1;
    bool shiftOpen=true,reduceShake,holdsTime;
    float previousScale=1,deskClock,shiftStarted,streetClip;
    string deskMessage;
    ShiftSlot replaceSlot;
    ShiftStore shiftStore;
    readonly ShiftSlot[] slots=new ShiftSlot[ShiftStore.Slots];
    readonly List<DeskRow> deskRows=new(9);

    void PrepareDispatch(){
        if(testing&&!shellCheck&&!journeyCheck&&!devMapWarpCheck)return;
        if(!testing){
            ReadOptions();
            shiftStore=new ShiftStore(Path.Combine(Application.persistentDataPath,"Dispecink"));
        }else if(journeyCheck)PrepareJourneyProof();
        else if(shellCheck)PrepareShellProof();
        var entry=launch;launch=null;
        if(!testing&&entry==null&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-mycka")>=0&&CheckpointReachable(archiveEntry)){
            ArriveAtArchiveDemo();OpenShift(false,default);
        }else if(!testing&&entry==null&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-nocni")>=0&&CheckpointReachable(ServiceEntry)){
            foot=ServiceEntry;facing=185;SnapView();OpenShift(false,default);
        }else if(!testing&&entry==null&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-barumka")>=0&&CheckpointReachable(rallyEntry)){
            foot=rallyEntry;facing=70;SnapView();OpenShift(false,default);
        }else if(entry is { title:false }){
            OpenShift(entry.load, entry.checkpoint);
        }else{
            shiftOpen=false;
            streetClip=cam.farClipPlane;
            RefreshSlots();
            SetDesk(entry is {title:true}?DeskPage.Title:DeskPage.Boot);
            PreviewCamera();
        }
    }

    void ReadOptions(){
        for(int i=0;i<bus.Length;i++)
            bus[i]=ShiftStore.SafeGain(PlayerPrefs.GetFloat("zvuk."+i,busDefault[i]),busDefault[i]);
        windowChoice=ShiftStore.SafeSwitch(PlayerPrefs.GetInt("zlin.desk.window",-1),-1);
        reduceShake=ShiftStore.SafeSwitch(PlayerPrefs.GetInt("zlin.desk.still",0),0)==1;
        if(windowChoice>=0)ApplyWindow();
    }
    void ApplyWindow(){
        if(!testing&&!Application.isEditor)
            Screen.fullScreenMode=windowChoice==1?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed;
    }
    void SetOption(DeskKey key,int direction){
        int i=(int)key-(int)DeskKey.Master;
        try{
            if(i>=0&&i<bus.Length){
                bus[i]=Clamp01(Round((bus[i]+direction*.05f)*20)/20);
                if(!testing)PlayerPrefs.SetFloat("zvuk."+i,bus[i]);
            }else if(key==DeskKey.Window&&!Application.isEditor){
                windowChoice=(windowChoice>=0?windowChoice==1:Screen.fullScreen)?0:1;
                ApplyWindow();
                if(!testing)PlayerPrefs.SetInt("zlin.desk.window",windowChoice);
            }else if(key==DeskKey.Shake){
                reduceShake=!reduceShake;
                if(!testing)PlayerPrefs.SetInt("zlin.desk.still",reduceShake?1:0);
            }else return;
            if(!testing)PlayerPrefs.Save();
            deskMessage=null;
        }catch(PlayerPrefsException){
            deskMessage="Volba platí teď. Pro příště se ji nepodařilo uložit.";
        }
        UiSound("ui.tick");
    }
    void RefreshSlots(){
        if(shiftStore==null)return;
        for(int i=0;i<slots.Length;i++)slots[i]=shiftStore.Read(i);
    }
    int LatestShift(){
        int latest=-1;
        for(int i=0;i<slots.Length;i++)
            if(slots[i].state==SlotStatus.Ready&&(latest<0||slots[i].checkpoint.utc>slots[latest].checkpoint.utc))latest=i;
        return latest;
    }
    string SlotNote(ShiftSlot slot)=>slot.state switch{
        SlotStatus.Ready=>PlaceLabel(new V(slot.checkpoint.x,slot.checkpoint.z))+" · "
            +new DateTime(slot.checkpoint.utc,DateTimeKind.Utc).ToLocalTime().ToString("d. M. yyyy  HH:mm"),
        SlotStatus.Empty=>"Bez uložené pozice",
        SlotStatus.Newer=>"Nepodporovaná verze · soubor zůstává",
        SlotStatus.Broken=>"Poškozené uložení · soubor zůstává",
        _=>"Soubor se nedaří otevřít"
    };
    void SetDesk(DeskPage page,DeskKey focusKey=DeskKey.Unset){
        desk=page;deskIndex=0;
        BuildDeskRows();
        int i=deskRows.FindIndex(row=>row.enabled&&row.key==focusKey);
        if(i>=0)deskIndex=i;
        else{
            i=deskRows.FindIndex(row=>row.enabled);
            if(i>=0)deskIndex=i;
        }
    }
    void BuildDeskRows(){
        deskRows.Clear();
        void Add(DeskKey key,string name,string note="",bool enabled=true)=>deskRows.Add(new DeskRow(key,name,note,enabled));
        switch(desk){
            case DeskPage.Title:
                int latest=LatestShift();
                Add(DeskKey.Continue,"Pokračovat",latest>=0?SlotNote(slots[latest]):"Zatím nemáš uloženou pozici",latest>=0);
                Add(DeskKey.New,"Nová hra","Úvodní scéna a první příběhová směna");
                Add(DeskKey.Free,"Volná jízda","Rovnou ven před kavárnu, bez úvodu");
                Add(DeskKey.Load,"Načíst hru","Tři uložené pozice");
                Add(DeskKey.Settings,"Nastavení","Zvuk, obraz a ovládání");
                Add(DeskKey.Quit,"Ukončit hru");
                break;
            case DeskPage.Pause:
                Add(DeskKey.Resume,"Pokračovat ve hře");
                string stop=SaveRestriction();
                Add(DeskKey.Save,"Uložit hru",stop??"Uložit pozici ve volné jízdě",stop==null);
                Add(DeskKey.Load,"Načíst hru","Nahradí rozehranou směnu až po potvrzení");
                Add(DeskKey.Settings,"Nastavení","Zvuk, obraz a ovládání");
                if(job==Job.Active){
                    Add(DeskKey.Retry,"Začít rozvoz znovu");
                    Add(DeskKey.Abort,"Zrušit rozvoz");
                }
                Add(DeskKey.ToTitle,"Hlavní menu","Vrátit se k dispečinku");
                Add(DeskKey.Quit,"Ukončit hru");
                break;
            case DeskPage.Save:case DeskPage.Load:
                for(int s=0;s<slots.Length;s++){
                    bool available=desk==DeskPage.Load?slots[s].state==SlotStatus.Ready:slots[s].state!=SlotStatus.Unavailable;
                    Add((DeskKey)((int)DeskKey.Slot1+s),"Pozice 0"+(s+1),SlotNote(slots[s]),available);
                }
                Add(DeskKey.Back,"Zpět");
                break;
            case DeskPage.Settings:
                Add(DeskKey.Master,busNames[0]);Add(DeskKey.Music,busNames[1]);Add(DeskKey.Effects,busNames[2]);Add(DeskKey.Ambience,busNames[3]);
                Add(DeskKey.Window,"Režim obrazovky",Application.isEditor?"Lze změnit v samostatné aplikaci":"",!Application.isEditor);
                Add(DeskKey.Shake,"Chvění kamery");
                Add(DeskKey.Controls,"Přehled ovládání");
                Add(DeskKey.Back,"Zpět");
                break;
            case DeskPage.Controls:Add(DeskKey.Back,"Zpět");break;
            case DeskPage.Confirm:
                Add(DeskKey.Back,pendingChoice==DeskKey.Save?"Ponechat původní pozici":"Zpět");
                Add(DeskKey.Yes,pendingChoice switch{
                    DeskKey.Save=>"Přepsat pozici 0"+(writeSlot+1),
                    DeskKey.Load=>"Načíst pozici 0"+(writeSlot+1),
                    DeskKey.ToTitle=>"Vrátit se do menu",
                    DeskKey.Quit=>"Ukončit hru",
                    DeskKey.Retry=>"Začít rozvoz znovu",
                    _=>"Zrušit rozvoz"
                });break;
        }
    }
    void Confirm(DeskKey a,int slot=-1){
        confirmFrom=desk;pendingChoice=a;writeSlot=slot;
        if(a==DeskKey.Save)replaceSlot=slots[slot];
        deskMessage=null;
        SetDesk(DeskPage.Confirm,DeskKey.Back);
    }
    void WakeDesk(){SetDesk(DeskPage.Title);UiSound("ui.confirm");}
    void DeskBack(){
        deskMessage=null;
        UiSound("ui.tick");
        switch(desk){
            case DeskPage.Boot:WakeDesk();break;
            case DeskPage.Title:Confirm(DeskKey.Quit);break;
            case DeskPage.Pause:ResumeShift();break;
            case DeskPage.Confirm:
                var a=pendingChoice;
                var row=a==DeskKey.Save||a==DeskKey.Load?(DeskKey)((int)DeskKey.Slot1+writeSlot):a;
                SetDesk(confirmFrom,row);
                break;
            case DeskPage.Controls:SetDesk(DeskPage.Settings,DeskKey.Controls);break;
            case DeskPage.Settings:case DeskPage.Save:case DeskPage.Load:
                SetDesk(shiftOpen?DeskPage.Pause:DeskPage.Title,desk switch{
                    DeskPage.Save=>DeskKey.Save,DeskPage.Load=>DeskKey.Load,_=>DeskKey.Settings
                });break;
        }
    }
    void DeskChoose(DeskKey key){
        if(!deskRows.Exists(row=>row.key==key&&row.enabled))return;
        if(key==DeskKey.Back){DeskBack();return;}
        deskMessage=null;
        UiSound("ui.confirm");
        switch(key){
            case DeskKey.Continue:
                int latest=LatestShift();
                if(latest>=0)LoadShift(latest);
                break;
            case DeskKey.New:OpenShift(false,default,true);break;
            case DeskKey.Free:OpenShift(false,default);break;
            case DeskKey.Resume:ResumeShift();break;
            case DeskKey.Save:case DeskKey.Load:
                RefreshSlots();
                SetDesk(key==DeskKey.Save?DeskPage.Save:DeskPage.Load);
                break;
            case DeskKey.Settings:SetDesk(DeskPage.Settings);break;
            case DeskKey.Controls:SetDesk(DeskPage.Controls);break;
            case DeskKey.ToTitle:case DeskKey.Quit:case DeskKey.Retry:case DeskKey.Abort:Confirm(key);break;
            case DeskKey.Slot1:case DeskKey.Slot2:case DeskKey.Slot3:
                int i=(int)key-(int)DeskKey.Slot1;
                if(desk==DeskPage.Save){
                    if(slots[i].state==SlotStatus.Empty)SaveShift(i,slots[i],false);
                    else Confirm(DeskKey.Save,i);
                }else if(shiftOpen){
                    replaceSlot=slots[i];
                    Confirm(DeskKey.Load,i);
                }else LoadShift(i);
                break;
            case DeskKey.Yes:
                switch(pendingChoice){
                    case DeskKey.Save:SaveShift(writeSlot,replaceSlot,true);break;
                    case DeskKey.Load:LoadShift(writeSlot,replaceSlot);break;
                    case DeskKey.ToTitle:ReloadShift(new Launch{title=true});break;
                    case DeskKey.Quit:
                        if(Application.isEditor)deskMessage="V editoru ukonči režim Play.";
                        else{ResumeClock();Application.Quit();}
                        break;
                    case DeskKey.Retry:BeginJob(true);ResumeShift();break;
                    case DeskKey.Abort:AbortJob();ResumeShift();break;
                }break;
            default:
                // A volume row is changed with the arrows or its mouse buttons.
                if(key>=DeskKey.Window&&key<=DeskKey.Shake)SetOption(key,1);
                break;
        }
    }

    const float SafeRadius=.39f;
    bool CheckpointReachable(V point)=>!cafeRoom.Contains(point)&&PrintDepth(point)<0&&LandmarkAccessAt(point)==null&&!Slot(point)&&!Solid(point,SafeRadius)
        &&!HitsRide(point,SafeRadius)&&!Occupied(point,SafeRadius)&&PassageClear(point,SafeRadius);
    string SaveRestriction(){
        if(driving)return "Nejdřív vystup z auta";
        if(TowerElevated)return "Ulož až venku po návratu z výtahu";
        if(DepartmentRaised)return "Ulož až venku po návratu z ochozu";
        if(ranni.Active||odvoz.Active||RallyActive||ServiceActive||ArchiveActive||KilnActive||job!=Job.None||StoryTalking)return "Dokonči nebo ukonči rozehranou misi";
        if(PassActive||gallery.active)return "Dokonči nebo zavři rozehranou aktivitu";
        if(Level>0||WaitingForPatrol||patrol!=null)return "Počkej, až opadne pozornost";
        if(below||Inside||!CheckpointReachable(foot))return "Najdi volné místo venku";
        return null;
    }
    void SaveShift(int i,ShiftSlot expected,bool replace){
        string problem=SaveRestriction();
        if(problem!=null){deskMessage=problem;SetDesk(DeskPage.Pause,DeskKey.Save);return;}
        RecordStoryProgress();
        // Keep the solar hour, not a live weather cell or the unfinished story.
        float hour=atmosphere?Min(23.99999f,atmosphere.HourOfDay):-1;
        var cp=new ShiftCheckpoint(DateTime.UtcNow.Ticks,foot.x,foot.y,Repeat(facing,360),hour,storyMemory,storyTrail);
        bool saved=shiftStore.Write(i,expected,cp,replace,out string error);
        RefreshSlots();
        deskMessage=saved?$"Pozice 0{i+1} byla uložena.":error;
        SetDesk(saved?DeskPage.Pause:DeskPage.Save,saved?DeskKey.Resume:(DeskKey)((int)DeskKey.Slot1+i));
    }
    void LoadShift(int i,ShiftSlot? expected=null){
        var slot=shiftStore.Read(i);
        if(slot.state!=SlotStatus.Ready||expected.HasValue&&expected.Value.revision!=slot.revision){
            deskMessage=slot.state==SlotStatus.Ready?"Pozice se mezitím změnila. Vyber ji znovu.":SlotNote(slot);
            RefreshSlots();SetDesk(DeskPage.Load);return;
        }
        if(!shiftOpen){OpenShift(true,slot.checkpoint);return;}
        ReloadShift(new Launch{load=true,checkpoint=slot.checkpoint});
    }
    void ReloadShift(Launch requested){
        var previous=desk;
        int scene=SceneManager.GetActiveScene().buildIndex;
        if(scene<0){deskMessage="Tahle scéna nejde znovu načíst.";return;}
        launch=requested;
        SetDesk(DeskPage.Loading);
        ResumeClock();
        try{
            if(SceneManager.LoadSceneAsync(scene,LoadSceneMode.Single)==null)
                throw new InvalidOperationException("Scene unavailable");
        }catch(InvalidOperationException){
            launch=null;
            HoldClock();
            SetDesk(previous);
            deskMessage="Směnu se nepodařilo načíst. Původní pozice zůstala.";
        }
    }
    void OpenShift(bool load,ShiftCheckpoint cp,bool newStory=false){
        if(streetClip>0)cam.farClipPlane=streetClip;
        PrepareCarriedSvit();
        shiftOpen=true;paused=false;shiftStarted=clock;accumulator=0;interact=atlasOpen=false;deskMessage=null;
        if(load){
            var requested=new V(cp.x,cp.z);
            if(CheckpointReachable(requested)){foot=requested;facing=cp.heading;SnapView();}
            else Warn("Uložené místo není volné · jsi u kavárny Ranní");
            ResumeStoryJourney(cp);
            if(cp.hour>=0&&atmosphere)atmosphere.SetTime(cp.hour);
        }
        SetDesk(DeskPage.Play);
        if(newStory&&!load)BeginStoryJourney();
        Draw(Step);
    }
    void HoldClock(){
        if(holdsTime)return;
        previousScale=Time.timeScale;
        Time.timeScale=0;holdsTime=true;
    }
    void ResumeClock(){
        if(!holdsTime)return;
        Time.timeScale=previousScale;holdsTime=false;
    }
    void PauseShift(){
        atlasOpen=false;interact=false;accumulator=0;offer=null;deskMessage=null;
        paused=true;PauseOpeningAudio(true);HoldClock();SetDesk(DeskPage.Pause,DeskKey.Resume);UiSound("ui.confirm");
    }
    void ResumeShift(){
        ResumeClock();paused=false;PauseOpeningAudio(false);interact=false;accumulator=0;deskMessage=null;
        SetDesk(DeskPage.Play);UiSound("ui.tick");
    }

    void PreviewCamera(){
        // Live survey view, not a replacement backdrop or a separate map.
        // Leave building 21 visible to the right of the shift sheet.
        float drift=Sin(deskClock*.16f);
        cam.transform.position=new(70+drift*4,89+drift*1.1f,-59+drift*1.3f);
        cam.transform.LookAt(new Vector3(11,14,46));
        cam.fieldOfView=51;
        cam.farClipPlane=270;
        Shader.SetGlobalFloat("_Lift",100);
    }
    void DeskIdle(float dt){
        if(!shiftOpen){
            deskClock+=dt;accumulator+=dt;
            while(accumulator>=Step){Sim(default);accumulator-=Step;}
            Draw(dt);PreviewCamera();
        }
        Mix(dt);
    }
    bool DispatchInput(Keyboard k,Mouse mouse){
        bool escape=k!=null&&k.escapeKey.wasPressedThisFrame;
        bool pause=k!=null&&k.pKey.wasPressedThisFrame;
        if(desk==DeskPage.Play){
            if(escape&&DismissCityPlan())return true;
            if((pause||escape)&&!(pause&&atmosphere&&atmosphere.PanelOpen)){
                PauseShift();return true;
            }
            return false;
        }
        DeskIdle(Min(.09f,Time.unscaledDeltaTime));
        if(desk==DeskPage.Loading)return true;
        bool click=mouse!=null&&mouse.leftButton.wasPressedThisFrame;
        if(desk==DeskPage.Boot){
            if(k!=null&&k.anyKey.wasPressedThisFrame||click||mouse!=null&&mouse.rightButton.wasPressedThisFrame){
                WakeDesk();
            }
            return true;
        }
        if(escape||pause&&shiftOpen&&desk==DeskPage.Pause){DeskBack();return true;}
        if(k!=null){
            int dir=(k.downArrowKey.wasPressedThisFrame||k.sKey.wasPressedThisFrame||k.tabKey.wasPressedThisFrame&&!k.shiftKey.isPressed?1:0)
                -(k.upArrowKey.wasPressedThisFrame||k.wKey.wasPressedThisFrame||k.tabKey.wasPressedThisFrame&&k.shiftKey.isPressed?1:0);
            if(dir!=0)MoveDeskFocus(dir);
        }
        if(mouse!=null&&(click||mouse.delta.ReadValue().sqrMagnitude>.03f)){
            float scale=HudScale;
            V p=mouse.position.ReadValue()/scale;p.y=Screen.height/scale-p.y;
            var sheet=DeskSheet(Screen.width/scale,Screen.height/scale);
            for(int i=0;i<deskRows.Count;i++){
                var hit=DeskRowRect(sheet,i);
                if(!hit.Contains(p)||!deskRows[i].enabled)continue;
                deskIndex=i;
                if(click){
                    var key=deskRows[i].key;
                    if(IsOption(key)){
                        if(DeskOptionRect(hit,false).Contains(p))SetOption(key,-1);
                        else if(DeskOptionRect(hit,true).Contains(p))SetOption(key,1);
                    }else DeskChoose(key);
                    return true;
                }
                break;
            }
        }
        if(k==null||deskRows.Count==0)return true;
        var selected=deskRows[deskIndex].key;
        if(IsOption(selected)&&deskRows[deskIndex].enabled){
            int d=(k.rightArrowKey.wasPressedThisFrame||k.dKey.wasPressedThisFrame?1:0)-
                (k.leftArrowKey.wasPressedThisFrame||k.aKey.wasPressedThisFrame?1:0);
            if(d!=0){SetOption(selected,d);return true;}
        }
        if(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame)
            DeskChoose(selected);
        return true;
    }
    static bool IsOption(DeskKey key)=>key>=DeskKey.Master&&key<=DeskKey.Shake;
    void MoveDeskFocus(int direction){
        for(int i=1;i<=deskRows.Count;i++){
            int next=(deskIndex+direction*i+deskRows.Count)%deskRows.Count;
            if(!deskRows[next].enabled)continue;
            if(next!=deskIndex){deskIndex=next;UiSound("ui.tick");}
            return;
        }
    }
}
