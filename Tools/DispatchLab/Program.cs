using System.Security.Cryptography;
using System;
using System.IO;
using System.Linq;
using Zlin.Dispatch;
using Zlin.Story;

int checks=0;
void Need(bool condition,string label){
    if(!condition)throw new InvalidOperationException(label);
    checks++;
}
// Make the sandbox root unique. The real game and its PlayerPrefs are never loaded.
string directory=Directory.CreateTempSubdirectory("zlin-dispatch-").FullName;
try{
    var store=new ShiftStore(Path.Combine(directory,"Dispecink"));
    string Slot(int n)=>Path.Combine(directory,"Dispecink",$"smena-{n+1}.zls");
    var progress=StoryTrail.Pack(true,true,true,2,1,2,1);
    var cp=new ShiftCheckpoint(DateTime.UtcNow.Ticks,-13.4f,36.1f,124,20.095f,15,progress);
    var empty=store.Read(0);
    Need(empty.state==SlotStatus.Empty,"a missing directory is an empty slot");
    Need(store.Write(0,empty,cp,false,out _),"first save creates directories safely");
    byte[] original=File.ReadAllBytes(Slot(0));
    var ready=store.Read(0);
    Need(ready.state==SlotStatus.Ready&&ready.checkpoint.x==cp.x&&ready.checkpoint.z==cp.z
        &&ready.checkpoint.hour==cp.hour&&ready.checkpoint.heading==cp.heading&&ready.checkpoint.utc==cp.utc,"pose/time round trip losslessly");
    var saved=ready.checkpoint;
    Need(saved.trail.Journey&&saved.trail.OdvozDone&&saved.trail.Programme&&saved.trail.Barumka==2&&
        saved.trail.Mycka==1&&saved.trail.Nocni==2&&saved.trail.Kotelna==1&&saved.trail.Seen(saved.RanniDone)==63,
        "campaign and six completed steps retain actual decisions");
    byte[] Legacy(byte memory){
        var body=original[..31];
        body[4]=1;body[5]=0;body[30]=memory;
        return body.Concat(SHA256.HashData(body)).ToArray();
    }
    var old=Legacy(13);
    File.WriteAllBytes(Slot(1),old);
    var v1=store.Read(1);
    Need(v1.state==SlotStatus.Ready&&v1.checkpoint.RanniDone&&v1.checkpoint.Envelope==false&&
        v1.checkpoint.trail.Journey&&v1.checkpoint.trail.Seen(true)==1&&old.SequenceEqual(File.ReadAllBytes(Slot(1))),
        "legacy completed save reads unchanged, restores Ranní, recommends Odvoz");
    File.WriteAllBytes(Slot(2),Legacy(0));
    var loose=store.Read(2);
    Need(loose.state==SlotStatus.Ready&&!loose.checkpoint.trail.Journey&&!loose.checkpoint.RanniDone,
        "legacy exploration remains a guide-less exploration save");
    var brokenV2=original[..33];
    brokenV2[31]=2;brokenV2[32]=0; // programme flag without finishing Odvoz
    File.WriteAllBytes(Slot(2),brokenV2.Concat(SHA256.HashData(brokenV2)).ToArray());
    Need(store.Read(2).state==SlotStatus.Broken,"valid digest cannot legitimise impossible progress");
    Need(store.Read(0).checkpoint.trail.bits==progress.bits&&store.Read(1).checkpoint.trail.Seen(true)==1,
        "unrelated slots retain independent progress");
    var story=new Ranni();
    story.Start();
    story.RestoreCheckpoint(saved.RanniDone,saved.Envelope,saved.Recipe,saved.Board);
    Need(!story.Active&&!story.Talking&&story.Completed&&story.TookEnvelope==true&&story.ReadBoard&&story.ReadRecipe,
        "completed choice, recipe and board, no unfinished conversation");
    story.RestoreCheckpoint(false,null,false,false);
    Need(!story.Completed&&story.TookEnvelope==null&&!story.ReadBoard&&!story.ReadRecipe,"new shift has no story memory");
    Need(!store.Write(0,ready,cp,false,out _)&&original.SequenceEqual(File.ReadAllBytes(Slot(0))),"no overwrite without confirmation");
    Need(!store.Write(0,empty,cp,false,out _)&&original.SequenceEqual(File.ReadAllBytes(Slot(0))),"racing new save cannot replace a filled slot");
    var nan=new ShiftCheckpoint(cp.utc,float.NaN,36.1f,124,20.095f,0);
    Need(!store.Write(1,store.Read(1),nan,false,out _),"invalid coordinates never written");
    var badTrail=new ShiftCheckpoint(cp.utc,0,0,180,4,0,new StoryTrail(3<<2));
    Need(!store.Write(1,store.Read(1),badTrail,true,out _),"reject impossible completed choice even with explicit overwrite");
    var badMemory=new ShiftCheckpoint(cp.utc,0,0,180,4,14);
    Need(!store.Write(1,store.Read(1),badMemory,false,out _),"reject incomplete story memory");
    var now=new ShiftCheckpoint(cp.utc+1,-13.2f,36.1f,220,3.2f,13);
    Need(store.Write(0,ready,now,true,out _),"overwrite atomically only with confirmation");
    Need(store.Read(0).checkpoint.x==now.x,"slot updates after replacement");
    Need(Directory.GetFiles(Path.GetDirectoryName(Slot(0))!,"*.bak").Single() is string previous
        &&original.SequenceEqual(File.ReadAllBytes(previous)),"exact original remains as a versioned backup");
    Need(!store.Write(0,ready,cp,true,out _),"revision change invalidates earlier overwrite confirmation");

    File.WriteAllBytes(Slot(1),original[..18]);
    Need(store.Read(1).state==SlotStatus.Broken,"truncation rejected");
    byte[] flipped=(byte[])original.Clone();flipped[17]^=0x40;
    File.WriteAllBytes(Slot(1),flipped);
    Need(store.Read(1).state==SlotStatus.Broken,"checksum detects bit rot");
    byte[] newer=(byte[])original.Clone();newer[4]=77;
    File.WriteAllBytes(Slot(2),newer);
    var unsupported=store.Read(2);
    Need(unsupported.state==SlotStatus.Newer,"unrecognized schema distinguished from corrupt");
    Need(!store.Write(2,unsupported,cp,false,out _)&&newer.SequenceEqual(File.ReadAllBytes(Slot(2))),
        "unsupported files never auto-migrate or disappear");
    Need(store.Write(2,unsupported,cp,true,out _)&&Directory.GetFiles(Path.GetDirectoryName(Slot(2))!,"smena-3.*.bak")
        .Any(p=>newer.SequenceEqual(File.ReadAllBytes(p))),"confirmed replacement preserves unsupported bytes too");
    Need(!Directory.GetFiles(Path.GetDirectoryName(Slot(0))!,"*.tmp").Any(),"success and race leave no temporary files");
    Need(ShiftStore.SafeGain(float.NaN,.85f)==.85f&&ShiftStore.SafeGain(float.NegativeInfinity,.9f)==.9f,"NaN and infinities fall back");
    Need(ShiftStore.SafeGain(-4,.85f)==0&&ShiftStore.SafeGain(9,.85f)==1&&ShiftStore.SafeGain(.25f,.85f)==.25f,
        "finite gain clamped and ordinary prefs preserved");
    Need(ShiftStore.SafeSwitch(-9,0)==0&&ShiftStore.SafeSwitch(3,-1)==-1&&ShiftStore.SafeSwitch(1,0)==1,
        "switches accept only known values");
    Console.WriteLine($"DISPATCH LAB PASS {checks} checks");
}finally{
    Directory.Delete(directory,true);
}
