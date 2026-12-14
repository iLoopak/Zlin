using System;
using Zlin.Story;
using Beat=Zlin.Story.Kotelna.Beat;
using Cargo=Zlin.Story.Kotelna.Cargo;
using Lift=Zlin.Story.Kotelna.Lift;
using Receipt=Zlin.Story.Nocni.Receipt;

internal static class KotelnaLab
{
    static int checks;
    static void Check(bool success, string why)
    {
        if (!success) throw new InvalidOperationException(why);
        checks++;
    }

    public static void Run()
    {
        var s=new Kotelna();
        int runs=0;
        foreach(var receipt in new[]{Receipt.None,Receipt.AtAtlas,Receipt.ThroughIva})
        foreach(var choice in new[]{Cargo.House,Cargo.Several})
        foreach(bool skip in new[]{true,false})
        foreach(bool assist in new[]{true,false})
        foreach(bool reconsider in new[]{true,false})
        {
            Cargo previous=s.LastLoad;
            Check(s.Begin(receipt)&&!s.Begin(receipt)&&s.Intro&&!s.Talking&&s.Catch()==Lift.Invalid&&!s.Finish(),"insert owns start only");
            if(skip)Check(s.Reveal(),"available skip");
            else {
                for(int i=0;i<500&&s.Intro;i++)s.Tick(1/90f);
                Check(!s.Intro&&s.InsertTime==Kotelna.InsertLength,"insert runs to the same point");
            }
            Check(s.Stage==Beat.Intake&&s.Talking&&!s.Holding&&!s.Reveal(),"identical live controls, dialogue does not advance on skip");
            string phrase=receipt==Receipt.AtAtlas?"od vrátné":receipt==Receipt.ThroughIva?"jsem sepsala":"pustili";
            Check(s.Current.text.Contains(phrase),"uses real handover choice or independent recap");
            s.Tick(80);Check(s.Rail==0&&s.Catch()==Lift.Invalid,"dialogue does not consume your turn");
            s.Skip();
            Check(s.Catch()==Lift.Miss&&s.Misses==1&&s.Active&&!s.HandTray(),"miss remains retryable");
            s.Tick(Kotelna.Lap*5+.72f);
            Check(s.Active&&!s.InReach&&s.Catch()==Lift.Miss,"no cutoff or time penalty");
            if(assist) {
                Check(s.HoldTray()&&s.InReach&&s.Assisted,"assistance has physical pickup window");
                float phase=s.Rail;s.Tick(90);Check(s.Rail==phase,"assistance holds as long as needed");
            } else {
                for(int i=0;i<650&&!s.InReach;i++)s.Tick(1/90f);
                Check(s.InReach&&!s.Assisted,"unassisted window always returns");
            }
            Check(s.Catch()==Lift.Taken&&s.Holding&&s.Stage==Beat.Bench&&s.Catch()==Lift.Invalid,"only one catch");
            Check(s.HandTray()&&s.Closed&&!s.Holding&&!s.Pick(choice),"Iva takes the main file and closes the lower route");
            s.Skip();
            Check(s.Pick(choice)&&s.Holding&&!s.Pick(Cargo.House)&&!s.Finish(),"pick up exactly one optional cargo");
            if(reconsider){
                Check(s.PutBack()&&s.Closed&&s.Load==Cargo.None&&!s.Holding,"put back without losing main proof or opening wet path");
                s.Pick(choice);
            }
            Check(s.Deliver()&&s.Stage==Beat.Exit&&!s.Holding&&s.LastLoad==previous,"delivery must actually occur before storing the outcome");
            Check(s.Current.text.Contains(choice==Cargo.House?"jeden dům":"Tři přehledy"),"different outcome at the exit");
            Check(!s.Finish(),"conclusion waits for the current page");s.Next();
            Check(s.Current.who.StartsWith("ŽANKA"),"Žanka opens her own workspace in either branch");
            s.Skip();
            Check(s.Finish()&&!s.Active&&s.LastLoad==choice&&!s.Finish(),"complete once");
            runs++;
        }
        var keep=s.LastLoad;
        Check(s.Begin(Receipt.AtAtlas)&&s.Reveal(),"replay is optional");
        s.Cancel();
        Check(s.LastLoad==keep&&!s.Active&&!s.Talking&&!s.Closed,"abort preserves completed result but resets the set");
        Console.WriteLine($"KOTELNA LOGIC PASS: {runs} runs, {checks} checks");
    }
}
