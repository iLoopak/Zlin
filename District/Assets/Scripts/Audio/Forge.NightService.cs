namespace Zvuk
{
    // Noční služební: rubber tyres, an invented inverter, and rain on the inside of a bus.
    // These are synthesized sound props, not measurements/recordings from an actual 27Tr.
    public static partial class Forge
    {
        static Pcm NightDrive(string name)
        {
            var r = new Rng(name, null);
            const double length = 4;
            int n = M.N(length), pre = M.N(.24);
            var x = new float[n];
            // All frequencies sit on .25 Hz bins. Slow periodic modulation
            // keeps the carrier from sounding like a continuous warning beep.
            double[] f = { 57.75, 115.50, 182.25, 288.75, 489.25, 688.25, 861.5, 1253.75 };
            float[] a = { .18f, .22f, .29f, .11f, .17f, .16f, .065f, .038f };
            var load = Dsp.Lfo(r, n, 2, 8, 5);
            var jitter = Dsp.Lfo(r, n, 8, 21, 4);
            for (int k = 0; k < f.Length; k++)
            {
                double phase = r.F();
                double dp = f[k] / Rate;
                for (int i = 0; i < n; i++)
                {
                    x[i] += a[k] * (1 + .26f * load[i])
                        * M.Sin((float)phase + (.13f + k * .018f) * jitter[i]);
                    phase += dp;
                    if (phase >= 1) phase -= 1;
                }
            }
            Level(x, -10.5f);

            var road = Dsp.LowNoise(r, n, 4, (lo, sr) =>
            {
                Biquad.Hp(45, .68, sr).Apply(lo, 1400);
                Biquad.Lp(770, .72, sr).Apply(lo, 1400);
                Biquad.Peak(189, 1.16, 5, sr).Apply(lo, 1400);
            });
            Level(road, -13.1f);
            for (int i = 0; i < n; i++) x[i] += road[i] * (.98f + .21f * load[i]);

            var shiver = new float[n];
            for (double t = .26; t < length; t += r.R(.32f, .85f))
            {
                float v = r.R(.18f, .42f);
                Dsp.Burst(shiver, r, t, v, .0031, .023f, true);
                Dsp.Burst(shiver, r, t + r.R(.06f, .11f), v * .48f, .0028, .019, true);
                Dsp.Glide(shiver, t, 207, 123, .02, .10, v * .42f, .0036, true);
            }
            Dsp.Bp(shiver, 286, .57f, pre);
            Level(shiver, -25.5f);
            Dsp.Add(x, shiver, 1f);
            Dsp.Lp(x, 2450, .66f, pre);
            Dsp.Saturate(x, 1.55f);
            return LoopOut(name, new[] { x }, -19, -6.5f, 1.6f, 0, 29);
        }

        static Pcm NightGlass(string name)
        {
            const double length = 6.72;
            int n = M.N(length), pre = M.N(.20);
            var r = new Rng(name, "silhouette");
            float[] l = Pane("left"), right = Pane("right");
            var fine = Dsp.Noise(r, n, 1);
            Dsp.Bp(fine, 1450, .71f, pre);
            Dsp.Lp(fine, 3400, .68f, pre);
            Level(fine, -28f);
            Dsp.Add(l, fine, 1);
            Dsp.Add(right, fine, .94f);

            // Very low wiper on the far pane, not a counted musical beat.
            var blade = new float[n];
            foreach (double t in new[] { .91, 3.11, 5.26 })
            {
                Dsp.Scrape(blade, r, t, .45, .61f, 24, true);
                Dsp.Scrape(blade, r, t + .53, .42, .32f, 31, true);
            }
            Dsp.Bp(blade, 409, .88f, pre);
            Dsp.Lp(blade, 1120, .66f, pre);
            Level(blade, -34);
            Dsp.AddAt(l, blade, M.N(.008), 1f, true);
            Dsp.AddAt(right, blade, M.N(.022), .74f, true);
            return LoopOut(name, new[] { l, right }, -25f, -8f, 1.9f, 0, 95);

            float[] Pane(string side)
            {
                var dice = new Rng(name, side);
                var pane = new float[n];
                for (double t = dice.R(-.06f, .06f); t < length; t += .0028 + dice.Exp(.0125f))
                {
                    // Mostly dust-fine impacts, some larger drops at a random
                    // angle producing tone without a splash right in the ear.
                    float g = .1f + .9f * dice.F() * dice.F();
                    Dsp.Burst(pane, dice, t, g, .00032, dice.R(.0016f, .0043f), true);
                    if (dice.P(.15f))
                    {
                        Dsp.Glide(pane, t + .0013, dice.R(798, 1560), dice.R(470, 810),
                            .013, .043, g * .23f, .0009, true);
                        Dsp.Tone(pane, t + .003, dice.R(1870, 2800), .024f, g * .15f, true, .0008);
                    }
                }
                Dsp.Bp(pane, 1870, .69f, pre);
                Dsp.Lp(pane, 4680, .62f, pre);
                Level(pane, -22f);
                var far = Dsp.BpCopy(pane, 757, .72f, pre);
                Dsp.AddAt(pane, far, M.N(.0098), .24f, true);
                Dsp.Saturate(pane, 1.6f);
                return pane;
            }
        }

        static Pcm NightAnswer(string name)
        {
            // "Osm obálek": two felted notes a semitone apart, no beat or resolution.
            // One cue after the outage; do not score the confession itself.
            var x = Dsp.Buf(NightServiceLevels.AnswerLength);
            var r = new Rng(name, null);
            Felt(.16, 54, .41f);
            Felt(.744, 55, .28f);
            var echo = Dsp.BpCopy(x, 569, .72f, 0);
            Dsp.AddAt(x, echo, M.N(.049), .162f, false);
            Dsp.AddAt(x, echo, M.N(.094), .095f, false);
            Dsp.Hp(x, 85, .62f, 0);
            Dsp.Lp(x, 2110, .7f, 0);
            return Shot(name, x, -7.5f);

            void Felt(double t, int note, float g)
            {
                float f = M.Hz(note);
                Dsp.Tone(x, t, f, 2.45f, g, false, .083);
                Dsp.Tone(x, t + .006, f * 1.0029f, 1.68f, .51f * g, false, .044);
                Dsp.Tone(x, t, f * 2.0054f, 2.01f, .34f * g, false, .061);
                Dsp.Tone(x, t, f * 3.0139f, .93f, .15f * g, false, .029);
                Dsp.Tone(x, t, f * 4.0291f, .684f, .051f * g, false, .024);
                Dsp.Burst(x, r, t, .10f * g, .0011, .0076, false);
            }
        }
    }
}
