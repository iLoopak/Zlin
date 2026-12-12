using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Zvuk;

static partial class Lab
{
    static void CheckNight(bool ok, string detail)
    {
        if (!ok) throw new InvalidDataException("Noční služební: " + detail);
    }

    static void TestNightLevels()
    {
        foreach (int fps in new[] { 30, 60, 144 })
        {
            float dt = 1f / fps;
            var a = new NightServiceLevels();
            int cues = 0;
            void Move(bool active, bool aboard, bool outage, bool reveal, float rate, float rain, int frames)
            {
                for (int i = 0; i < frames; i++)
                    if (a.Step(dt, active, aboard, outage, reveal, rate, rain, .7f)) cues++;
            }
            CheckNight(a.AtRest && a.Street == 1 && a.Traffic == 1 && a.StreetCutoff == 22000,
                "free-roam defaults");
            Move(true, false, false, false, 0, 1, fps);
            CheckNight(a.Drive > .06f && a.Glass == 0 && a.Street == 1, "outside the stop");
            Move(true, true, false, false, 5.2f, 1, fps);
            float roll = a.Drive;
            CheckNight(a.Glass > .5f && a.Street < .2f && a.Traffic < .10f &&
                a.Spatial < .36f && a.Pitch > 1.11f, "wet moving cabin");
            Move(true, true, false, false, 0, 0, fps);
            CheckNight(a.Glass == 0 && a.Pitch < .66 && a.Drive < roll * .28f, "dry, stationary cabin");
            Move(true, true, false, true, 0, 1, fps / 2);
            CheckNight(cues == 0 && a.Glass > .52f && a.Drive < .07f, "no score on reveal");
            Move(true, true, true, false, 0, 1, fps / 5);
            CheckNight(a.Drive == 0 && a.Glass > .52f && cues == 0, "power cut, windows remain");
            var frozen = a;
            CheckNight(!a.Step(0, true, true, false, true, 4, .44f, .8f) && a.Equals(frozen), "pause drift");
            Move(true, true, false, false, 0, 1, fps / 3);
            CheckNight(cues == 1 && a.Drive < .085f, "one soft answer on restoration");
            Move(true, true, true, true, 0, 1, fps);
            Move(true, true, false, true, 4, 1, fps);
            CheckNight(cues == 1 && a.Drive > .28f, "no second cue, rolling again");
            Move(false, false, false, false, 0, 0, fps);
            CheckNight(a.AtRest && a.Street == 1 && a.Traffic == 1 && a.StreetCutoff == 22000,
                "abort release");
            Move(true, true, true, false, 0, 1, fps);
            Move(true, true, false, false, 0, 1, fps);
            CheckNight(cues == 1, "skipped reveal not scored");
            a.ResetStory();
            Move(true, true, false, true, 0, 1, fps / 8);
            Move(true, true, true, false, 0, 1, fps / 7);
            Move(true, true, false, false, 0, 1, fps / 2);
            CheckNight(cues == 2, "one answer on new entry even after fast reset");
        }
    }

