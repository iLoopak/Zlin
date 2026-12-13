using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Zvuk;

static partial class Lab
{
    static bool NewStreetClip(string name) =>
        name.StartsWith("impact.wood.", StringComparison.Ordinal) ||
        name.StartsWith("impact.bin.", StringComparison.Ordinal) ||
        name.StartsWith("impact.fixed.", StringComparison.Ordinal) ||
        name.StartsWith(StreetFoleyMix.RubName + ".", StringComparison.Ordinal) ||
        name == StreetFoleyMix.DoorOpen || name == StreetFoleyMix.DoorClose;

    static void CheckStreet(bool ok, string detail)
    {
        if (!ok) throw new InvalidDataException("Ulice: " + detail);
    }

    static double Energy(Pcm p, double start, double end)
    {
        int to = Math.Min(p.Data.Length, M.N(end));
        double result = 0;
        for (int i = M.N(start); i < to; i++) result += (double)p.Data[i] * p.Data[i];
        return result;
    }

    static double Band(Pcm p, float hz, float q)
    {
        var filtered = Dsp.BpCopy(p.Data, hz, q, 0);
        return Dsp.SumSq(filtered) / Dsp.SumSq(p.Data);
    }

    static double PeakTime(Pcm p)
    {
        int k = 0;
        for (int i = 1; i < p.Data.Length; i++)
            if (Math.Abs(p.Data[i]) > Math.Abs(p.Data[k])) k = i;
        return k / (double)p.Rate;
    }

