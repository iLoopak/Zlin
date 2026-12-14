using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector2;
using Beat=Zlin.Story.Kotelna.Beat;
using Cargo=Zlin.Story.Kotelna.Cargo;
using Zlin.Story;

public partial class District {
    static bool KilnCheck=>Array.IndexOf(Environment.GetCommandLineArgs(),"-kotelnaCheck")>=0;

    static bool KilnLabelsClear(){
        // Check the full sign footprint, not just its center. The surveyed
        // slope and two sets of grate ribs can bury the ends of a flat label.
        var narrow=new Rect(127.29f,257.02f,2.54f,1.04f);
        var wide=new Rect(126.625f,263.96f,3.89f,2.18f);
        foreach(var label in kilnLabels){
            var area=new Rect(label.at.x-label.width/2,label.at.y-label.depth/2,label.width,label.depth);
            foreach(var wall in kilnWalls)
                if(area.xMin<wall.xMax+.03f&&area.xMax>wall.xMin-.03f&&area.yMin<wall.yMax+.03f&&area.yMax>wall.yMin-.03f)return false;
            float face=Grade(label.at.x,label.at.y)+label.lift;
            for(int x=0;x<=8;x++)for(int z=0;z<=3;z++){
                V p=new(area.x+x*area.width/8,area.y+z*area.height/3);
                float obstacle=Grade(p.x,p.y)+(narrow.Contains(p)?.204f:wide.Contains(p)?.179f:.139f);
                if(face<obstacle+.026f)return false;
            }
        }
        return true;
    }

