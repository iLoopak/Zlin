using System;

namespace Zvuk
{
    // "Přes dlaň": a hammered string, a late answer, an imperfect double tap.
    // These are point sources. No camera pan is baked into the samples.
    public static partial class Forge
    {
        static void Hammer(float[] x, Rng r, double t, float midi, float level, bool loop)
        {
            float f = M.Hz(midi);
            // Two slightly unequal courses beating against a stiff third partial.
            Dsp.Tone(x, t, f, 1.65f, .52f * level, loop, .0014);
            Dsp.Tone(x, t + .0007, f * 1.004f, 1.3f, .43f * level, loop, .0016);
            Dsp.Tone(x, t, f * 2.003f, .79f, .25f * level, loop, .001);
            Dsp.Tone(x, t, f * 3.018f, .39f, .18f * level, loop, .0008);
            Dsp.Tone(x, t, f * 5.093f, .31f, .105f * level, loop, .0006);
            Dsp.Tone(x, t + .0013, f * 4.047f, .49f, .12f * level, loop, .0006);
            Dsp.Tone(x, t + .0015, f * 2.011f, .68f, .16f * level, loop, .001);
            Dsp.Burst(x, r, t, .19f * level, .0002, .004, loop);
        }

        static void Palm(float[] x, Rng r, double t, float level, bool loop)
        {
            Dsp.Burst(x, r, t, level * .68f, .0006, .014, loop);
            Dsp.Burst(x, r, t + .008, level * .38f, .0008, .009, loop);
            Dsp.Glide(x, t, 356, 169, .009, .105, level, .0012, loop);
            Dsp.Tone(x, t + .002, 612, .061f, .26f * level, loop);
        }

        static Pcm RallyStage(string name)
        {
            var r = new Rng(name, null);
            var x = Dsp.Buf(8); // four bars at 120, half-time pocket
            var kick = Kick(r, .53f);
            var tick = Hat(r, .15f, false);
            int[] roots = { 38, 34, 31, 33 };
            for (int bar = 0; bar < roots.Length; bar++)
            {
                double t = 2 * bar;
                Dsp.AddAt(x, kick, M.N(t), 1, true);
                Dsp.AddAt(x, kick, M.N(t + (bar == 3 ? 1.498 : .752)), .62f, true);
                Dsp.AddAt(x, BassNote(roots[bar], M.N(.64), .65f, Rate), M.N(t + .017), 1, true);
                Dsp.AddAt(x, BassNote(roots[bar] + 7, M.N(.31), .54f, Rate), M.N(t + 1.25), 1, true);
                // Quiet upper strings from the preceding bar sustain through the downbeat.
                int guide = bar == 0 ? 53 : bar == 1 ? 57 : bar == 2 ? 58 : 55;
                Dsp.AddAt(x, EpNote(guide, M.N(1.34), .34f, Rate), M.N(t - .086), .108f, true);
                Dsp.AddAt(x, EpNote(guide + 7, M.N(1.3), .24f, Rate), M.N(t - .059), .062f, true);
                for (int i = 0; i < 4; i++)
                    Dsp.AddAt(x, tick, M.N(t + i * .5 + r.R(.25f, .265f)), r.R(.34f, 1), true);
                Palm(x, r, t + 1.012, .35f, true);
                Palm(x, r, t + 1.081, .14f, true);
            }
            // A–D–C# in three + three + two. Leave the second bar open to the square.
            for (int k = 0; k < 2; k++)
            {
                double t = k * 4 + .25;
                Hammer(x, r, t, 69, .43f, true);
                Hammer(x, r, t + .748, 74, .41f, true);
                Hammer(x, r, t + 1.501, 73, .28f, true);
                Hammer(x, r, t + 2.265, k == 0 ? 65 : 64, .25f, true);
                Hammer(x, r, t + 2.737, k == 0 ? 62 : 61, .19f, true);
            }
            // Bandstand PA and one soft reflection off the building opposite.
            Dsp.Saturate(x, 1.9f);
            Dsp.Hp(x, 68, .68f, 4096);
            Dsp.Lp(x, 6200, .66f, 4096);
            var wall = Dsp.BpCopy(x, 711, .57f, 4096);
            Dsp.AddAt(x, wall, M.N(.097), .27f, true);
            Dsp.AddAt(x, wall, M.N(.174), .12f, true);
            return LoopOut(name, new[] { x }, -17, -4, 1.5f, 0);
        }

