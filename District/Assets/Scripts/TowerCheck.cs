using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Zlin.Interiors;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    bool towerCheck;
    IEnumerator<Controls> towerWalk;
    string pendingTowerShot;
    int towerShotHold;

    void ConfigureTowerCheck(string[] args){
        towerCheck=Array.IndexOf(args,"-towerCheck")>=0;
        if(!towerCheck||tower==null)return;
        foot=tower.shell.At(-2.87f,-5.22f);
        facing=tower.shell.yaw;velocity=V.zero;orbit=desiredOrbit=0;
        SnapView();
    }

    IEnumerable<Controls> TowerWalkLocal(params V[] via){
        foreach(var q in via)foreach(var c in StraightWalk(tower.shell.At(q.x,q.y)))yield return c;
    }
    IEnumerable<Controls> SelectTower(int floor){
        yield return new Controls{use=true};
        yield return default;
        Expect(towerCard==1&&ChooseTowerFloor(floor),$"physical cabin and key choice for level {floor}");
    }
    IEnumerable<Controls> RideTowerTo(int floor,bool preview=false){
        V anchor=foot;float y=tower.lift.Height;
        float target=tower.lift.Level(floor);
        bool shot=false,valid=true;
        for(float t=0;tower.lift.Busy&&t<18;t+=Step){
            float next=tower.lift.Height;
            valid&=D(foot,anchor)<.002f&&Abs(next-y)<.212f&&
                (tower.lift.State!=VenueLift.Phase.Travel||tower.lift.Doors==0);
            y=next;
            if(preview&&!shot&&next>36f&&next<44f){
                pendingTowerShot="04-v-sachte";shot=true;
            }
            // Hold input toward the door for the entire ride: it must
            // have no effect before the cabin has levelled and opened.
            yield return new Controls{axes=-tower.shell.side};
        }
        Expect(valid&&tower.lift.Floor==floor&&!tower.lift.Busy&&Abs(HeroFooting(foot)-target)<.034f,
            $"closed doors, continuous ride and level arrival at {floor}");
        Expect(!preview||shot,"window of the middle shaft was reached");
        foreach(var c in Idle(.65f))yield return c;
    }
    IEnumerable<Controls> VerifyTower(){
        var s=tower.shell;
        var cab=new V(4.09f,LiftCenterZ);
        var turn=new V(0,LiftCenterZ);
        foreach(var c in TowerWalkLocal(new V(0,-5),turn,cab))yield return c;
        foreach(var c in Idle(.55f))yield return c;
        Expect(TowerCanChoose&&InLandmarkRoom&&!TowerElevated&&SaveRestriction()!=null,"pavement to first-floor lift with no scene change");
        pendingTowerShot="01-hala";yield return default;

        foreach(var c in SelectTower(1))yield return c;
        foreach(var c in Idle(.89f))yield return c;
        Expect(tower.lift.State==VenueLift.Phase.Travel&&HeroFooting(foot)>s.deck+.08f,"physically off the ground before E return");
        yield return new Controls{use=true};
        Expect(tower.lift.Returning,"E retargets the cabin to the departure level without a jump");
        foreach(var c in RideTowerTo(0))yield return c;
        Expect(!TowerElevated&&TowerCanChoose,"ground buttons available after interruption");

        foreach(var c in SelectTower(1))yield return c;
        foreach(var c in RideTowerTo(1))yield return c;
        Expect(TowerElevated&&!TowerSky&&tower.archiveCover.Contains(P(foot,HeroFooting(foot)+1))&&SaveRestriction()!=null,"archive uses local support and indoor shelter");
        Expect(!HeroCanWalk(s.At(-10.89f,8))&&!HeroCanWalk(s.At(-6.14f,11.98f)),"archive wall and document table are solid");
        foreach(var c in TowerWalkLocal(turn,new V(0,8.0f),new V(-6.14f,8.0f),ArchiveAt))yield return c;
        Expect(AtTowerExhibit,"walk to the drawing table");
        yield return new Controls{use=true};
        Expect(towerCard==2,"local exhibit interaction, not a city mission");
        pendingTowerShot="02-archiv";yield return default;
        towerCard=0;
        Orbit(171,0,false);
        foreach(var c in Idle(.77f))yield return c;
        pendingTowerShot="03-archiv-z-opacne-strany";yield return default;
        Orbit(0,0,true);
        foreach(var c in TowerWalkLocal(new V(-6.14f,8.0f),new V(0,8.0f),turn,cab))yield return c;

        foreach(var c in SelectTower(2))yield return c;
        foreach(var c in RideTowerTo(2,true))yield return c;
        Expect(TowerSky&&s.open<.02f&&s.hull.enabled,"real exterior shell returns on the open-air deck");
        Expect(!HeroCanWalk(s.At(4.18f,.52f))&&!HeroCanWalk(s.At(12.4f,5.2f)),"unguarded roof and plant rooms not walkable");
        // Go around the cabin (it faces toward -X) before traversing the
        // front strip. The route also clears the original roof posts.
        foreach(var c in TowerWalkLocal(new V(2.40f,LiftCenterZ),new V(2.40f,.87f),new V(5.78f,.87f),
            new V(7.23f,.87f),new V(13f,.87f),new V(17.68f,1.73f),new V(21.3f,4.43f),
            new V(22.40f,8.5f),TerraceAt))yield return c;
        foreach(var c in Idle(.81f))yield return c;
        Expect(AtTowerExhibit&&TowerSky&&!s.cover.Contains(P(foot,HeroFooting(foot)+1))&&
            !tower.archiveCover.Contains(P(foot,HeroFooting(foot)+1)),"terrace viewing pad is reachable and exposed to rain");
        pendingTowerShot="05-terasa";yield return default;
        Orbit(180,0,false);
        foreach(var c in Idle(.74f))yield return c;
        if(!System.Array.Exists(System.Environment.GetCommandLineArgs(),arg=>arg=="-vistaBaseline"))
            Expect(VistaGapInCamera(),"same south-facing terrace camera covers the previously missing ground");
        pendingTowerShot="05b-terasa-jih";yield return default;
        Orbit(0,0,true);
        Expect((vistaRoot&&vistaOn&&cam.farClipPlane>410) ||
            System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-vistaBaseline")>=0,
            "terrace alone opens the measured far view");
        yield return new Controls{use=true};
        Expect(towerCard==3,"distinct terrace orientation interaction");towerCard=0;

        foreach(var c in TowerWalkLocal(new V(22.40f,8.5f),new V(21.3f,4.43f),new V(17.68f,1.73f),new V(13f,.87f),
            new V(5.78f,.87f),new V(2.40f,.87f),new V(2.40f,LiftCenterZ),cab))yield return c;
        foreach(var c in SelectTower(0))yield return c;
        foreach(var c in RideTowerTo(0))yield return c;
        foreach(var c in TowerWalkLocal(turn,new V(0,-5)))yield return c;
        foreach(var c in Idle(.79f))yield return c;
        Expect(!TowerElevated&&!InLandmarkRoom&&s.open<.02f&&s.hull.enabled&&SaveRestriction()==null,"back outdoors with street movement and saving restored");
        Expect(!vistaOn && cam.farClipPlane<175,"road once again uses the original far clip");
        pendingTowerShot="06-zpet-na-ulici";yield return default;
    }

    void TowerFrames(){
        if(tower==null){
            Debug.LogError("TOWER FAIL: missing surveyed tower or disabled reference mode.");
            Application.Quit(2);enabled=false;return;
        }
        if(delay-->0)return;
        if(towerShotHold-->0){Draw(0);return;}
        towerWalk??=VerifyTower().GetEnumerator();
        int done=0;
        for(;done<7;done++){
            if(!towerWalk.MoveNext()){
                Debug.Log(failures==0?"ROUTE PASS – 21 hall, archive, terrace and safe lift return":$"TOWER FAIL {failures}");
                Application.Quit(failures==0?0:2);enabled=false;return;
            }
            Sim(towerWalk.Current);
            if(pendingTowerShot!=null){done++;break;}
        }
        Draw(done*Step);
        if(pendingTowerShot!=null){
            Debug.Log($"TOWER {pendingTowerShot} floor={tower.lift.Floor} y={HeroFooting(foot):F3} shell={tower.shell.open:F2}");
            CheckTowerRain();
            CaptureFrame(Path.Combine(folder,pendingTowerShot+".png"));pendingTowerShot=null;towerShotHold=4;
        }
    }
    void CheckTowerRain(){
        // The offscreen camera can render before the normal atmosphere LateUpdate.
        // Apply the matching camera, shelter and rain bounds at these checkpoints.
        atmosphere.Refresh();
        var renderer=atmosphere.Rain!=null?atmosphere.Rain.Renderer:null;
        if(atmosphere.Look.rain<=.001f){
            Expect(!renderer||!renderer.enabled,"dry tower frame has no rain pass");
            return;
        }
        bool enabled=renderer&&renderer.enabled;
        float sample=HeroFooting(foot)+2.4f;
        Expect(enabled&&renderer.bounds.Contains(P(foot,sample)),
            $"rain volume covers visible elevation at {pendingTowerShot} (sample {sample:F1} m)");
        if(enabled)Debug.Log($"TOWER RAIN {pendingTowerShot} volume y={renderer.bounds.min.y:F1}..{renderer.bounds.max.y:F1}");
    }
}
