using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Zvuk;

// Offline headphone edit, NOT a recording from Unity. Uses the real Forge PCM,
// real game envelopes + default buses, and approximates Unity's stereo panner.
// The walk, reading and reply are compressed in time. No dialogue recordings.
static partial class Lab
{
    static void Check(bool ok, string detail)
    {
        if (!ok) throw new InvalidDataException("Barumka: " + detail);
    }

    static void TestRallyLevels()
    {
        foreach (int fps in new[] { 30, 60, 144 })
        {
            float dt = 1f / fps;
            var a = new RallyLevels();
            Check(a.AtRest && a.Street == 1 && a.Traffic == 1, "inactive mix");
            for (int i = 0; i < fps; i++) a.Step(dt, true, false, -1, 0, .9f);
            var baseline = a;
            for (int slot = 0; slot < 2; slot++)
            {
                var muted = baseline;
                for (int i = 0; i < Math.Ceiling(fps * RallyLevels.Closest(slot)); i++)
                {
                    a.Step(dt, true, false, slot, i * dt, .9f);
                    muted.Step(dt, true, false, slot, i * dt, 0);
                }
                Check(a.Band < baseline.Band * .2f && a.Crowd < baseline.Crowd * .36f, "mask");
                Check(muted.Band == baseline.Band && muted.Crowd == baseline.Crowd, "muted FX pump");
                var frozen = a;
                a.Step(0, false, false, -1, 0, .9f);
                Check(frozen.Equals(a), "pause drift");
                for (int i = 0; i < fps; i++) a.Step(dt, true, false, -1, 0, .9f);
                Check(a.Equals(baseline), "release after a pass");
                for (int i = 0; i < fps; i++) frozen.Step(dt, false, false, -1, 0, .9f);
                Check(frozen.AtRest && frozen.Street == 1 && frozen.Traffic == 1, "cancel mid-pass");
            }
            for (int i = 0; i < fps / 4; i++) a.Step(dt, true, true, -1, 0, .9f);
            Check(a.Band < .02f && a.Street < .05f && a.Traffic < .07f, "monitor bleed");
            for (int i = 0; i < fps; i++) a.Step(dt, false, false, -1, 0, .9f);
            Check(a.AtRest && a.Street == 1 && a.Traffic == 1, "exit in headphones");
            for (int i = 0; i < fps; i++) a.Step(dt, false, false, -1, 0, .9f, 1);
            Check(a.Street < .25f && a.Traffic < .25f, "dry response");
            for (int i = 0; i < fps; i++) a.Step(dt, false, false, -1, 0, .9f);
            Check(a.AtRest && a.Street == 1 && a.Traffic == 1, "back to free roam");
        }
    }