        static Pcm RallyPalm(string name)
        {
            // Žanka's gesture: catch the same 3+3+2 grouping by touch.
            var x = Dsp.Buf(2.12);
            var r = new Rng(name, null);
            Palm(x, r, .042, .42f, false);
            Palm(x, r, .118, .20f, false);
            Palm(x, r, .790, .38f, false);
            Palm(x, r, 1.543, .46f, false);
            Palm(x, r, 2.016, .25f, false);
            Dsp.Scrape(x, r, .38, .31, .035f, 144, false);
            Dsp.Lp(x, 3770, .66f, 0);
            return Shot(name, x, -1);
        }

        static Pcm RallyMemory(string name)
        {
            // The same three notes close to the ear, an octave down. No kick or cadence.
            var x = Dsp.Buf(2.8);
            var r = new Rng(name, null);
            Palm(x, r, .014, .31f, false);
            Palm(x, r, .087, .13f, false);
            Hammer(x, r, .223, 57, .51f, false);
            Hammer(x, r, .971, 62, .43f, false);
            Hammer(x, r, 1.724, 61, .24f, false);
            Dsp.Tone(x, 1.776, M.Hz(50), 2.25f, .105f, false, .053);
            var wall = Dsp.BpCopy(x, 940, .67f, 0);
            Dsp.AddAt(x, wall, M.N(.043), .25f, false);
            Dsp.AddAt(x, wall, M.N(.089), .14f, false);
            Dsp.Lp(x, 4200, .6f, 0);
            return Shot(name, x, -1);
        }

        static Pcm RallyCrowd(string name)
        {
            // Narrow-band, nonverbal vocal texture. Quarter rate for the expensive formants.
            // Independent, odd-length cycle so claps don't fall on the same downbeat.
            var r = new Rng(name, null);
            var x = Dsp.Buf(6.84);
            var bed = new float[x.Length / 4];
            for (int k = 0; k < 22; k++)
            {
                bool high = r.P(.46f);
                var phrase = Phrase(r, high ? r.R(196, 267) : r.R(98, 173), high ? 1.17f : .98f,
                    4 + r.I(4), Rate / 4f, r.R(1410, 2570));
                Level(phrase, r.R(-18, -13));
                // Scatter and detune four distant reflections per talker. Never
                // leave a single solo formant exposed as a supposed human voice.
                for (int j = 0; j < 5; j++)
                {
                    float speed = r.R(.89f, 1.13f);
                    int at = j == 0 ? (int)((k + r.F()) * bed.Length / 22) : r.I(bed.Length);
                    for (float pos = 0; pos < phrase.Length - 1; pos += speed)
                    {
                        int index = (int)pos;
                        bed[at] += M.Lerp(phrase[index], phrase[index + 1], pos - index);
                        if (++at == bed.Length) at = 0;
                    }
                }
            }
            Dsp.UpAdd(bed, 4, x, 1);
            Dsp.Hp(x, 258, .68f, 2048);
            Dsp.Lp(x, 2800, .65f, 2048);
            Level(x, -23.5f);
            var applause = new float[x.Length];
            for (int i = 0; i < 13; i++)
            {
                double t = r.R(1.44f, 2.68f);
                for (int j = 0; j < 6; j++, t += r.R(.199f, .42f))
                {
                    float gain = r.R(.08f, .3f);
                    Dsp.Burst(applause, r, t, gain, .0002, .009f, true);
                    Dsp.Burst(applause, r, t + .009, .41f * gain, .0002, .021, true);
                    Dsp.Burst(applause, r, t + .035, .12f * gain, .002, .071, true);
                }
            }
            Dsp.Bp(applause, 1320, .8f, 2048);
            Level(applause, -27);
            Dsp.Add(x, applause, 1);
            // Diffuse valley of breath under the closer onlookers.
            var wash = Dsp.Noise(r, x.Length, 1);
            Dsp.Bp(wash, 651, .81f, 2048);
            Dsp.Lp(wash, 1900, .63f, 2048);
            Level(wash, -21.5f);
            for (int i = 0; i < wash.Length; i++)
            {
                float t = i / M.Sr;
                float cheer = M.Smooth((t - 1.18f) * 2) * M.Smooth((3.83f - t) * .75f);
                wash[i] *= .68f + .72f * cheer;
            }
            Dsp.Add(x, wash, 1);
            Dsp.Saturate(x, 2.5f);
            return LoopOut(name, new[] { x }, -19, -4, 1.5f, 0);
        }

