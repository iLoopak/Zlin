using System;
using Zlin.Story;
using Fare = Zlin.Story.Odvoz.Client;
using Night = Zlin.Story.Odvoz.Leg;

internal static class OdvozLab
{
    static int checks;
    static void Check(bool success, string why)
    {
        if (!success) throw new InvalidOperationException(why);
        checks++;
    }

    static string Read(Odvoz s)
    {
        string lines = "";
        while (s.Talking && !s.Choosing && !s.FinalCard)
        {
            lines += s.Current.text + "\n";
            s.Next();
        }
        return lines;
    }

    public static void Run()
    {
        var s = new Odvoz();
        int runs = 0;
        foreach (bool date in new[] { false, true })
        foreach (bool rest in new[] { false, true })
        foreach (int shock in new[] { 0, 25, 26, 50, 150 })
        foreach (bool restore in new[] { false, true })
        foreach (bool name in new[] { false, true })
        foreach (bool retry in new[] { false, true })
        {
            runs++;
            s.Start(); s.Skip(); s.Next(); s.Board(); s.Start();
            Check(s.Invitation && s.Paid == 0 && !s.Settled && !s.CoffeeTogether.HasValue, "skip stops at invitation");
            s.Reply(date); s.Reply(!date);
            string invitation = Read(s);
            Check(s.Goal == Night.Meet && s.CoffeeTogether == date, "date or friends, exactly once");
            Check(invitation.Contains("jestli se takhle díváš") == date &&
                invitation.Contains("můžeš dívat taky") == date &&
                invitation.Contains("platíš každopádně ty") == !date,
                "flirt only after accepting; friends still have the coffee");
            s.Meet(); s.Board(); s.Adjust();
            Check(s.Goal == Night.Board && !s.CanDrive, "finish the conversation first");
            s.Skip(); s.Board(); s.Adjust(); s.Drive(5, 50, false, 40);
            Check(s.Goal == Night.Seat && s.Notch == 1 && s.Metres == 0 && s.Comfort == 100, "one click is not enough");
            s.Adjust(); s.Drive(3, 35, false, shock);
            Check(s.WantsRest && s.NeedsRest == (shock >= 50), "request before the garage");
            s.Drive(1.48f, 0, true, 0);
            Check(!s.StoppedForVlasta, "no early stop");
            if (rest || s.NeedsRest) s.Drive(.04f, 0, true, 0);
            s.Drive(6, 90, false, 0);
            s.Park();
            string office = Read(s);
            Check(office.Contains("četla jména") && office.Contains("druhou půlku") == (rest && shock < 50),
                "common clue, optional quieter confession");
            if (restore) s.Restore();
            s.Leave(); s.Leave(); s.Skip();
            Check(s.VlastaFare == (shock <= 25 ? 380 : 300) && s.ReturnedSeat == restore && s.Rider == Fare.Barina,
                "Vlasta paid once, optional white mark");
            s.Meet(); s.Skip(); s.Board(); s.Adjust(); s.Drive(2, 20, false, 60); s.Park();
            Check(s.NeedsRest && !s.Talking && !s.CanLeave, "phone must be recovered");
            s.Drive(2, 0, true, 0); s.Drive(2, 12, false, 111); s.Park(); s.Skip(); s.Next(); s.Leave();
            Check(s.Choosing && !s.Invitation && !s.Introduced.HasValue, "no automatic reply, only one forced stop");
            s.Reply(name); s.Reply(!name);
            string call = Read(s);
            Check(s.Introduced == name && call.Contains("Až padne Šťastný") && call.Contains("Těší mě") == name, "both branches hear the clue");
            s.Leave();
            Check(!s.CanLeave && s.Goal == Night.Keys, "return preset before handing over");
            s.Restore(); s.Leave(); s.Skip();
            int paid = s.Paid;
            Check(s.Rider == Fare.Patrik && paid == s.VlastaFare + 450, "second fare");
            Check(!s.SawProgramme, "a fresh note");
            if (rest)
            {
                Check(s.ReadProgramme() && !s.ReadProgramme(), "optional rally programme once");
                s.Skip();
            }
            s.Meet(); s.Skip(); s.Board(); s.Skip();
            Check(s.CanDrive && s.Notch == Odvoz.Driver, "no third click");
            if (retry)
            {
                s.Wreck(); s.Park();
                Check(s.Goal == Night.Wreck && !s.CanDrive, "no handover in a wreck");
                s.Retry();
                Check(s.Rider == Fare.Patrik && s.Paid == paid && s.Introduced == name && s.CoffeeTogether == date,
                    "checkpoint preserves earlier decisions and payments");
                s.Meet(); s.Skip(); s.Board(); s.Skip();
            }
            s.Drive(40, 0, true, 0); s.Park();
            Check(s.Tail > 0 && s.Goal == Night.Road, "idling is not an escape");
            s.Drive(8, 92, false, 0); s.Park(); s.Skip(); s.Leave();
            Check(s.Notch != Odvoz.Driver && s.Goal == Night.Exchange, "Patrik changes seat");
            s.Scrape(); s.Prove(); s.Skip(); s.Prove();
            Check(!s.Settled && s.Goal == Night.Witness, "the player must get back in");
            s.Board(); s.Prove(); s.Prove();
            string last = Read(s);
            Check(s.Settled && s.FinalCard && s.Notch == Odvoz.Driver && last.Contains("Teď už to sedí.") &&
                last.Contains("Přijď pěšky.") == date && s.Paid == paid, "proof, callback and no third fare");
            s.Skip();
            Check(s.FinalCard && s.Current.text.Contains("Patrik   —"), "the receipt waits");
            s.Next();
            Check(!s.Active && !s.Talking, "free roam");
        }
        s.Start(); s.Skip(); s.Cancel(); s.Reply(true);
        Check(!s.Active && !s.Talking && !s.CoffeeTogether.HasValue, "cancel pending invitation");
        s.Start(true); Check(s.Current.text.Contains("schovala"), "accepted envelope from Ranní"); s.Cancel();
        s.Start(false); Check(s.Current.text.Contains("Kmotra"), "refused envelope from Ranní"); s.Cancel();
        Console.WriteLine($"ODVOZ LOGIC PASS: {runs} runs, {checks} checks");
    }
}
