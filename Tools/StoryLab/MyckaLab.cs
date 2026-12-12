using System;
using Zlin.Story;
using Phase=Zlin.Story.Mycka.Beat;
using Reader=Zlin.Story.Mycka.Recipient;

internal static class MyckaLab
{
    static int checks;
    static void Check(bool success, string why)
    {
        if (!success) throw new InvalidOperationException(why);
        checks++;
    }

    public static void Run()
    {
        var m = new Mycka();
        int runs = 0;
        foreach (var rally in new[] { Barumka.Answer.None, Barumka.Answer.Call, Barumka.Answer.Text })
        foreach (var reader in new[] { Reader.Patrik, Reader.Jindra })
        foreach (bool assist in new[] { false, true })
        foreach (bool closeBoard in new[] { false, true })
        {
            runs++;
            Check(m.Begin(rally)&&!m.Enter()&&!m.TakeFolder()&&!m.Begin(rally),"arrive once and listen");
            m.Skip();
            Check(m.Enter()&&!m.Compare(),"need actual folder");
            m.Skip();
            Check(m.TakeFolder()&&m.HasFolder&&!m.Compare(),"folder in possession");
            m.Skip();
            Check(m.Compare()&&!m.Compare()&&!m.Check()&&m.Attempts==1,"wrong list leaves the alignment open");
            for (int candidate=0; candidate<3; candidate++)
            {
                m.Inspect(candidate);
                m.Slide(-1); m.Slide(-1); Check(m.Offset == -1, "left clamp");
                Check(m.Rubbing!=Mycka.PaperMask, "not a match at minus one");
                m.Slide(1); Check(m.Rubbing!=Mycka.PaperMask, "not a match in centre");
                m.Slide(1);
                Check((m.Rubbing==Mycka.PaperMask)==(candidate==1), "one valid combination among all nine");
                m.Slide(1); Check(m.Offset==1, "right clamp");
            }
            if (closeBoard)
            {
                m.BackFromTable();
                Check(!m.Check() && m.Compare() && m.Attempts == 1, "reopen without losing progress");
            }
            if (assist) { m.AskIva(); Check(m.Help,"guidance available without penalty"); }
            else { m.Inspect(1); m.Slide(1); }
            Check(m.Check()&&!m.Comparing&&!m.Choose(reader)&&m.Stage==Phase.Proof,"match and step away for proof");
            Check(m.FindProof()&&!m.FindProof()&&!m.Choose(reader),"read matched proof");
            m.Skip();
            Check(m.Choose(reader)&&!m.Choose(reader)&&!m.Finish(),"one first recipient");
            Check(m.Send()&&m.Current.speaker==(reader==Reader.Patrik?"PATRIK":"JINDRA   /   TELEFON"),"branch scene");
            m.Skip();
            Check(m.Finish()&&!m.Active&&m.LastRecipient==reader,"no SAVE file change needed");
            var n=new Nocni();
            n.Begin(rally,m.LastRecipient);n.Next();
            Check(n.Current.text.Contains(reader==Reader.Patrik?"jako první":"že jich je osm"),"continuity is visible in Noční");
        }
        var previous=m.LastRecipient;
        m.Begin(Barumka.Answer.None); m.Skip(); m.Enter(); m.Cancel();
        Check(!m.Active&&!m.Comparing&&!m.Talking&&m.LastRecipient==previous,"abort never rewrites completed result");
        Console.WriteLine($"MYCKA LOGIC PASS: {runs} runs, {checks} checks");
    }
}