        static Pcm RallySwitch(string name, bool pa)
        {
            var x = Dsp.Buf(pa ? .6 : .18);
            var r = new Rng(name, null);
            Palm(x, r, .006, .47f, false);
            Dsp.Burst(x, r, .019, .27f, .001, pa ? .047 : .007, false);
            if (pa)
            {
                // A handheld mic opening, not an imitation announcer.
                Dsp.Glide(x, .031, 880, 1196, .021, .37, .16f, .021, false);
                Dsp.Tone(x, .073, 1227, .31f, .058f, false, .016);
                Dsp.Hp(x, 325, .82f, 0);
                Dsp.Lp(x, 3950, .75f, 0);
                Dsp.AddAt(x, (float[])x.Clone(), M.N(.097), .29f, false);
            }
            else
            {
                Dsp.Pulse(x, .048, 1.4f, .0008, false);
                Dsp.Tone(x, .048, 939, .09f, .28f, false, .0004);
                Dsp.Lp(x, 4720, .72f, 0);
            }
            return Shot(name, x, pa ? -2 : -1);
        }

        static Pcm RallyPass(string name, bool classic)
        {
            var r = new Rng(name, null);
            var e = classic ? new Eng { Load = 1, Rise = .00045f, Fall = .0024f, CombMs = 7.7f,
                Lp = 3080, BodyHz = 151, Noise = .39f, Intake = .23f, Rough = .105f, Drive = 2.55f }
                : Compact(true);
            if (!classic)
            {
                e.Rise = .00035f; e.CombMs = 4.65f; e.CombFb = .42f;
                e.Turbo = .03f; e.TurboHz = 2670; e.Whoosh = .08f;
            }
            int n = M.N(RallyLevels.PassLength);
            float shift = classic ? 1.68f : .75f;
            float closest = RallyLevels.Closest(classic ? 1 : 0);
            var rev = Revs(n, time =>
            {
                float t = (float)time;
                float run = classic ? 3840 + 1130 * t : 5190 + 1650 * t;
                float change = M.Smooth((t - shift) / (classic ? .19f : .107f));
                float past = M.Smooth((t - closest + .32f) / .64f);
                // The authored pitch includes the pass. Unity follows the car only for pan and distance.
                return (run - change * (classic ? 1370 : 1920) - 1450 * past) * (1.048f - .096f * past);
            }, false);
            var x = RenderEngine(e, r, n, Events(e, r, rev, false), rev, false);
            var road = Dsp.Noise(r, n, 1);
            Dsp.Bp(road, 1690, .7f, 0);
            Dsp.Lp(road, 6700, .71f, 0);
            float tone = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / M.Sr;
                float d = (t - closest) * 2.1f;
                float near = 1 / (1 + d * d);
                float lift = M.Smooth((t - shift + .067f) * 18) * M.Smooth((shift + .165f - t) * 12);
                tone += (.12f + .47f * near) * (x[i] - tone);
                x[i] = M.Smooth(t * 3) * M.Smooth((RallyLevels.PassLength - t) * 2.7f)
                    * (.27f + .73f * near) * (tone * (1 - .63f * lift) + (.16f + .58f * near) * road[i]);
            }
            var reflection = Dsp.BpCopy(x, 526, .54f, 0);
            Dsp.AddAt(x, reflection, M.N(.082), .24f, false);
            Dsp.AddAt(x, reflection, M.N(.155), .12f, false);
            return Shot(name, x, -.5f);
        }
    }
}