    IEnumerable<Controls> KilnScript(){
        Expect(!StartKiln(),"Kotelna can only start at the world marker");
        foot=kilnEntry+new V(-3,1.10f);SnapView();
        Expect(CheckpointReachable(foot)&&!KilnCanStart,"ordinary street entrance is reachable, not already inside activation radius");
        foreach(var c in WalkTo(kilnEntry,false,.27f,8))yield return c;
        V home=foot;
        float liveClock=clock,homeFacing=facing;
        int cars=rides.Count,wallsBefore=walls.Count,walkers=crowd.Count;
        Expect(KilnCanStart&&KilnSiteReady(),"actual terrain and objects leave the handover site open");
        Expect(KilnLabelsClear(),"all five waymark faces clear the rails, shelving and graded floor including their edges");
        if(!StartKiln()){Expect(false,"L opens the standalone handover");yield break;}
        double before=kilnOldHour;
        Expect(kiln.Intro&&!StoryGuideVisible&&!ArchiveCanStart&&!RallyCanStart&&!ServiceCanStart&&!GalleryAllowed&&
            !PassportAllowed&&!TakeoversAllowed&&SaveRestriction()!=null,"the replay owns its own inputs and prohibits checkpoint writes");
        foreach(var c in Idle(.73f))yield return c;
        Draw(0);
        bool ClearFrame(Vector3 subject){
            var p=cam.WorldToViewportPoint(subject);
            if(p.z<=cam.nearClipPlane||p.x<.065f||p.x>.935f||p.y<.065f||p.y>.935f)return false;
            Vector3 eye=cam.transform.position,d=subject-eye;
            foreach(var slab in ArchiveSightlineSlabs())
                if(slab.Contains(eye)||slab.IntersectRay(new Ray(eye,d.normalized),out float hit)&&hit<d.magnitude)return false;
            return true;
        }
        Expect(ClearFrame(Ground(KilnTrayPoint(1.69f+.61f*kiln.InsertTime),1.18f)),"live insert has a clear shot of the moving tray");
        Snap("k00-vydej-live");yield return default;
        Expect(kiln.Reveal()&&kiln.Stage==Beat.Intake&&kiln.Talking&&foot==home&&clock==liveClock,
            "skip reveals the same first dialogue, never a gameplay pickup or a movement");
        Draw(0);
        Expect(ClearFrame(Ground(foot,1.1f)),"player is readable past the surveyed façades immediately after the insert");
        LeaveKiln(false);
        var sky=Zlin.Atmosphere.AtmosphereDirector.Active;
        Expect(!KilnActive&&foot==home&&facing==homeFacing&&kilnHidden.Count==0&&!kilnSet.gameObject.activeSelf&&
            (!sky||Math.Abs(sky.ClockHour-before)<.14),"cancel restores position, original sky and scene visibility");

        V oldShortcut=new(128.57f,253.76f),catwalk=new(128.57f,257.54f),wide=new(128.57f,264.85f);
        for(int run=0;run<2;run++){
            if(!StartKiln()){Expect(false,"both routes start from the same public entrance");yield break;}
            if(run==0){
                paused=true;float held=kiln.InsertTime;
                foreach(var c in Idle(.21f))yield return c;
                paused=false;
                Expect(held==kiln.InsertTime,"the insert freezes in pause");
                foreach(var c in Idle(Kotelna.InsertLength+.13f))yield return c;
                Expect(kiln.Stage==Beat.Intake&&kiln.Talking&&foot==home,"natural cut hands back the same controls");
            }else kiln.Reveal();
            kiln.Skip();
            foreach(var c in WalkPath(false,new V(117.95f,250.8f),kilnIntake))yield return c;
            Expect(KilnAt(kilnIntake)&&KilnWalkable(oldShortcut,.33f),"walk through the west mouth to the working conveyor; the low aisle is open");
            for(int i=0;i<620&&kiln.InReach;i++)yield return default;
            foreach(var c in Press())yield return c;
            Expect(kiln.Stage==Beat.Intake&&kiln.Misses==1,"a mistimed pickup can be retried on the next pass");
            if(run==0){
                for(int i=0;i<660&&!kiln.InReach;i++)yield return default;
                Expect(kiln.InReach&&!kiln.Assisted,"waiting for another physical tray pass");
            }else{
                Expect(AssistKiln()&&kiln.InReach,"assistance brings the tray into reach rather than auto-collecting");
                float still=kiln.Rail;
                foreach(var c in Idle(.57f))yield return c;
                Expect(kiln.Rail==still&&kiln.Stage==Beat.Intake,"assistance removes timing pressure");
            }
            Snap("k10-pas-"+run);yield return default;
            foreach(var c in Press())yield return c;
            Expect(kiln.Stage==Beat.Bench&&kiln.Holding,"lift the actual moving tray before carrying");
            if(kiln.Stage!=Beat.Bench)yield break;
            foreach(var c in WalkPath(false,new V(126.33f,251.52f),new V(126.36f,254.76f),kilnBench))yield return c;
            foreach(var c in Press())yield return c;
            Expect(kiln.Closed&&kiln.Talking&&kilnSpill>1.3f&&!KilnWalkable(oldShortcut,.33f)&&KilnWalkable(wide,.59f),
                "Iva takes the main file and the low crossing closes; dry recovery remains open");
            kiln.Skip();
            foreach(var c in Idle(.77f))yield return c;
            Snap("k20-proluka-"+run);yield return default;

            Cargo wanted=run==0?Cargo.House:Cargo.Several;
            V shelf=KilnShelf(wanted);
            foreach(var c in WalkTo(shelf,false,.23f,15))yield return c;
            foreach(var c in Press())yield return c;
            Expect(kiln.Load==wanted&&kiln.Holding,"choose a real crate at its shelf");
            if(kiln.Load!=wanted)yield break;
            if(run==0){
                foreach(var c in Press())yield return c;
                Expect(kiln.Stage==Beat.Pick&&!kiln.Holding,"return a choice to its shelf, without restarting");
                foreach(var c in Press())yield return c;
                Expect(kiln.Load==wanted&&!KilnWalkable(catwalk,KilnRadius),"large load cannot fit the narrow crossing");
                foreach(var c in WalkPath(false,new V(127.53f,264.85f),new V(131.32f,264.85f),new V(136.57f,262.94f),kilnReceiver))yield return c;
            }else{
                Expect(KilnRadius<.4f&&KilnWalkable(catwalk,KilnRadius),"smaller tray can take the shortcut");
                foreach(var c in WalkPath(false,new V(126.83f,257.54f),new V(131.18f,257.54f),kilnReceiver))yield return c;
            }
            Expect(foot.x>135&&KilnAt(kilnReceiver)&&clock==liveClock,"walk the alternate path while carrying; city remains frozen");
            foreach(var c in Press())yield return c;
            Expect(kiln.Stage==Beat.Exit&&!kiln.Holding&&kiln.Current.text.Contains(run==0?"jeden dům":"Tři přehledy"),
                "the recipient names which material was physically saved");
            if(kiln.Stage!=Beat.Exit)yield break;
            Snap("k30-doklady-"+run);yield return default;
            kiln.Skip();
            foreach(var c in WalkTo(kilnExit,false,.27f,12))yield return c;
            foreach(var c in Press())yield return c;
            Expect(!KilnActive&&kiln.LastLoad==wanted&&kilnHidden.Count==0&&!kilnSet.gameObject.activeSelf&&
                walls.Count==wallsBefore&&rides.Count==cars&&crowd.Count==walkers&&
                (!sky||Math.Abs(sky.ClockHour-before)<.14),"real exit records only the played chapter in memory; no ghost scenery or sky change");
            Expect(D(foot,kilnExit)<1.55f&&CheckpointReachable(foot),"finish goes on foot into free roam at the far exit");

            // Re-entry after free roam is explicit; don't move a live player.
            foot=home;facing=homeFacing;SnapView();liveClock=clock;
        }
        Expect(StartKiln(),"completed run remains a replayable option");
        LeaveKiln(false);
        Expect(kiln.LastLoad==Cargo.Several&&!KilnActive,"aborting a replay never erases a prior result");
    }
}
