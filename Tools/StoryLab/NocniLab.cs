using System;
using Zlin.Story;
using Phase=Zlin.Story.Nocni.Beat;
using Memory=Zlin.Story.Nocni.Memory;
using Receipt=Zlin.Story.Nocni.Receipt;

internal static class NocniLab
{
    static int checks;
    static void Check(bool success, string label)
    {
        if (!success) throw new InvalidOperationException(label);
        checks++;
    }

    public static void Run()
    {
        var n = new Nocni();
        int runs = 0;
        foreach (var rally in new[] { Barumka.Answer.None, Barumka.Answer.Call, Barumka.Answer.Text })
        foreach (var question in new[] { Memory.Height, Memory.Picture })
        foreach (var receipt in new[] { Receipt.AtAtlas, Receipt.ThroughIva })
        foreach (bool assist in new[] { false, true })
        {
            runs++;
            Check(n.Begin(rally)&&!n.Aboard&&!n.Begin(rally)&&!n.Board(), "no duplicate visit or automatic boarding");
            n.Next();n.Next();
            Check((rally==Barumka.Answer.None)==(n.Current.who=="JINDRA"), "optional continuity from Barumka");
            n.Skip();
            Check(n.Board()&&n.Aboard&&n.Stage==Phase.Rear&&!n.PickUp(), "boarding, then listen");
            n.Skip();
            Check(!n.AtCab()&&n.PickUp()&&!n.PickUp()&&n.HasCopy, "paper is needed exactly once");
            n.Skip();
            Check(n.AtCab()&&!n.Ask(question), "the tone choice doesn't skip the cab reply");
            n.Skip();
            Check(n.Ask(question)&&n.Approach==question&&!n.Ask(question), "different confrontation line");
            Check(n.Current.text.Contains("dva metry")== (question==Memory.Height),"height and photograph differ");
            Check(!n.Outage(), "do not cut off the confession");
            n.Skip();
            Check(n.Outage()&&n.Stage==Phase.Test,"moving route hands over to a recoverable signal");
            n.Step(.64f);
            Check(n.Needle==0&&n.Signal()==Nocni.Tap.Ignored, "hold pulse under the dialogue");
            n.Skip();
            Check(n.Signal()==Nocni.Tap.Early&&n.Misses==1&&n.Pulses==0,"miss is recoverable");
            if(assist)Check(n.Assist()&&!n.Assist()&&n.Helped,"father helps with no punishment");
            else{
                n.Step(.60f);
                Check(n.Signal()==Nocni.Tap.Read&&n.Pulses==1&&n.Stage==Phase.Test,"first window");
                n.Step(.91f);
                Check(n.Signal()==Nocni.Tap.Read&&n.Pulses==2&&!n.Helped,"second window");
            }
            Check(n.Stage==Phase.Out&&!n.Arrive(),"hold the arrival lines");
            n.Skip();
            Check(n.Arrive()&&!n.Alight(),"doors not usable under dialogue");
            n.Skip();
            Check(n.Alight()&&!n.Aboard&&n.HasCopy&&!n.Deliver(Receipt.None),"alight with evidence");
            Check(n.Deliver(receipt)&&!n.Deliver(receipt)&&!n.Finish(),"two exclusive documented handovers");
            n.Skip();
            Check(n.Finish()&&!n.Active&&n.LastHandover==receipt&&n.HasCopy,"copy survives both choices");
        }
        var previous=n.LastHandover;
        n.Begin(Barumka.Answer.None);n.Cancel();
        Check(!n.Aboard&&!n.Active&&!n.Speaking&&n.LastHandover==previous,"abort does not overwrite completed result");
        Console.WriteLine($"NOCNI LOGIC PASS: {runs} runs, {checks} checks");
    }
}
