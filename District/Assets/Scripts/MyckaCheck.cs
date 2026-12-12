using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
using WashBeat=Zlin.Story.Mycka.Beat;
using WashTo=Zlin.Story.Mycka.Recipient;

public partial class District {
    bool archiveCheck;

    static List<Bounds> ArchiveSightlineSlabs(){
        // Absolute roof elevations from the real survey tile. The regular
        // Follow obstacle list uses relative heights, not world bounds.
        using var tile=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("North").bytes));
        if(tile.ReadInt32()!=0x31304c5a)throw new InvalidDataException("Myčka: invalid survey tile");
        int x0=tile.ReadInt32(),z0=tile.ReadInt32(),x1=tile.ReadInt32(),z1=tile.ReadInt32();
        tile.BaseStream.Position+=4L*((x1-x0)/4+1)*((z1-z0)/4+1);
        var slabs=new List<Bounds>(2);
        for(int count=tile.ReadInt32();count>0;count--){
            int id=tile.ReadInt32();float roofY=tile.ReadSingle();tile.ReadInt32();
            var ring=ReadSurveyPoints(tile);
            int corners=tile.ReadInt32();
            tile.BaseStream.Position+=8L*corners;
            if(id!=55729311&&id!=55729309)continue; // the paired buildings 14 and 15
            var lo=new Vector3(float.MaxValue,float.MaxValue,float.MaxValue);
            var hi=new Vector3(float.MinValue,roofY+1.55f,float.MinValue);
            foreach(var p in ring){
                lo.x=Min(lo.x,p.x-.6f);lo.z=Min(lo.z,p.y-.6f);
                lo.y=Min(lo.y,Grade(p.x,p.y)-2.5f);
                hi.x=Max(hi.x,p.x+.6f);hi.z=Max(hi.z,p.y+.6f);
            }
            var bounds=new Bounds();bounds.SetMinMax(lo,hi);slabs.Add(bounds);
        }
        return slabs;
    }

    void ExpectArchiveFrame(List<Bounds> slabs,string stage){
        bool Visible(Vector3 world){
            var view=cam.WorldToViewportPoint(world);
            if(view.z<=cam.nearClipPlane||view.x<.065f||view.x>.935f||view.y<.065f||view.y>.935f)return false;
            Vector3 eye=cam.transform.position,delta=world-eye;
            var line=new Ray(eye,delta.normalized);
            foreach(var slab in slabs)
                if(slab.Contains(eye)||slab.IntersectRay(line,out float distance)&&distance<delta.magnitude)return false;
            return true;
        }
        bool player=Visible(Ground(foot,1.28f)),gate=Visible(Ground(archiveGate,1.72f));
        Vector3 eye=cam.transform.position;
        bool direction=Abs(DeltaAngle(bearing,cam.transform.rotation.eulerAngles.y))<.08f;
        Expect(player&&gate&&direction,$"{stage}: player and doorway in frame, no slab, orbit preserved"+
            $" (player {player}, gate {gate}, eye {eye.x:F2}/{eye.y:F2}/{eye.z:F2}, yaw {bearing:F1})");
    }

    IEnumerable<Controls> ArchiveScript(){
        Expect(!StartArchive(),"the wash inspection does not start elsewhere");
        var slabs=ArchiveSightlineSlabs();
        Expect(slabs.Count==2,"loaded both measured courtyard façades for sightline checks");
        // A real -mycka launch enters via ArriveAtArchiveDemo. Reproduce the
        // worst first Draw(0) of quickly pressing Y, before any camera easing.
        orbit=desiredOrbit=0;zoom=25.9f;magnification=1;overhead=0;
        ArriveAtArchiveDemo();
        Draw(0);ExpectArchiveFrame(slabs,"launch");
        Expect(CheckpointReachable(foot)&&ArchiveSiteReady(),"entire temporary venue fits actual static geometry");
        V home=foot;
        var normal=ride;
        int cars=rides.Count,agents=crowd.Count,wallCount=walls.Count;
        if(!StartArchive()){Expect(false,"stand accepts Y");yield break;}
        double before=archiveOldHour;float baseClock=clock;
        Expect(!ServiceCanStart&&!RallyCanStart&&!TakeoversAllowed&&!GalleryAllowed&&!PassportAllowed&&SaveRestriction()!=null,
            "no competing activity, vehicle theft or save in replay");
        Draw(0);ExpectArchiveFrame(slabs,"first Y before settling");
        Snap("w00-entry");yield return default;
        // Turning the camera should not hand input over to a fixed cutscene.
        orbit=desiredOrbit=167;magnification=1.35f;
        Draw(0);ExpectArchiveFrame(slabs,"entry turned toward 15");
        orbit=desiredOrbit=0;magnification=1;
        LeaveArchive(false);
        Expect(!ArchiveActive&&foot==home&&clock==baseClock&&walls.Count==wallCount&&ride==normal&&archiveHidden.Count==0,
            "cancel restores location, atmosphere and physics registries");
        var afterCancel=Zlin.Atmosphere.AtmosphereDirector.Active;
        if(afterCancel)Expect(Math.Abs(afterCancel.ClockHour-before)<.14,"cancel restores original lighting");
        Draw(0);ExpectArchiveFrame(slabs,"first frame back from cancel");
        foreach(var c in Idle(.24f))yield return c;
        Draw(0);ExpectArchiveFrame(slabs,"blending back to normal after cancel");
        foreach(var c in Idle(.41f))yield return c;
        Draw(0);
        Expect(archiveEntryView==0&&Abs(DeltaAngle(tilt,cam.transform.rotation.eulerAngles.x))<.08f,
            "cancel hands camera back to roaming follow");

        // A regular walking approach, with time and camera smoothing active,
        // reaches the same entrance. Don't teleport into the trigger zone.
        foot=archiveEntry+new V(-6,1.17f);SnapView();
        Expect(!ArchiveCanStart,"walking test starts outside interaction range");
        foreach(var c in WalkTo(archiveEntry,false,.27f,10))yield return c;
        home=foot;baseClock=clock;
        for(int run=0;run<2;run++){
            if(!StartArchive()){Expect(false,"can replay without changing the square");yield break;}
            Draw(0);ExpectArchiveFrame(slabs,run==0?"Y after walking up":"Y on replay");
            if(run==0){Snap("w01-walk-in");yield return default;}
            archive.Skip();
            foreach(var c in WalkTo(archiveGate,false,.31f,10))yield return c;
            foreach(var c in Press())yield return c;
            Expect(archive.Stage==WashBeat.Folder,"arrive through the physical bay opening");
            // Hold the opening shot through the action and ensure the first
            // ease back toward Follow keeps the hero and doorway readable.
            Draw(0);ExpectArchiveFrame(slabs,"first frame through the doorway");
            archive.Skip();
            foreach(var c in WalkTo(archiveFolder,false,.31f,10))yield return c;
            foreach(var c in Press())yield return c;
            Expect(archive.HasFolder&&archive.Stage==WashBeat.Align,"carry the actual clean copy");
            archive.Skip();
            foreach(var c in WalkPath(false,new V(166.9f,258.53f),new V(169.1f,259.34f),archiveCompare))
                yield return c;
            foreach(var c in Press())yield return c;
            Expect(archive.Comparing,"play the contact sheet at the task lamp");
            if(!archive.Comparing)yield break;
            Expect(!ArchiveAccept()&&archive.Attempts==1&&archive.Comparing,"mismatched paper fails without loss");
            V stand=foot;
            for(int i=0;i<34;i++)yield return new Controls{axes=new(1,1)};
            Expect(foot==stand&&clock==baseClock,"table does not move the camera target or live city");
            archive.BackFromTable();
            foreach(var c in Press())yield return c;
            Expect(archive.Comparing&&archive.Attempts==1,"back away then reconvene without losing the folder");
            if(run==0){
                archive.Inspect(1);
                archive.Slide(1);
                Expect(archive.Rubbing==Zlin.Story.Mycka.PaperMask,"both hand-aligned marks fit");
            }else{
                archive.AskIva();
                Expect(archive.Help,"accessible inspection assistance");
            }
            Snap("w1"+run+"-rubbing");yield return default;
            Expect(ArchiveAccept()&&archive.Stage==WashBeat.Proof&&archivePulse>2f,
                "correct impression reveals the physical second goal");
            if(archive.Stage!=WashBeat.Proof)yield break;
            paused=true;float held=archivePulse;
            foreach(var c in Idle(.21f))yield return c;
            Expect(held==archivePulse,"pause holds the stopped machine");
            paused=false;
            Snap("w2"+run+"-wash");yield return default;
            bool filmedCurtain=false;
            foreach(var c in WalkPath(false,new V(177.71f,259.8f),new V(177.71f,262.91f),archiveProof)){
                if(!filmedCurtain&&archivePulse<1.10f){
                    filmedCurtain=true;Snap("w4"+run+"-curtain");
                }
                yield return c;
            }
            foreach(var c in Press())yield return c;
            Expect(archive.HasProof&&archive.Talking&&archive.Stage==WashBeat.Decide,
                "proof is picked up at the verified record station");
            archive.Skip();
            Expect(ArchiveChoose(run==0),"select first recipient");
            if(run==0){
                foreach(var c in WalkPath(false,new V(180.43f,260.3f),new V(181.15f,253.55f),archivePatrik))
                    yield return c;
            }else
                foreach(var c in WalkTo(archivePhone,false,.29f,10))yield return c;
            foreach(var c in Press())yield return c;
            Expect(archive.Stage==WashBeat.Exit&&archive.Current.speaker==(run==0?"PATRIK":"JINDRA   /   TELEFON"),
                "first reader has a different scene in a different part of the room");
            if(archive.Stage!=WashBeat.Exit)yield break;
            Snap("w3"+run+"-first-reader");yield return default;
            archive.Skip();
            if(run==0)foreach(var c in WalkPath(false,new V(181.3f,252.95f),archiveWest))yield return c;
            else foreach(var c in WalkPath(false,new V(181.9f,258.69f),archiveEast))yield return c;
            foreach(var c in Press())yield return c;
            Expect(!ArchiveActive&&foot==home&&walls.Count==wallCount&&cars==rides.Count&&agents==crowd.Count&&
                archive.LastRecipient==(run==0?WashTo.Patrik:WashTo.Jindra)&&!archiveSet.gameObject.activeSelf,
                "finish through either exit; exact entry recovered and no ghost objects");
            Expect(clock>=baseClock&&clock<baseClock+.025f,"live shift time did not advance");
            Draw(0);ExpectArchiveFrame(slabs,"first frame back from finish");
            var sky=Zlin.Atmosphere.AtmosphereDirector.Active;
            if(sky)Expect(Math.Abs(sky.ClockHour-archiveOldHour)<.14,"lighting was restored");
            var continuity=new Zlin.Story.Nocni();
            continuity.Begin(Zlin.Story.Barumka.Answer.None,archive.LastRecipient);continuity.Next();
            Expect(continuity.Current.text.Contains(run==0?"Patrikovi sem ty desky":"že jich je osm"),"different line follows into Noční");
            foreach(var c in Idle(.65f))yield return c;
            Draw(0);
            Expect(archiveEntryView==0&&Abs(DeltaAngle(tilt,cam.transform.rotation.eulerAngles.x))<.08f,
                "finish hands camera back to roaming follow");
            baseClock=clock;
        }
    }
}