    static void StreetPreview(string outDir, List<Row> rows)
    {
        var byName = rows.ToDictionary(row => row.Name, row => row.Pcm);
        var added = rows.Where(r => NewStreetClip(r.Name)).Select(r => r.Pcm).ToArray();
        int bytes = added.Sum(p => p.Data.Length * sizeof(float));
        CheckStreet(added.Length == 23 && bytes <= 1.60 * 1024 * 1024, "clip or PCM budget");
        foreach (var p in added)
            CheckStreet(!p.Loop && p.Channels == 1 && p.RefRpm == 0 &&
                p.Data[0] == 0 && Math.Abs(p.Data[^1]) < 1e-6f, p.Name + " spatial one-shot, clean ends");
        foreach (var material in Enum.GetValues<ContactTone>())
        {
            float[] speeds = { .701f, 1.3f, 2.8f, 3.9f, 4.7f, 5.1f, 5.6f, 8, 11, 24 };
            CheckStreet(StreetFoleyMix.Impact(material, .7f, 8, true).Main == null &&
                StreetFoleyMix.Impact(material, float.NaN, 0, true).Main == null, "tiny/invalid contact plays nothing");
            float previous = 0;
            foreach (float speed in speeds)
            {
                var hit = StreetFoleyMix.Impact(material, speed, 0, true);
                CheckStreet(hit.Gain >= previous && hit.Gain <= .91f && hit.Rub == 0 &&
                    hit.Pitch >= .90f && hit.Pitch <= 1.10f, material + " closing-speed response");
                previous = hit.Gain;
                for (int v = 0; v < hit.Variants; v++)
                    CheckStreet(byName.ContainsKey(hit.Main + "." + v), material + " resolves all variants");
            }
            var brush = StreetFoleyMix.Impact(material, 1.2f, 7.5f, true);
            var nudge = StreetFoleyMix.Impact(material, 1.2f, 0, true);
            var heavy = StreetFoleyMix.Impact(material, 10.5f, 8, true);
            CheckStreet(brush.Main == StreetFoleyMix.Family(material, false) && brush.Rub >= .12f &&
                brush.Rub <= .23f && brush.Gain < nudge.Gain && nudge.Rub == 0, material + " glancing impact");
            CheckStreet(heavy.Main == StreetFoleyMix.Family(material, true) && heavy.Rub == 0 &&
                heavy.Gain >= 5 * brush.Gain, material + " head-on impact");
        }
        for (int v = 0; v < StreetFoleyMix.ImpactVariants; v++)
        {
            foreach (bool full in new[] { false, true })
            {
                Pcm Get(ContactTone m) => byName[StreetFoleyMix.Family(m, full) + "." + v];
                var timber = Get(ContactTone.Timber);
                var bin = Get(ContactTone.Bin);
                var fixedSurface = Get(ContactTone.Masonry);
                CheckStreet(Band(fixedSurface, 125, 1.2f) >= 1.8 * Band(timber, 125, 1.2f),
                    "fixed knock retains mass below 200 Hz");
                CheckStreet(Band(timber, 480, .94f) >= 1.8 * Band(fixedSurface, 480, .94f),
                    "bench knock is a woody mid, not just a fainter wall");
                CheckStreet(Band(bin, 1550, .66f) >= 4 * Band(timber, 1550, .66f),
                    "bin rings above the wood");
                double tail(Pcm p) => Energy(p, .074, .22) / Dsp.SumSq(p.Data);
                CheckStreet(tail(bin) > 2 * tail(timber), "bin ring lasts longer than the wood");
            }
        }
        var open = byName[StreetFoleyMix.DoorOpen];
        var close = byName[StreetFoleyMix.DoorClose];
        var legacy = byName["trolley.doors"];
        CheckStreet(PeakTime(legacy) > .85 && PeakTime(open) < .035,
            "old strongest transient was a latch late into opening; new opening is a release");
        CheckStreet(Energy(open, .045, .34) / Dsp.SumSq(open.Data) > .22 &&
            Energy(open, .46, .60) / Dsp.SumSq(open.Data) < .012, "slide in motion, no late opening slam");
        // BusRig.Opening: travel ends at 6.2 - 5.76 = .44 s on open
        // and 1.10 - .59 = .51 s on close. Chime lead is unchanged.
        CheckStreet(Math.Abs(StreetFoleyMix.ChimeLead + PeakTime(close) - 1.31) < .035 &&
            Energy(close, .45, .54) / Dsp.SumSq(close.Data) > .8, "latch is at the physical close");
        CheckStreet(PeakTime(byName["trolley.chime"]) < StreetFoleyMix.ChimeLead,
            "warning leads the door movement");

        var amb = Forge.Make("amb.street");
        float[][] old = RenderStreet(byName, amb, false), next = RenderStreet(byName, amb, true);
        float Headroom(float[][] data) => data.Max(Dsp.Peak);
        double Window(float[][] data, double from, double until)
        {
            double e = 0;
            foreach (var side in data)
                for (int i = M.N(from); i < M.N(until); i++) e += (double)side[i] * side[i];
            return e;
        }
        float ScrapePeak(float[][] data)
        {
            float peak = 0;
            foreach (var side in data)
                for (int i = M.N(.64); i < M.N(.96); i++)
                    peak = Math.Max(peak, Math.Abs(side[i]));
            return peak;
        }
        double scrape = Window(next, .64, .96);
        double crash = Window(next, 5, 5.4);
        double oldScrape = Window(old, .64, .96);
        double peakDrop = 20 * Math.Log10(ScrapePeak(next) / ScrapePeak(old));
        CheckStreet(scrape < oldScrape * .76 && peakDrop < -4f && crash > scrape * 4.2,
            "more contrast in a matched setting, scrape stays below a major hit");
        CheckStreet(Headroom(old) < .98f && Headroom(next) < .71f, "gain staging without normalization/limiter");
        Pcm Pack(string name, float[][] data)
        {
            var interleaved = new float[data[0].Length * 2];
            for (int i = 0; i < data[0].Length; i++)
            {
                interleaved[2 * i] = data[0][i];
                interleaved[2 * i + 1] = data[1][i];
            }
            return new Pcm { Name = name, Rate = Forge.Rate, Channels = 2, Data = interleaved };
        }
        Write(Path.Combine(outDir, "Zlin-Ulice-A-pred.wav"), Pack("A", old), 1);
        Write(Path.Combine(outDir, "Zlin-Ulice-B-po.wav"), Pack("B", next), 1);
        Console.WriteLine($"STREET PASS {added.Length} clips, {bytes / 1048576.0:F2} MiB, six contact palettes, no glancing crash");
        Console.WriteLine($"STREET door peaks open {PeakTime(open):F3}s / shut {PeakTime(close):F3}s / old {PeakTime(legacy):F3}s; compare .44/.51s visual moves");
        Console.WriteLine($"STREET dry A/B no limiter: scrape peak {peakDrop:F1} dB / energy {10 * Math.Log10(scrape / oldScrape):F1} dB vs before, major event {10 * Math.Log10(crash / scrape):F1} dB above scrape, peak old/new {20 * Math.Log10(Headroom(old)):F1}/{20 * Math.Log10(Headroom(next)):F1} dBFS");
    }

