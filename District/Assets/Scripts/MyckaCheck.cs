using System;
using System.Collections.Generic;
using V=UnityEngine.Vector2;
using WashBeat=Zlin.Story.Mycka.Beat;
using WashTo=Zlin.Story.Mycka.Recipient;

public partial class District {
    bool archiveCheck;

    IEnumerable<Controls> ArchiveScript(){
        Expect(!StartArchive(),"the wash inspection does not start elsewhere");
        // Test harness puts the existing player where -mycka enters.
        foot=archiveEntry;facing=94;SnapView();
        Expect(CheckpointReachable(foot)&&ArchiveSiteReady(),"entire temporary venue fits actual static geometry");
        V home=foot;
        var normal=ride;
        int cars=rides.Count,agents=crowd.Count,wallCount=walls.Count;
        if(!StartArchive()){Expect(false,"stand accepts Y");yield break;}
        double before=archiveOldHour;float baseClock=clock;
        Expect(!ServiceCanStart&&!RallyCanStart&&!TakeoversAllowed&&!GalleryAllowed&&!PassportAllowed&&SaveRestriction()!=null,
            "no competing activity, vehicle theft or save in replay");
        Snap("w00-entry");yield return default;
        LeaveArchive(false);
        Expect(!ArchiveActive&&foot==home&&clock==baseClock&&walls.Count==wallCount&&ride==normal&&archiveHidden.Count==0,
            "cancel restores location, atmosphere and physics registries");

        for(int run=0;run<2;run++){
            if(!StartArchive()){Expect(false,"can replay without changing the square");yield break;}
            archive.Skip();
            foreach(var c in WalkTo(archiveGate,false,.31f,10))yield return c;
            foreach(var c in Press())yield return c;
            Expect(archive.Stage==WashBeat.Folder,"arrive through the physical bay opening");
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
            baseClock=clock;
            var sky=Zlin.Atmosphere.AtmosphereDirector.Active;
            if(sky)Expect(Math.Abs(sky.ClockHour-before)<.14,"lighting was restored");
            var continuity=new Zlin.Story.Nocni();
            continuity.Begin(Zlin.Story.Barumka.Answer.None,archive.LastRecipient);continuity.Next();
            Expect(continuity.Current.text.Contains(run==0?"Patrikovi sem ty desky":"že jich je osm"),"different line follows into Noční");
        }
    }
}