    static void NightPreview(string dir, List<Row> rows)
    {
        TestNightLevels();
        CheckNight(rows.Count == 3 && rows.Sum(r => r.Pcm.Data.Length) * 4 <= 3.6 * 1048576, "PCM budget");
        var clips = rows.ToDictionary(r => r.Name, r => r.Pcm);
        var drive = clips["night.traction"]; var glass = clips["night.glass"]; var answer = clips["night.answer"];
        var street = Forge.Make("amb.street");
        var doors = Forge.Make("trolley.doors").Data;
        var paper = Forge.Make("parcel.pickup").Data;
        var tick = Forge.Make("ui.tick").Data;
        var relay = Forge.Make("seat.rail").Data;
        var staticClip = Forge.Make("radio.static").Data;
        var tile1 = Forge.Make("step.tile.1").Data;
        var tile2 = Forge.Make("step.tile.2").Data;

        // Offline compression of the play beats, with simulated wet conditions.
        // Never exported or played by the game as a cutscene.
        const float board = 2.55f, reveal = 8.29f, outage = 10.77f, returnPower = 15.26f, outside = 20.64f;
        const float master = .9f, fx = .9f, amb = .85f, music = .75f;
        const int sr = Forge.Rate;
        var levels = new NightServiceLevels();
        int n = M.N(22.40), cueStart = n;
        var stereo = new float[n * 2];
        float outsideL = 0, outsideR = 0, driven = 0;
        var preFade = new float[n];
        var lowEnergy = new float[n];
        Biquad lowL = Biquad.Lp(410, .707), lowR = Biquad.Lp(410, .707);
        double phase = 0;
        static float At(float[] pcm, int at) => (uint)at < pcm.Length ? pcm[at] : 0;
        static float Smooth(float x) => M.Smooth(x);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            bool aboard = t >= board && t < outside;
            bool cut = t >= outage && t < returnPower;
            float moving = Smooth((t - 3.1f) / 1.93f) * Smooth((8.24f - t) / 2.1f)
                + Smooth((t - 16.03f) / 1.64f) * Smooth((20.24f - t) / 1.35f);
            float centerToPlayer = Math.Abs(M.Lerp(7.7f, -6.6f, Smooth((t - 3.16f) / 2.2f)) +
                11.84f * Smooth((t - 5.54f) / 2.15f));
            float proximity = 1 - M.Clamp01((centerToPlayer - 1.8f) / 8.7f);
            if (levels.Step(1f / sr, t < outside + .42f, aboard, cut, t >= reveal && t < outage,
                5.2f * moving, 1, proximity)) cueStart = i;

            float creep = M.Smooth((t - .2f) / 2.2f);
            float dx = aboard ? (t < 5.54f ? .82f : -.6f) * centerToPlayer : M.Lerp(8.7f, 7.72f, creep);
            float dz = aboard ? .18f : -2.65f;
            float distance = (float)Math.Sqrt(dx * dx + dz * dz + .32);
            float pan = levels.Spatial * (.97437f * dx - .22495f * dz) / distance;
            float distanceGain = 1 - levels.Spatial * M.Clamp01((distance - 2.6f) / 36.4f);
            M.Pan(pan, out float l, out float r);

            // Approximate the Unity two-pole low-pass with a smooth single-pole.
            float a = M.Coef(levels.MotorCutoff), b = M.Coef(levels.StreetCutoff);
            float d = levels.Drive * fx * distanceGain;
            int k = (int)phase;
            driven += a * (M.Lerp(drive.Data[k], drive.Data[(k + 1) % drive.Data.Length], (float)(phase - k)) - driven);
            phase += levels.Pitch;
            if (phase >= drive.Data.Length) phase -= drive.Data.Length;
            outsideL += b * (street.Data[i * 2] - outsideL);
            outsideR += b * (street.Data[i * 2 + 1] - outsideR);
            int j = Math.Max(0, i - M.N(board)) * 2 % glass.Data.Length;
            float dry = .80f * amb * levels.Street;
            float windows = levels.Glass * amb;
            float foreground = .707107f * (fx * (
                .52f * At(doors, i - M.N(1.13)) +
                .31f * At(tile1, i - M.N(3.43)) + .29f * At(tile2, i - M.N(4.01)) +
                .43f * At(paper, i - M.N(5.43)) +
                .165f * At(staticClip, i - M.N(outage)) +
                .32f * At(tick, i - M.N(13.71)) + .36f * At(relay, i - M.N(14.86)) +
                .45f * At(doors, i - M.N(19.86)))
                + music * NightServiceLevels.AnswerGain * At(answer.Data, i - cueStart));
            float fade = master * Smooth(t / .23f) * Smooth((22.40f - t) / .77f);
            float u = outsideL * dry + glass.Data[j] * windows + l * driven * d;
            float v = outsideR * dry + glass.Data[j + 1] * windows + r * driven * d;
            preFade[i] = .5f * (u * u + v * v);
            float lowU = lowL.Run(u), lowV = lowR.Run(v);
            lowEnergy[i] = .5f * (lowU * lowU + lowV * lowV);
            stereo[i * 2] = (foreground + u) * fade;
            stereo[i * 2 + 1] = (foreground + v) * fade;
        }

        double Rms(float[] energy, double from, double to)
        {
            double sum = 0;
            int lo = M.N(from), hi = M.N(to);
            for (int i = lo; i < hi; i++) sum += energy[i];
            return 10 * Math.Log10(sum / (hi - lo));
        }

        double dryDb = Rms(preFade, .35, 1.05), rollDb = Rms(preFade, 4.75, 5.22);
        double confessionDb = Rms(preFade, 9.28, 10.60), cutDb = Rms(preFade, 11.25, 13.53);
        double lowContrast = Rms(lowEnergy, 4.75, 5.22) - Rms(lowEnergy, 11.25, 13.53);
        var ed = new Row { Name = "Noční služební", Pcm = new Pcm {
            Name = "Noční služební", Rate = sr, Channels = 2, Data = stereo } };
        Analyse(ed);
        Console.WriteLine($"NOČNÍ SLUŽEBNÍ headphone edit • peak {ed.PeakDb:F1} dBFS • street {dryDb:F1}, rolling {rollDb:F1}, confession {confessionDb:F1}, outage {cutDb:F1} dB RMS; low end drops {lowContrast:F1} dB");
        CheckNight(ed.Errors.Count == 0 && ed.PeakDb < -3 && ed.PeakDb > -15, "pre-limiter headroom / silence");
        CheckNight(Math.Abs(cueStart / (float)sr - returnPower) < .02f, "answer onset");
        CheckNight(rollDb - cutDb > 4 && rollDb - confessionDb > 2.5f && lowContrast > 10 && cutDb > -36,
            "audible cut to window rain");
        Write(Path.Combine(dir, "Zlin-Osm-obalek-offline.wav"), ed.Pcm, 1);
    }
}
