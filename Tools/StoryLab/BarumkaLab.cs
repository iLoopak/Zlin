using System;
using Zlin.Story;
using Beat = Zlin.Story.Barumka.Beat;
using Route = Zlin.Story.Barumka.Route;
using Answer = Zlin.Story.Barumka.Answer;

internal static class BarumkaLab
{
    static int checks;
    static void Check(bool success, string label)
    {
        if (!success) throw new InvalidOperationException(label);
        checks++;
    }

    public static void Run()
    {
        var r = new Barumka();
        int runs = 0;
        foreach (var route in new[] { Route.Crowd, Route.Quiet })
        foreach (var reply in new[] { Answer.Call, Answer.Text })
        foreach (bool dance in new[] { false, true })
        foreach (bool nearFirst in new[] { false, true })
        foreach (bool sawProgramme in new[] { false, true })
        {
            runs++;
            Check(r.Begin(sawProgramme) && !r.Begin(false) && !r.TakeMic(), "begin waits for dialogue; cannot re-enter");
            r.Next();
            Check(r.Current.line.Contains("po mostě") == sawProgramme, "programme callback is optional");
            r.Skip();
            Check(r.TakeMic() && r.HeldMic && !r.TakeMic() && !r.Deliver(Route.None), "carry once");
            if (dance)
            {
                Check(r.Dance() && !r.Dance(), "one optional dance");
                r.Step(9);
                Check(r.ReadLength > 0, "dialogue holds gesture");
                r.Skip(); r.Step(2.24f);
                Check(!r.Deliver(route), "finish gesture first");
                r.Step(.02f);
            }
            Check(r.Deliver(route) && !r.HeldMic && r.Approach == route && !r.Watch(), "handover from either side");
            Check(r.Current.speaker == (route == Route.Crowd ? "RÁDIO DŘEVNICE" : "ZVUKAŘKA"), "different route gets different first-hand report");
            r.Skip();
            Check(r.Watch() && !r.Watch() && !r.Listen(true), "one demonstration");
            int mask = 0;
            for (int i = 0; i < 90 * 8 && r.Stage == Beat.Run; i++)
            {
                if (r.Pass >= 0)
                {
                    mask |= 1 << r.Pass;
                    Check(r.PassTime >= 0 && r.PassTime < Barumka.PassLength, "audio range");
                }
                r.Step(1f / 90);
            }
            Check(mask == 3 && r.Stage == Beat.Listen && r.Pass == -1, "two passes, no active car after run");
            Check(r.Monitor == (route == Route.Quiet), "arrival side preselects track");
            r.Skip();
            Check(!r.Compare() && r.Listen(nearFirst) && !r.Listen(!nearFirst), "cannot switch before reading");
            Check(r.Current.line.Contains("Kudlově") == nearFirst && r.Monitor == nearFirst, "caption and monitor agree");
            r.Skip();
            Check(!r.Compare() && !r.Respond(reply), "comparison not guessable");
            Check(r.Listen(!nearFirst), "other track");
            r.Skip();
            Check(r.Compare() && !r.Monitor && r.Stage == Beat.Response, "response opens only after both tracks");
            Check(r.Respond(reply) && !r.Respond(reply) && !r.Finish(), "read the actual response");
            r.Skip();
            Check(r.Finish() && !r.Active && r.LastReply == reply && r.Pass == -1, "return leaves only the last answer");
        }
        var remembered = r.LastReply;
        r.Begin(false); r.Close();
        Check(!r.Active && !r.Talking && r.LastReply == remembered, "cancel a replay without losing the previous result");
        Console.WriteLine($"BARUMKA LOGIC PASS: {runs} runs, {checks} checks");
    }
}