    static float[][] RenderStreet(Dictionary<string, Pcm> clips, Pcm amb, bool newMix)
    {
        int n = M.N(11.9);
        var l = new float[n];
        var r = new float[n];
        const float master = .9f * .9f;

        // A faint exact amb.street excerpt at the same offsets in both
        // versions. No artificial dialogue, horns, music, or EQ mastering.
        int seed = M.N(3.2);
        for (int i = 0; i < n; i++)
        {
            int k = 2 * ((i + seed) % (amb.Data.Length / 2));
            float fade = MathF.Min(1, MathF.Min(i, n - 1 - i) / (float)M.N(.23));
            l[i] = amb.Data[k] * (.16f * fade);
            r[i] = amb.Data[k + 1] * (.16f * fade);
        }
        void Place(string name, double time, float gain, float pan, float pitch)
        {
            var p = clips[name];
            int i0 = M.N(time);
            float gainL = master * gain * MathF.Sqrt(.5f * (1f - pan));
            float gainR = master * gain * MathF.Sqrt(.5f * (1f + pan));
            for (int i = 0; (i + 1) * pitch < p.Data.Length - 1 && i + i0 < n; i++)
            {
                float j = i * pitch;
                int k = (int)j;
                float sample = p.Data[k] + (p.Data[k + 1] - p.Data[k]) * (j - k);
                l[i + i0] += sample * gainL;
                r[i + i0] += sample * gainR;
            }
        }
        void Contact(double at, ContactTone material, float closing, float shear, float pan, int v)
        {
            if (newMix)
            {
                var hit = StreetFoleyMix.Impact(material, closing, shear, true);
                Place(hit.Main + "." + v, at, hit.Gain, pan, hit.Pitch);
                if (hit.Rub > .013f) Place(StreetFoleyMix.RubName + "." + v, at, hit.Rub, pan, hit.Pitch);
                return;
            }
            // Same PCM and nominal pitch as the old runtime; chose the
            // variant deterministically so A/B is comparable across runs.
            float scale(float a, float b, float t) => a + (b - a) * Math.Clamp(t, 0, 1);
            if (closing < 5) Place("impact.minor.3", at, scale(.32f, .95f, (closing - .7f) / 4.3f), pan, 1.05f);
            else
            {
                Place("impact.heavy." + v, at, scale(.72f, 1, (closing - 5) / 8), pan,
                    1.05f * scale(1, .9f, (closing - 5) / 8));
                Place("impact.minor." + v, at, .38f, pan, 1.155f);
            }
        }
        Contact(.64, ContactTone.Masonry, 1.32f, 7.8f, -.34f, 0);
        Contact(2.05, ContactTone.Timber, 6.7f, 1.2f, -.20f, 1);
        Contact(3.52, ContactTone.Bin, 6.7f, 1.2f, .27f, 1);
        Contact(5.00, ContactTone.Masonry, 10.5f, .9f, .02f, 2);
        Place(newMix ? StreetFoleyMix.DoorOpen : "trolley.doors", 7.20, newMix ? .64f : .75f, .36f, 1);
        Place("trolley.chime", 9.35, .7f, .36f, 1);
        Place(newMix ? StreetFoleyMix.DoorClose : "trolley.doors", 9.35 + StreetFoleyMix.ChimeLead,
            newMix ? .64f : .75f, .36f, 1);
        return new[] { l, r };
    }
}