    static void RallyPreview(string dir, List<Row> rows)
    {
        TestRallyLevels();
        Check(rows.Sum(r => r.Pcm.Data.Length) * 4 <= 4.5 * 1048576, "PCM budget");
        Check(rows.All(r => r.Pcm.Channels == 1), "expected mono sources");
        var clips = rows.ToDictionary(r => r.Name, r => r.Pcm.Data);
        var stage = clips["rally.stage"]; var fans = clips["rally.crowd"];
        var cars = new[] { clips["rally.pass.0"], clips["rally.pass.1"] };
        Check(cars.All(x => x.Length == M.N(RallyLevels.PassLength)), "pass timing");
        var pa = clips["rally.pa"]; var tap = clips["rally.tap"];
        var palm = clips["rally.palm"]; var answer = clips["rally.memory"];
        var street = Forge.Make("amb.street");
        const int sr = Forge.Rate;
        const float master = .9f, music = .75f, fx = .9f, amb = .85f;
        const float watch = 3.40f, monitor = watch + 7.3f, compare = 12.26f, leave = 13.04f;
        int n = M.N(17.33);
        var stereo = new float[n * 2];
        var mix = new RallyLevels();
        static float At(float[] x, int i) => (uint)i < x.Length ? x[i] : 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            float walk = M.Smooth((t - 1.8f) / 1.6f);
            float x = M.Lerp(736.6f, 765, walk), z = M.Lerp(185.6f, 201.15f, walk);
            int pass = t < watch + 4.12f ? 0 : 1;
            float elapsed = t - watch - (pass == 0 ? .67f : 4.12f);
            if (elapsed < 0 || elapsed >= RallyLevels.PassLength) pass = -1;
            mix.Step(1f / sr, t < leave, t >= monitor && t < compare, pass, elapsed, fx,
                t >= leave && t < leave + 2.8f ? 1 : 0);
            float l = street.Data[i * 2] * mix.Street * amb * .8f;
            float r = street.Data[i * 2 + 1] * mix.Street * amb * .8f;

            void Pan(float sample, float east, float north, float blend, float min, float max)
            {
                float dx = east - x, dz = north - z;
                float distance = (float)Math.Sqrt(dx * dx + dz * dz + .5f);
                float attenuation = 1 - blend * M.Clamp01((distance - min) / (max - min));
                float pan = blend * (.97437f * dx - .22495f * dz) / distance; // 13° view
                M.Pan(pan, out float a, out float b);
                l += sample * a * attenuation;
                r += sample * b * attenuation;
            }
            Pan(stage[i % stage.Length] * mix.Band * music, 767, 202, .66f, 7, 74);
            Pan(fans[i % fans.Length] * mix.Crowd * amb, 749, 199, .42f, 7, 52);
            Pan(At(pa, i - M.N(watch)) * fx * .48f, 767, 202, .8f, 6, 70);
            if (pass >= 0)
            {
                float u = M.Smooth(elapsed / RallyLevels.PassLength);
                float xpos = M.Lerp(736.8f, 778.8f, pass == 0 ? u : 1 - u);
                Pan(At(cars[pass], M.N(elapsed)) * mix.Race * fx, xpos, pass == 0 ? 206.2f : 208.65f, 1, 8, 63);
            }
            float centre = .7071f * (At(palm, i - M.N(.42)) * fx * .46f
                + At(tap, i - M.N(monitor)) * fx * .42f + At(answer, i - M.N(leave)) * music * .58f);
            float fade = master * M.Smooth(t / .12f) * M.Smooth((n - i) / (.68f * sr));
            stereo[2 * i] = (l + centre) * fade;
            stereo[2 * i + 1] = (r + centre) * fade;
        }

        double Db(double begin, double end, int side = -1)
        {
            double sum = 0;
            int samples = 0;
            for (int i = M.N(begin) * 2 + Math.Max(0, side); i < M.N(end) * 2; i += side < 0 ? 1 : 2)
            {
                sum += stereo[i] * stereo[i];
                samples++;
            }
            return 10 * Math.Log10(sum / samples);
        }
        double Bias(double at) => Db(at, at + .24, 1) - Db(at, at + .24, 0);
        double first = watch + .67 + RallyLevels.Closest(0), second = watch + 4.12 + RallyLevels.Closest(1);
        double a = Bias(first - .49), b = Bias(first + .25);
        double c = Bias(second - .49), d = Bias(second + .25);
        var edit = new Row { Name = "Barumka", Pcm = new Pcm {
            Name = "Barumka", Channels = 2, Rate = sr, Data = stereo } };
        Analyse(edit);
        double square = Db(.45, watch), quiet = Db(monitor + .25, compare), memory = Db(leave, leave + 2.3);
        Console.WriteLine($"BARUMKA headphone edit • peak {edit.PeakDb:F1} dBFS • square {square:F1}, monitor {quiet:F1}, return {memory:F1} dB RMS");
        Console.WriteLine($"R-L dB • car 14 {a:F1} → {b:F1} • car 27 {c:F1} → {d:F1}");
        Check(edit.Errors.Count == 0 && edit.PeakDb < -1 && edit.PeakDb > -12, "headroom / silence");
        Check(a < 0 && b > 0 && c > 0 && d < 0, "pass direction");
        Check(square - quiet > 17 && memory - quiet > 12, "monitor contrast");
        Write(Path.Combine(dir, "Zlin-Pres-dlan-offline.wav"), edit.Pcm, 1);
    }
}
