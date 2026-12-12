using System;
using Zlin.Story;
using Handoff = Zlin.Story.Ranni.Handoff;
using Leg = Zlin.Story.Ranni.Leg;

// dotnet run --project Tools/StoryLab. Pure story logic; -storyCheck covers the actual streets.
static class Program
{
    static int checks;
    static void Check(bool success, string label)
    {
        if (!success) throw new InvalidOperationException(label);
        checks++;
    }

    static void Main()
    {
        var s = new Ranni();
        int runs = 0;
        foreach (var route in new[] { Handoff.FirstStop, Handoff.NextStop, Handoff.Missed })
        foreach (var accept in new[] { false, true })
        foreach (var spill in new[] { 0, 50, 51, 120 })
        foreach (var clues in new[] { false, true })
        {
            s.Start();
            s.WatchBus(80, false);
            Check(s.Goal == Leg.Coffee && !s.TookEnvelope.HasValue && !s.ReadRecipe && !s.ReadBoard, "clean replay");
            s.Skip();
            s.HandOver(); s.Deliver(); s.PickUp(); s.Settle();
            Check(s.Goal == Leg.Coffee && !s.Talking, "no interaction through closed doors");
            s.WatchBus(1, true);
            if (route != Handoff.FirstStop)
            {
                s.WatchBus(1, false);
                Check(s.SecondStop && !s.DoorsOpen && s.Goal == Leg.Coffee, "a second chance");
                s.WatchBus(1, true);
            }
            if (route == Handoff.Missed) s.WatchBus(1, false);
            else s.HandOver();
            Check(s.Coffee == route && s.Goal == Leg.Pickup, "correct father branch");
            s.Skip();
            if (clues) { s.Examine(); s.Skip(); }
            s.PickUp();
            Check(s.Current.speaker.Contains("JINDRA") == (route == Handoff.Missed), "voicemail only after missing both");
            s.Spill(40); // dialogue freezes the cargo
            s.Skip();
            if (clues) { s.Examine(); s.Skip(); }
            Check(s.ReadBoard == clues && s.ReadRecipe == clues, "optional evidence");
            s.Spill(spill);
            Check(s.CoffeeLeft == Math.Max(0, 100 - spill) && s.Tip == (spill > 50 ? 180 : 360), "half-tip boundary");
            s.Deliver(); s.Skip(); s.Next();
            Check(s.Choosing && !s.TookEnvelope.HasValue, "skip stops at a choice");
            s.Answer(accept); s.Answer(!accept);
            Check(s.TookEnvelope == accept && s.Goal == Leg.Home, "exactly one answer");
            s.Skip(); s.Settle();
            bool followup = false;
            while (s.Talking && !s.FinalCard && !s.Choosing)
            {
                followup |= s.Current.text.Contains("Byla tady paní Přikrylová");
                s.Next();
            }
            Check(followup != accept && s.FinalCard, "the envelope reaches the jar either way");
            s.Next();
            Check(!s.Active && !s.Talking && s.Completed, "back to free roam");
            runs++;
        }
        s.Start(true); s.Skip();
        Check(s.SecondStop, "late start follows line 6");
        s.WatchBus(56, false);
        Check(s.Coffee == Handoff.Missed, "stalled traffic cannot block progression");
        s.PickUp(); s.Cancel();
        Check(!s.Talking && !s.Active && !s.Completed, "cancel mid-conversation");
        Console.WriteLine($"RANNI LOGIC PASS: {runs} runs, {checks} checks");
        OdvozLab.Run();
        BarumkaLab.Run();
        NocniLab.Run();
        MyckaLab.Run();
        KotelnaLab.Run();
    }
}
