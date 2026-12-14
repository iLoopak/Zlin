using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // Opt-in inspection only. A map pixel is never converted into a world
    // position: only a numbered, authored outdoor landing can be selected.
    readonly struct DevWarpStop {
        public readonly string Name;
        public readonly V Point;
        public readonly float Heading;
        public readonly bool Trail;
        public DevWarpStop(string name,V point,float heading,bool trail=false){
            Name=name;Point=point;Heading=heading;Trail=trail;
        }
    }
    static readonly DevWarpStop[] devWarpStops={
        new("Ranní",new(-7.7f,37.25f),0),                          // door approach, not the counter
        new("Svit · 14 / 15",new(162,249.6f),90),                  // NorthCheck's walking platform
        new("Náměstí Míru",new(748.5f,194.7f),30),                // pedestrian core, not the road / Rally booth
        new("Sad Svobody",new(521,176.458f),90),                   // original castle walk
        new("Čepkov",new(375.50f,588.0525f),335.3f),                   // outside bay 24/2, on its paved approach
        new("Jižní Svahy",new(836.66f,976.82f),48),                // OkruzniProof's south forecourt walk
        new("Pohádkový les",new(2021.4047f,1484.9047f),63,true),   // public F1 / 178943506, no private extensions
    };
    static readonly Color32 warpInk=Ink(0x9ee0d2);
    const float WarpMarkerRadius=11, WarpLandRadius=.43f;
    const string WarpBlocked="Místo je právě blokované. Zkus jiné.";
    bool devMapWarp,devMapWarpCheck,devWarpRegularAtlas;
    bool[] devWarpReady;
    int devWarpIndex;
    string devWarpError;
    bool ShowDevWarpSheet=>devMapWarp&&atlasOpen&&!devWarpRegularAtlas;
    bool DevWarpPadMenu=>devMapWarp&&Gamepad.current?.selectButton.wasPressedThisFrame==true;

    void ConfigureDevMapWarp(string[] args){
        bool Has(string flag)=>System.Array.IndexOf(args,flag)>=0;
        devMapWarp=Has("-devMapWarp");
        devMapWarpCheck=Has("-streetTest")&&Has("-devMapWarpCheck");
    }
    bool DevWarpPresent(int n)=>devWarpReady!=null&&n>=0&&n<devWarpStops.Length&&devWarpReady[n]&&
        (!devWarpStops[n].Trail||vrsava!=null&&OnVrsavaTrail(devWarpStops[n].Point));
    static int DevWarpStep(int n,int delta)=>(n+delta+devWarpStops.Length)%devWarpStops.Length;
    int NextDevWarpStop(int n,int delta){
        for(int i=0;i<devWarpStops.Length;i++){
            n=DevWarpStep(n,delta);
            if(DevWarpPresent(n))return n;
        }
        return -1;
    }
    void ResetDevWarpSheet(){
        if(!devMapWarp)return;
        devWarpRegularAtlas=false;devWarpError=null;
        devWarpIndex=NextDevWarpStop(-1,1);
    }
    bool VisitWarpLanding(DevWarpStop stop,System.Func<V,bool> allow){
        // A 1.16 m side-to-side ring, then a short walk out of the landing.
        // Overlapping body-radius samples catch thin props between probes.
        if(!allow(stop.Point))return false;
        for(int i=0;i<8;i++)if(!allow(stop.Point+.58f*F(45*i)))return false;
        V forward=F(stop.Heading);
        for(int i=1;i<=3;i++)if(!allow(stop.Point+(.6f*i)*forward))return false;
        return true;
    }
    void PrepareDevWarpStops(){
        if((!devMapWarp&&!devMapWarpCheck)||chartBytes==null)return;
        devWarpReady=new bool[devWarpStops.Length];
        // At map-bake time the original survey indexes still exist, unlike
        // the tinted atlas. No roads, water, ladders or missing tile fallbacks.
        for(int i=0;i<devWarpReady.Length;i++){
            var stop=devWarpStops[i];
            devWarpReady[i]=VisitWarpLanding(stop,q=>!Outside(q,WarpLandRadius)&&
                (stop.Trail?OnVrsavaTrail(q)&&TrailInk(q)==36:Surface(q)==54));
        }
    }
    string DevWarpRestriction(){
        if(!shiftOpen||desk!=DeskPage.Play||paused||hideHud)return "Dostupné jen při volné jízdě.";
        if(InOpening||job!=Job.None||ranni.Active||odvoz.Active||ServiceActive||RallyActive||ArchiveActive||KilnActive||StoryTalking)
            return "Nejdřív ukonči rozehranou misi.";
        if(PassActive||gallery.active||towerCard!=0)return "Nejdřív ukonči aktivitu.";
        if(driving)return "Nejdřív vystup z vozidla.";
        if(TowerElevated||DepartmentRaised||below||Inside||InLandmarkRoom||PrintDepth(foot)>=0)
            return "Přesun je dostupný jen venku.";
        if(atmosphere&&atmosphere.PanelOpen)return "Nejdřív zavři panel počasí.";
        if(Level>0||WaitingForPatrol||patrol!=null)return "Počkej, než opadne pozornost.";
        if(clock-doorStart<=.48f)return "Počkej na dokončení vystoupení.";
        return null;
    }
    bool DevWarpCanLand(DevWarpStop stop){
        float floor=HeroFooting(stop.Point);
        return !float.IsNaN(floor)&&!float.IsInfinity(floor)&&VisitWarpLanding(stop,p=>
            CheckpointReachable(p)&&!Slot(p,WarpLandRadius)&&!GhOpen(p,WarpLandRadius)&&
            CanWalk(p,WarpLandRadius)&&Abs(HeroFooting(p)-floor)<=.24f);
    }
    bool TryDevWarp(int n){
        if(!ShowDevWarpSheet||!DevWarpPresent(n))return false;
        string reason=DevWarpRestriction();
        var stop=devWarpStops[n];
        if(reason!=null||!DevWarpCanLand(stop)){
            devWarpError=reason??WarpBlocked;
            return false;
        }

        // Only move the player. No restore/retry entry point, mission or
        // attention reset, vehicle handoff, clock change or slot write.
        DismissCityPlan();devWarpError=null;
        foot=stop.Point;facing=stop.Heading;
        velocity=walkMotion=V.zero;stride=accumulator=0;input=default;
        hero.ready=false;ResetHeroGait();offer=null;
        LeaveShoulder();SnapView();ignoreWarp=true;
        orbit=desiredOrbit=facing;
        magnification=1;zoom=matched?38.1f:25.9f;vehicle=0;shake=0;
        overhead=Clearance(foot,orbit+13);
        Draw(Step);
        Warn("Testovací přesun · "+stop.Name);
        UiSound("ui.confirm");
        return true;
    }

    // One projection feeds both the map layer and its hit targets. Reserve
    // a slip for the station list instead of scaling individual labels.
    static float DevWarpPanelWidth(float w)=>Clamp(w*.26f,162,258);
    static Rect DevWarpMapArea(float w,float h,float planW,float planH){
        float room=DevWarpPanelWidth(w)+20;
        float width=Max(1,Min(w-room-52,(h-148)*planW/planH)),height=width*planH/planW;
        float y=(h-height)/2+4;
        return new((w-width-room)*.5f,y,width,height);
    }
    static Rect DevWarpPanel(Rect map,float w,float h){
        float height=Min(354,h-105);
        return new(map.xMax+20,Max(64,(h-height)*.5f),DevWarpPanelWidth(w),height);
    }
    static Rect DevWarpRow(Rect panel,int row){
        float spacing=Min(29,Max(13,(panel.height-147)/devWarpStops.Length));
        return new(panel.x+9,panel.y+68+row*spacing,panel.width-18,spacing);
    }
    bool DevWarpMarkerVisible(AtlasView view,V pt)=>view.Visible(pt)&&
        pt.x>=view.area.x+WarpMarkerRadius&&pt.x<=view.area.xMax-WarpMarkerRadius&&
        pt.y>=view.area.y+WarpMarkerRadius&&pt.y<=view.area.yMax-WarpMarkerRadius;
    int DevWarpHit(AtlasView view,float w,float h,V pointer){
        float nearest=WarpMarkerRadius*WarpMarkerRadius;
        int closest=-1,row=0;
        var panel=DevWarpPanel(view.area,w,h);
        for(int n=0;n<devWarpStops.Length;n++){
            if(!DevWarpPresent(n))continue;
            if(DevWarpRow(panel,row++).Contains(pointer))return n;
            if(!view.area.Contains(pointer))continue;
            V dot=view.At(devWarpStops[n].Point);
            if(!DevWarpMarkerVisible(view,dot))continue;
            float d=(dot-pointer).sqrMagnitude;
            if(d<nearest){closest=n;nearest=d;}
        }
        return closest;
    }
    bool ApplyDevWarpMapInput(bool toggle,bool close,int direction,bool confirm,V? click,float w,float h){
        if(!devMapWarp||!atlasOpen||hideHud||desk!=DeskPage.Play||paused||InOpening)return false;
        if(close){DismissCityPlan();return true;}
        if(toggle){
            devWarpRegularAtlas=!devWarpRegularAtlas;devWarpError=null;
            UiSound("ui.tick");
            return true;
        }
        if(!ShowDevWarpSheet)return false;
        // A locked sheet shows why, but never stops an active mission,
        // driving or a normal activity on idle frames.
        if(!click.HasValue&&direction==0&&!confirm&&DevWarpRestriction()!=null)return false;
        interact=false;
        if(click.HasValue){
            int n=DevWarpHit(CityAtlasView(w,h,true,true),w,h,click.Value);
            if(n>=0){devWarpIndex=n;TryDevWarp(n);}
        }else if(direction!=0){
            devWarpIndex=NextDevWarpStop(devWarpIndex,direction);
            devWarpError=null;
            UiSound("ui.tick");
        }else if(confirm)TryDevWarp(devWarpIndex);
        return true;
    }
    bool DevWarpInput(Keyboard k,Mouse mouse){
        if(!devMapWarp||!atlasOpen)return false;
        var pad=Gamepad.current;
        float scale=HudScale,w=Screen.width/scale,h=Screen.height/scale;
        V? click=null;
        if(mouse!=null&&mouse.leftButton.wasPressedThisFrame){
            V p=mouse.position.ReadValue()/scale;
            click=new V(p.x,h-p.y);
        }
        int direction=((k!=null&&k.downArrowKey.wasPressedThisFrame||pad?.dpad.down.wasPressedThisFrame==true)?1:0)
            -((k!=null&&k.upArrowKey.wasPressedThisFrame||pad?.dpad.up.wasPressedThisFrame==true)?1:0);
        return ApplyDevWarpMapInput(k!=null&&k.tabKey.wasPressedThisFrame,pad?.buttonEast.wasPressedThisFrame==true,
            direction,k!=null&&(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame)||
            pad?.buttonSouth.wasPressedThisFrame==true,click,w,h);
    }

    void ReserveDevWarpMarkers(AtlasView view){
        for(int n=0;n<devWarpStops.Length;n++){
            if(!DevWarpPresent(n))continue;
            V p=view.At(devWarpStops[n].Point);
            if(DevWarpMarkerVisible(view,p))
                atlasInk.Add(new Rect(p.x-WarpMarkerRadius,p.y-WarpMarkerRadius,2*WarpMarkerRadius,2*WarpMarkerRadius));
        }
    }
    void DrawDevWarpSheet(AtlasView view,float w,float h){
        string restriction=DevWarpRestriction();
        Rect panel=DevWarpPanel(view.area,w,h);
        DispatchCard(panel,warpInk);
        Ledger(new(panel.x+13,panel.y+8,panel.width-23,20),"JEN PRO TEST",13,warpInk);
        Display(new(panel.x+12,panel.y+28,panel.width-21,34),"Přesun po mapě",panel.width<220?25:32,chalk);
        int row=0;
        for(int n=0;n<devWarpStops.Length;n++){
            if(!DevWarpPresent(n))continue;
            bool selected=n==devWarpIndex;
            Color32 accent=restriction!=null?smoke:warpInk;
            string number=(n+1).ToString();
            V dot=view.At(devWarpStops[n].Point);
            if(DevWarpMarkerVisible(view,dot)){
                Icon(disc,dot,2*WarpMarkerRadius,selected?accent:deskInk);
                Icon(disc,dot,2*WarpMarkerRadius-4,selected?deskInk:accent);
                Caption(new(dot.x-9,dot.y-9,18,18),number,13,selected?accent:deskInk,true);
            }
            var r=DevWarpRow(panel,row++);
            float box=Min(19,r.height-2);
            if(selected)Fill(r,Ink(0x263e43));
            DispatchKey(new(r.x+5,r.center.y-box*.5f,box,box),number,accent);
            Caption(new(r.x+31,r.y,r.width-35,r.height),devWarpStops[n].Name,
                r.height<22?13:17,selected?accent:chalk,selected,TextAnchor.MiddleLeft);
        }
        bool wrap=textStyle.wordWrap;textStyle.wordWrap=true;
        Caption(new(panel.x+13,panel.yMax-75,panel.width-26,33),
            restriction??devWarpError??(row==0?"Žádné testovací místo není dostupné.":"Klikni na číslo nebo vyber místo."),
            14,restriction!=null||devWarpError!=null?deskBrass:chalk,false,TextAnchor.MiddleLeft);
        textStyle.wordWrap=wrap;
        Caption(new(panel.x+13,panel.yMax-41,panel.width-25,18),
            Gamepad.current!=null?"D-pad · Výběr   A · Přesun":"↑ / ↓ · Výběr   Enter · Přesun",
            13,warpInk,true,TextAnchor.MiddleLeft);
        Caption(new(panel.x+13,panel.yMax-22,panel.width-26,19),"Tab · Běžná mapa",13,smoke,false,TextAnchor.MiddleLeft);
    }
}
