using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Zlin.Atmosphere;
using Zlin.Interiors;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    const float LiftLeft=3.10f,LiftBack=5.08f,LiftCenterZ=2.21f,LiftHalfZ=.88f;
    const float TowerRoofDeck=.085f;
    static readonly V[] ArchiveEdge={new(-10.72f,1.08f),new(17.18f,1.08f),new(17.18f,15.46f),new(-10.72f,15.46f)};
    static readonly V[] TerraceEdge={new(-16.20f,.34f),new(27.4f,.34f),new(27.4f,14.4f),
        new(15.45f,14.4f),new(15.45f,3.54f),new(-16.20f,3.54f)};
    static readonly V ArchiveAt=new(-6.14f,11.31f),TerraceAt=new(24.67f,8.48f);
    static readonly string[] TowerStopNames={"Přízemí · hala","2. patro · archiv","16. patro · terasa"};

    sealed class TowerDeck {
        public readonly V[] outline;
        public readonly List<Rect> furniture=new();
        public Transform model;
        public TowerDeck(V[] outline){this.outline=outline;}
        public void Block(float x,float z,float w,float l)=>furniture.Add(new Rect(x-w*.5f,z-l*.5f,w,l));
        public bool Walk(V p,float r){
            // Inside the exact local boundary *and* clear of its edges.
            if(!Touches(p,0,outline))return false;
            V a=outline[^1];
            foreach(V b in outline){
                V e=b-a;
                if((p-a-e*Clamp01(V.Dot(p-a,e)/e.sqrMagnitude)).sqrMagnitude<r*r)return false;
                a=b;
            }
            foreach(var b in furniture){
                float x=Clamp(p.x,b.xMin,b.xMax)-p.x,z=Clamp(p.y,b.yMin,b.yMax)-p.y;
                if(x*x+z*z<r*r)return false;
            }
            return true;
        }
    }

    sealed class TowerSpace {
        public LandmarkRoom shell;
        public VenueLift lift;
        public readonly TowerDeck archive=new(ArchiveEdge),roof=new(TerraceEdge);
        public Transform root,cab,doorA,doorB,guide;
        public Shelter archiveCover;
        public TowerDeck Deck=>lift.Floor==1?archive:roof;
    }
    TowerSpace tower;
    int towerCard; // lift panel, archive plaque, terrace orientation
    bool TowerElevated=>tower!=null&&!driving&&(tower.lift.Floor!=0||tower.lift.Busy);
    bool TowerSky=>TowerElevated&&tower.lift.Floor==2&&
        (!tower.lift.Busy||tower.lift.Height>tower.lift.Level(2)-.075f);
    bool TowerCanChoose=>tower!=null&&!driving&&!below&&!tower.lift.Busy&&job==Job.None
        &&!ranni.Active&&!odvoz.Active&&!StoryTalking&&!gallery.active&&
        InsideTowerCar(tower.shell.Local(foot));
    bool AtTowerExhibit=>TowerElevated&&!tower.lift.Busy&&
        D(tower.shell.Local(foot),tower.lift.Floor==1?ArchiveAt:TerraceAt)<1.17f;
    static bool InsideTowerCar(V q)=>q.x>LiftLeft+.48f&&q.x<LiftBack-.27f&&Abs(q.y-LiftCenterZ)<.52f;

    bool CheckTowerFloor(V p,float r=.32f)=>
        !tower.lift.Busy&&tower.Deck.Walk(tower.shell.Local(p),r);
    bool HeroCanWalk(V p){
        if(TowerElevated)return CheckTowerFloor(p);
        return DepartmentWalk(p,out bool access)?access:CanWalk(p);
    }
    float HeroFooting(V p)=>TowerElevated?tower.lift.Height+.006f:DepartmentRaised?DepartmentHeight(p):Footing(p);

    void PrepareTower(LandmarkRoom s,V[] surveyed){
        // Surveyed space, including the upper footprint: bail out to the
        // old ground floor if either deck no longer fits these data.
        foreach(var outline in new[]{ArchiveEdge,TerraceEdge}){
            V a=outline[^1];
            foreach(var b in outline){
                for(int i=0;i<=24;i++)if(!Touches(s.At(Lerp(a.x,b.x,i/24f),Lerp(a.y,b.y,i/24f)),.0001f,surveyed))return;
                a=b;
            }
        }
        if(s.roofY-s.deck<28)return;
        tower=new TowerSpace{shell=s,lift=new VenueLift(s.deck,s.deck+2*3.96f,s.roofY+TowerRoofDeck)};
        tower.root=new GameObject("21 · podlaží a výtah").transform;
        tower.root.SetPositionAndRotation(s.Point(0,0,0),Quaternion.Euler(0,s.yaw,0));
        BuildTowerCab(tower);
        BuildArchive(tower);
        BuildTerrace(tower);
        TowerVisuals();
    }

    void TowerStageBlock(TowerSpace t,TowerDeck deck){
        // The cabin back and flanks exist at each landing. The doorway
        // faces the aisle (-X), with 1.65 m usable width along Z.
        const float span=LiftBack-LiftLeft;
        foreach(int sign in new[]{-1,1}){
            float z=LiftCenterZ+sign*(LiftHalfZ+.046f);
            if(deck==null)RoomSolid(t.shell,(LiftBack+LiftLeft)*.5f,z,span+.083f,.125f);
            else deck.Block((LiftBack+LiftLeft)*.5f,z,span+.083f,.125f);
        }
        if(deck==null)RoomSolid(t.shell,LiftBack,LiftCenterZ,.135f,2*LiftHalfZ+.19f);
        else deck.Block(LiftBack,LiftCenterZ,.135f,2*LiftHalfZ+.19f);
    }

    bool TowerUse(){
        if(tower==null||driving||below||atlasOpen)return false;
        if(tower.lift.Busy){
            if(tower.lift.Return())Warn("Výtah se vrací na poslední nástupiště");
            return true;
        }
        if(AtTowerExhibit){
            towerCard=tower.lift.Floor==1?2:3;velocity=V.zero;
            return true;
        }
        if(TowerCanChoose){towerCard=1;velocity=V.zero;return true;}
        return TowerElevated;
    }
    bool ChooseTowerFloor(int floor){
        if(towerCard!=1||!TowerCanChoose)return false;
        towerCard=0;
        if(!tower.lift.Depart(floor))return false;
        velocity=V.zero;offer=null;interact=false;
        Play2D("door.close.light",.29f);
        return true;
    }
    bool TowerInput(Keyboard k){
        if(k==null||towerCard==0||desk!=DeskPage.Play)return false;
        if(k.escapeKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame)towerCard=0;
        else if(towerCard==1){
            if(k.digit1Key.wasPressedThisFrame)ChooseTowerFloor(0);
            else if(k.digit2Key.wasPressedThisFrame)ChooseTowerFloor(1);
            else if(k.digit3Key.wasPressedThisFrame)ChooseTowerFloor(2);
        }
        return true;
    }
    void TickTower(){
        if(tower==null||!tower.lift.Busy)return;
        var before=tower.lift.State;
        tower.lift.Tick(Step);
        if(before==VenueLift.Phase.Travel&&tower.lift.State==VenueLift.Phase.Opening)Play2D("trolley.chime",.23f);
    }

    void TowerVisuals(){
        if(tower==null)return;
        var s=tower.shell;var t=tower.lift;
        bool near=D(s.origin,Target)<87||TowerElevated;
        if(tower.root.gameObject.activeSelf!=near)tower.root.gameObject.SetActive(near);
        if(!near)return;
        var p=tower.cab.localPosition;p.y=t.Height;tower.cab.localPosition=p;
        var a=tower.doorA.localPosition;a.z=-.42f-t.Doors*.79f;tower.doorA.localPosition=a;
        var b=tower.doorB.localPosition;b.z=.42f+t.Doors*.79f;tower.doorB.localPosition=b;
        bool archive=TowerElevated&&(Abs(t.Height-t.Level(1))<2.8f||
            !t.Busy&&t.Floor==1);
        bool roofLevel=TowerSky||(!TowerElevated&&s.open<.01f);
        bool shaft=TowerElevated&&t.Busy&&!TowerSky&&t.Height>t.Level(0)+.38f;
        if(tower.archive.model.gameObject.activeSelf!=archive)tower.archive.model.gameObject.SetActive(archive);
        if(tower.roof.model.gameObject.activeSelf!=roofLevel)tower.roof.model.gameObject.SetActive(roofLevel);
        if(tower.guide.gameObject.activeSelf!=shaft)tower.guide.gameObject.SetActive(shaft);
        bool drawDoors=t.Doors<.998f;
        if(tower.doorA.gameObject.activeSelf!=drawDoors){
            tower.doorA.gameObject.SetActive(drawDoors);tower.doorB.gameObject.SetActive(drawDoors);
        }
    }

    void TowerHud(float w,float h){
        if(tower==null&&department==null)return;
        if(towerCard!=0){
            float width=Min(444,w-32),x=(w-width)*.5f,y=h*.49f;
            DispatchCard(new Rect(x,y,width,towerCard==1?171:123),deskBrass);
            Ledger(new Rect(x+16,y+8,width-34,20),towerCard==1?"JEDNADVACÍTKA   /   VÝTAH":
                towerCard==2?"ARCHIV  /  POPIS MODULU":towerCard==3?"TERASA  /  JIŽNÍ VÝHLED":"OBCHODNÍ DŮM  /  OCHOZ",13,amber);
            if(towerCard==1){
                for(int i=0;i<TowerStopNames.Length;i++){
                    DispatchKey(new Rect(x+17,y+40+31*i,22,22),(i+1).ToString(),i==tower.lift.Floor?Color.gray:amber);
                    Type(new Rect(x+52,y+37+31*i,width-76,26),TowerStopNames[i]+(i==tower.lift.Floor?"   •   zde":""),16,paper,true);
                }
                Type(new Rect(x+17,y+140,width-30,22),"Esc   Zavřít    /    Odejít pěšky",13,paper);
            }else{
                string first=towerCard==2?"Základní pole: 6,15 × 6,15 metru.":towerCard==3?
                    "Před tebou náměstí Práce a Obchodní dům.":"Otevřený ochoz spojuje dvě obchodní podlaží.";
                string second=towerCard==2?"Stejný modul drží pohromadě většinu areálu.":towerCard==3?
                    "Terasa leží na 16. podlaží nad továrnou.":"Po stejném schodišti sejdeš k hlavnímu vstupu.";
                Type(new Rect(x+17,y+34,width-34,24),first,15,paper,true);
                Type(new Rect(x+17,y+59,width-34,24),second,14,paper);
                Type(new Rect(x+17,y+88,width-34,23),"E / Esc   Zavřít",13,amber);
            }
        }else if(TowerElevated&&tower.lift.Busy){
            float width=Min(w-26,393);
            var r=new Rect((w-width)*.5f,h-124,width,54);
            DispatchCard(r,deskBrass);
            Type(new Rect(r.x+15,r.y+4,width-26,25),"Výtah   →   "+TowerStopNames[tower.lift.Goal],16,paper,true);
            Type(new Rect(r.x+15,r.y+30,width-26,19),tower.lift.Returning?"Návrat běží":"E   Zpět na odjezdové patro",13,amber);
        }
    }
}
