using System;

// Foley: footsteps, car doors, impacts, handbrake, parcel handling.
namespace Zvuk
{
    public static partial class Forge
    {
        // ================================================================== footsteps

        /// <summary>Shoe on wet night pavement: heel then toe, each with thump, slap, squelch, spray, grit.</summary>
        static Pcm StepWet(string name, int v)
        {
            var r = new Rng(name, null);
            // Designed spread so six variants never sound like one sample: timing, toe weight, brightness, wetness, level.
            float[] gap = { 0.058f, 0.039f, 0.078f, 0.050f, 0.046f, 0.067f };
            float[] toe = { 0.62f, 0.85f, 0.48f, 0.95f, 0.70f, 0.55f };
            float[] bright = { 1.00f, 0.78f, 0.90f, 1.28f, 1.10f, 0.94f };
            float[] wet = { 0.60f, 0.95f, 0.62f, 0.32f, 0.50f, 1.00f };
            float[] spray = { 0.50f, 0.35f, 0.78f, 0.38f, 0.45f, 1.00f };
            float[] scuff = { 0.00f, 0.22f, 0.00f, 0.06f, 0.90f, 0.10f };
            float[] trim = { 0.0f, -2.0f, -0.8f, -3.2f, -2.4f, -1.2f };
            int n = M.N(0.26);
            var low = new float[n]; var slap = new float[n]; var sq = new float[n]; var hi = new float[n]; var grit = new float[n];
            float b = bright[v];
            double t0 = 0.006 + 0.004 * r.F();
            double t1 = t0 + gap[v] * r.J(1f, 0.08f);
            WetContact(r, low, slap, sq, hi, t0, 1f, b, wet[v], spray[v]);
            WetContact(r, low, slap, sq, hi, t1, toe[v], b * 1.12f, wet[v] * 0.7f, spray[v] * 0.6f);
            int gn = 3 + r.I(6);
            for (int k = 0; k < gn; k++)
                Dsp.Burst(grit, r, t0 + (t1 - t0 + 0.025) * r.F(), 0.2f + 0.8f * r.F() * r.F(), 0.00004, 0.0003, false);
            if (scuff[v] > 0f) Dsp.Scrape(grit, r, t0 + 0.01, t1 - t0 + 0.03, 0.35f * scuff[v], 90f, false);

            var mix = new float[n];
            float lf = r.R(95f, 125f);
            Dsp.Ring(low, mix, lf, 0.055f, 1.1f);
            Dsp.Ring(low, mix, lf * 2.1f, 0.03f, 0.35f);
            Dsp.Lp(low, 380f, 0.7f, 0); Dsp.Add(mix, low, 0.7f);
            Dsp.Bp(slap, 1900f * b, 0.8f, 0); Dsp.Hp(slap, 350f, 0.7f, 0); Dsp.Add(mix, slap, 0.42f);
            Dsp.Add(mix, sq, 0.55f);
            Dsp.Hp(hi, 2200f, 0.7f, 0); Dsp.Add(mix, hi, 0.28f);
            Dsp.Hp(grit, 2600f, 0.7f, 0); Dsp.Lp(grit, 9000f * b, 0.7f, 0); Dsp.Add(mix, grit, 0.16f);
            Dsp.Hp(mix, 45f, 0.7f, 0);
            Dsp.Lp(mix, Math.Min(16000f, 10500f * b), 0.6f, 0);
            return Shot(name, mix, trim[v]);
        }

        static void WetContact(Rng r, float[] low, float[] slap, float[] sq, float[] hi, double t, float amp, float bright, float wet, float spray)
        {
            Dsp.Pulse(low, t, amp, 0.0035 / bright, false);
            Dsp.Burst(slap, r, t + 0.0004, amp, 0.0002, 0.0045 / bright, false);
            Squelch(r, sq, t + 0.002, amp * wet, bright);
            int drops = (int)(4 + 14 * spray * r.R(0.7f, 1.3f));
            for (int k = 0; k < drops; k++)
            {
                double dt = 0.004 + r.Exp(0.028f);
                float a = amp * spray * (0.15f + 0.85f * r.F() * r.F()) * (float)Math.Exp(-dt / 0.06);
                Dsp.Tone(hi, t + dt, r.R(2800f, 7500f) * bright, r.R(0.003f, 0.009f), a, false);
            }
        }

        /// <summary>Wet suction: noise through an upward-sweeping, fluttering band-pass.</summary>
        static void Squelch(Rng r, float[] x, double t, float amp, float bright)
        {
            int i0 = (int)(t * M.SR), len = M.N(0.07);
            var f = new Svf(800f, 4f);
            float fl = r.R(55f, 110f), ph = r.F();
            float f0 = r.R(600f, 900f) * bright, f1 = f0 * r.R(2.4f, 3.4f);
            float ka = M.Tc(0.003), kd = M.Tc(0.016), a = 1f, d = amp;
            for (int k = 0; k < len && i0 + k < x.Length; k++)
            {
                if ((k & 7) == 0) f.Set(f0 + (f1 - f0) * (float)Math.Sqrt(k / (float)len), 3.5f);
                float am = 0.55f + 0.45f * M.Sin(ph + fl * k / M.Sr);
                x[i0 + k] += (1f - a) * d * am * f.Bp(r.Bi());
                a *= ka; d *= kd;
            }
        }

        /// <summary>Hard heel click on ceramic tile, toe tap, short small-room reflections baked in.</summary>
        static Pcm StepTile(string name, int v)
        {
            var r = new Rng(name, null);
            float[] gap = { 0.085f, 0.112f, 0.068f, 0.128f, 0.095f, 0.076f };
            float[] hard = { 1.00f, 0.84f, 1.22f, 0.92f, 1.08f, 0.78f };
            float[] toe = { 0.40f, 0.56f, 0.30f, 0.64f, 0.45f, 0.52f };
            float[] room = { 1.00f, 1.18f, 0.88f, 1.28f, 1.00f, 1.12f };
            float[] trim = { 0.0f, -1.6f, -0.6f, -3.0f, -1.0f, -2.4f };
            int n = M.N(0.32);
            var ex = new float[n]; var soft = new float[n]; var click = new float[n];
            double t0 = 0.004 + 0.003 * r.F(), t1 = t0 + gap[v] * r.J(1f, 0.06f);
            float h = hard[v];
            Dsp.Pulse(ex, t0, 1f, 0.00011 / h, false);
            Dsp.Pulse(soft, t0, 1f, 0.0018, false);
            Dsp.Burst(click, r, t0, 1f, 0.00002, 0.0004 * h, false);
            Dsp.Pulse(ex, t1, toe[v], 0.00032, false);
            Dsp.Pulse(soft, t1, toe[v] * 0.7f, 0.0028, false);
            if (v == 4) Dsp.Scrape(click, r, t1 + 0.004, 0.035, 0.08f, 140f, false);

            var dry = new float[n];
            float js = r.R(0.93f, 1.07f);
            Dsp.Modes(ex, dry, new[] { 1870f, 2650f, 3420f, 4710f, 6150f, 7900f, 10300f },
                new[] { 0.05f, 0.04f, 0.032f, 0.024f, 0.018f, 0.013f, 0.009f },
                new[] { 0.5f, 0.42f, 0.33f, 0.27f, 0.2f, 0.14f, 0.1f }, js, 0.9f + 0.25f * r.F());
            Dsp.Ring(ex, dry, 1150f * js, 0.012f, 0.35f);
            Dsp.Ring(ex, dry, 2930f * r.J(1f, 0.05f), 0.008f, 0.18f);
            float fl = r.R(150f, 190f);
            Dsp.Ring(soft, dry, fl, 0.05f, 1.5f);
            Dsp.Ring(soft, dry, fl * 1.68f, 0.03f, 0.6f);
            Dsp.Hp(click, 2800f, 0.7f, 0);
            Dsp.Add(dry, click, 0.45f * h);
            Dsp.Lp(dry, 9000f + 3000f * h, 0.7f, 0);

            var mix = (float[])dry.Clone();
            float rm = room[v];
            Dsp.Room(mix, dry, 11f, 0.24f * rm, 5200f, 0.32f * rm, 0.42f * rm, false);
            Dsp.Hp(mix, 60f, 0.7f, 0);
            return Shot(name, mix, trim[v]);
        }

        // ================================================================== doors

        static Pcm DoorOpen(string name)
        {
            var r = new Rng(name, null);
            int n = M.N(0.55);
            var mix = new float[n];
            // handle pull: plastic lever friction + small click
            var fr = new float[n];
            Dsp.Scrape(fr, r, 0.008, 0.05, 0.6f, 220f, false);
            Dsp.Bp(fr, 2300f, 1.6f, 0);
            Dsp.Add(mix, fr, 0.35f);
            var ex = new float[n];
            Dsp.Pulse(ex, 0.012, 0.5f, 0.0002, false);
            Dsp.Modes(ex, mix, new[] { 2250f, 3420f, 5100f }, new[] { 0.012f, 0.009f, 0.006f }, new[] { 0.5f, 0.35f, 0.2f }, 1f, 1f);
            // latch release: metallic clack + small body knock
            var ex2 = new float[n];
            Dsp.Pulse(ex2, 0.064, 1f, 0.00015, false);
            Dsp.Modes(ex2, mix, new[] { 1650f, 2480f, 3900f, 5600f, 7300f }, new[] { 0.04f, 0.03f, 0.02f, 0.012f, 0.008f },
                new[] { 0.6f, 0.5f, 0.35f, 0.22f, 0.12f }, 1f, 1f);
            var ex3 = new float[n];
            Dsp.Pulse(ex3, 0.066, 1f, 0.0012, false);
            Dsp.Ring(ex3, mix, 185f, 0.045f, 1.2f);
            Dsp.Ring(ex3, mix, 410f, 0.03f, 0.5f);
            // seal releasing: soft low pop
            var pop = new float[n];
            Dsp.Burst(pop, r, 0.092, 1f, 0.004, 0.022, false);
            Dsp.Lp(pop, 320f, 0.8f, 0);
            Dsp.Add(mix, pop, 1.1f);
            Dsp.Glide(mix, 0.094, 150f, 95f, 0.03, 0.08, 0.35f, 0.003, false);
            // door check strap detent
            var ex4 = new float[n];
            Dsp.Pulse(ex4, 0.31, 0.5f, 0.0006, false);
            Dsp.Modes(ex4, mix, new[] { 880f, 2100f, 3300f }, new[] { 0.05f, 0.025f, 0.015f }, new[] { 0.5f, 0.3f, 0.15f }, 1f, 1f);
            var sl = new float[n];
            Dsp.Scrape(sl, r, 0.16, 0.3, 0.12f, 60f, false);
            Dsp.Bp(sl, 700f, 0.9f, 0);
            Dsp.Add(mix, sl, 0.5f);
            Dsp.Hp(mix, 50f, 0.7f, 0);
            return Shot(name, mix, 0f);
        }

        static Pcm DoorClose(string name, bool heavy)
        {
            var r = new Rng(name, null);
            int n = M.N(heavy ? 0.8 : 0.62);
            var mix = new float[n];
            double t = 0.045;
            // air pushed ahead of the closing door
            var air = new float[n];
            Dsp.Burst(air, r, 0.004, 1f, 0.025, 0.012, false);
            Dsp.Lp(air, heavy ? 500f : 700f, 0.7f, 0);
            Dsp.Add(mix, air, 0.12f);

            var body = new float[n];
            Dsp.Pulse(body, t, 1f, heavy ? 0.0022 : 0.0015, false);
            if (heavy)
            {
                Dsp.Modes(body, mix, new[] { 72f, 97f, 148f, 262f, 391f, 540f, 735f },
                    new[] { 0.2f, 0.16f, 0.11f, 0.09f, 0.07f, 0.05f, 0.04f },
                    new[] { 2.6f, 2.0f, 1.2f, 0.7f, 0.5f, 0.35f, 0.22f }, 1f, 1f);
            }
            else
            {
                Dsp.Modes(body, mix, new[] { 116f, 178f, 322f, 468f, 641f, 882f, 1240f },
                    new[] { 0.12f, 0.08f, 0.075f, 0.06f, 0.045f, 0.035f, 0.025f },
                    new[] { 2.0f, 1.3f, 0.9f, 0.7f, 0.5f, 0.32f, 0.2f }, 1f, 1f);
            }
            // pressure whump
            var wh = new float[n];
            Dsp.Burst(wh, r, t, 1f, 0.002, heavy ? 0.05 : 0.03, false);
            Dsp.Lp(wh, heavy ? 110f : 170f, 0.8f, 0);
            Dsp.Add(mix, wh, heavy ? 3.2f : 2.2f);
            // latch: one click (light) or catch + full latch (heavy)
            var la = new float[n];
            Dsp.Pulse(la, t + 0.003, 1f, 0.00012, false);
            if (heavy) Dsp.Pulse(la, t + 0.019, 0.7f, 0.00014, false);
            float ls = heavy ? 0.82f : 1f;
            Dsp.Modes(la, mix, new[] { 2600f, 3800f, 5200f, 6900f }, new[] { 0.025f, 0.018f, 0.012f, 0.008f },
                new[] { 0.35f, 0.25f, 0.16f, 0.09f }, ls, 1f);
            // trim rattle and window glass
            var ra = new float[n];
            int rn = heavy ? 4 : 9;
            for (int k = 0; k < rn; k++) Dsp.Pulse(ra, t + 0.006 + r.Exp(0.02f), r.R(0.1f, 0.5f), 0.0002, false);
            Dsp.Modes(ra, mix, new[] { 1130f, 1720f, 2310f }, new[] { 0.05f, 0.04f, 0.03f }, new[] { 0.25f, 0.2f, 0.12f }, heavy ? 0.9f : 1.1f, 1f);
            var g = new float[n];
            Dsp.Pulse(g, t + 0.002, 1f, 0.0008, false);
            Dsp.Modes(g, mix, new[] { 1480f, 2270f, 3360f }, new[] { 0.07f, 0.05f, 0.03f }, new[] { 0.06f, 0.05f, 0.03f }, heavy ? 0.85f : 1f, 1f);
            Dsp.Hp(mix, heavy ? 38f : 55f, 0.7f, 0);
            Dsp.Lp(mix, 12000f, 0.7f, 0);
            return Shot(name, mix, 0f);
        }

        // ================================================================== impacts

        static Pcm ImpactMinor(string name, int v)
        {
            var r = new Rng(name, null);
            int n = M.N(0.42);
            var mix = new float[n];
            var ex = new float[n];
            double t = 0.004;
            float js = r.R(0.94f, 1.06f);
            switch (v)
            {
                case 0: // plastic bumper tap with a short buzz of loose trim
                    Dsp.Pulse(ex, t, 1f, 0.0011, false);
                    Dsp.Modes(ex, mix, new[] { 420f, 760f, 1130f, 1680f, 2350f, 3300f }, new[] { 0.06f, 0.05f, 0.04f, 0.03f, 0.022f, 0.015f },
                        new[] { 1.0f, 0.8f, 0.6f, 0.45f, 0.3f, 0.2f }, js, 1f);
                    for (int k = 0; k < 6; k++) Dsp.Pulse(ex, t + 0.03 + k * r.R(0.006f, 0.011f), r.R(0.05f, 0.18f), 0.0003, false);
                    Dsp.Modes(ex, mix, new[] { 1450f, 2600f }, new[] { 0.03f, 0.02f }, new[] { 0.2f, 0.12f }, js, 1f);
                    break;
                case 1: // hollow plastic knock, two quick contacts
                    Dsp.Pulse(ex, t, 1f, 0.0007, false);
                    Dsp.Pulse(ex, t + 0.024, 0.45f, 0.0009, false);
                    Dsp.Modes(ex, mix, new[] { 650f, 1240f, 1900f, 2800f, 4100f }, new[] { 0.05f, 0.04f, 0.03f, 0.02f, 0.012f },
                        new[] { 0.9f, 0.7f, 0.5f, 0.35f, 0.2f }, js, 1f);
                    Dsp.Ring(ex, mix, 232f * js, 0.07f, 1.2f);
                    break;
                case 2: // padded hit on sheet-metal bodywork
                    Dsp.Pulse(ex, t, 1f, 0.002, false);
                    Dsp.Modes(ex, mix, new[] { 141f, 216f, 331f, 468f, 612f, 893f, 1322f, 1870f },
                        new[] { 0.2f, 0.17f, 0.14f, 0.12f, 0.1f, 0.08f, 0.06f, 0.04f },
                        new[] { 1.4f, 1.1f, 0.9f, 0.7f, 0.55f, 0.4f, 0.28f, 0.15f }, js, 1f);
                    var wh = new float[n];
                    Dsp.Burst(wh, r, t, 1f, 0.002, 0.03, false);
                    Dsp.Lp(wh, 180f, 0.8f, 0);
                    Dsp.Add(mix, wh, 1.6f);
                    break;
                default: // tap then a short scrape along the panel
                    Dsp.Pulse(ex, t, 0.8f, 0.0006, false);
                    Dsp.Modes(ex, mix, new[] { 236f, 381f, 590f, 905f, 1410f, 2230f }, new[] { 0.12f, 0.1f, 0.08f, 0.06f, 0.04f, 0.025f },
                        new[] { 0.8f, 0.7f, 0.55f, 0.4f, 0.3f, 0.2f }, js, 1f);
                    var sc = new float[n];
                    Dsp.Scrape(sc, r, t + 0.02, 0.17, 1f, 120f, false);
                    var scb = Dsp.BpCopy(sc, 1500f, 0.8f, 0);
                    Dsp.Ring(sc, scb, 905f * js, 0.06f, 0.08f);
                    Dsp.Ring(sc, scb, 2230f * js, 0.04f, 0.05f);
                    Dsp.Add(mix, scb, 0.22f);
                    break;
            }
            var cr = new float[n];
            Dsp.Burst(cr, r, t, 1f, 0.0001, 0.003, false);
            Dsp.Bp(cr, 2500f * js, 0.7f, 0);
            Dsp.Add(mix, cr, v == 2 ? 0.15f : 0.35f);
            Dsp.Hp(mix, 45f, 0.7f, 0);
            return Shot(name, mix, 0f);
        }

        static Pcm ImpactHeavy(string name, int v)
        {
            var r = new Rng(name, null);
            int n = M.N(1.25);
            var mix = new float[n];
            double t = 0.006;
            float boom = new[] { 1.0f, 0.45f, 0.8f, 1.2f }[v];
            float crunch = new[] { 1.0f, 0.7f, 0.85f, 1.15f }[v];
            float glass = new[] { 0.5f, 0.2f, 1.3f, 0.35f }[v];
            float debris = new[] { 0.6f, 0.3f, 0.5f, 1.2f }[v];
            float scrape = new[] { 0.1f, 1.0f, 0.15f, 0.2f }[v];
            float js = r.R(0.9f, 1.1f);

            // low body boom: falling sine + air thump
            Dsp.Glide(mix, t, 92f * js, 44f * js, 0.07, 0.42, 1.6f * boom, 0.002, false);
            var th = new float[n];
            Dsp.Burst(th, r, t, 1f, 0.002, 0.07, false);
            Dsp.Lp(th, 160f, 0.8f, 0);
            Dsp.Add(mix, th, 4f * boom);

            // metal deformation: dense micro-impacts into an inharmonic plate/beam bank
            var ex = new float[n];
            int cn = 60 + r.I(60);
            double cdur = 0.22 + 0.15 * r.F();
            for (int k = 0; k < cn; k++)
            {
                double dt = cdur * Math.Pow(r.F(), 1.7);
                float a = (0.2f + 0.8f * r.F()) * (float)Math.Exp(-dt / (cdur * 0.45));
                Dsp.Pulse(ex, t + dt, a * r.Sign(), r.R(0.00007f, 0.0005f), false);
            }
            var metal = new float[n];
            float[] mf = { 187f, 296f, 436f, 556f, 694f, 864f, 1104f, 1365f, 1702f, 2140f, 2672f, 3340f, 4180f, 5230f };
            for (int k = 0; k < mf.Length; k++)
                Dsp.Ring(ex, metal, mf[k] * r.J(js, 0.05f), (0.32f - 0.019f * k) * r.R(0.7f, 1.2f), 1f / (float)Math.Sqrt(k + 1));
            Dsp.Saturate(metal, 2.2f);
            Dsp.Add(mix, metal, 0.55f * crunch);
            var grind = new float[n];
            for (int k = 0; k < 18; k++) Dsp.Burst(grind, r, t + cdur * Math.Pow(r.F(), 1.5), r.R(0.3f, 1f), 0.0005, r.R(0.004f, 0.02f), false);
            Dsp.Bp(grind, 2400f, 0.6f, 0);
            Dsp.Add(mix, grind, 0.5f * crunch);

            if (scrape > 0.3f)
            {
                var sc = new float[n];
                Dsp.Scrape(sc, r, t + 0.03, 0.55, 1f, 150f, false);
                var scb = Dsp.BpCopy(sc, 1800f, 0.7f, 0);
                for (int k = 3; k < 9; k++) Dsp.Ring(sc, scb, mf[k] * js, 0.08f, 0.03f);
                Dsp.Add(mix, scb, 0.45f * scrape);
            }

            // glass: shatter burst + tinkle tail
            var gl = new float[n];
            int gn = (int)(14 + 70 * glass);
            for (int k = 0; k < gn; k++)
            {
                double dt = 0.02 + (k < gn / 2 ? 0.2 * r.F() * r.F() : 0.1 + 0.95 * r.F() * r.F());
                float a = r.R(0.15f, 1f) * (float)Math.Exp(-dt / 0.35);
                Dsp.Tone(gl, t + dt, r.R(2500f, 9500f), r.R(0.02f, 0.12f), a, false);
            }
            if (glass > 1f) { Dsp.Burst(gl, r, t + 0.015, 2f, 0.0005, 0.05, false); }
            Dsp.Hp(gl, 1800f, 0.7f, 0);
            Dsp.Add(mix, gl, 0.25f * Math.Min(1f, glass + 0.4f));

            // debris: plastic pieces bouncing (decreasing intervals) + small clatter
            var db = new float[n];
            int pieces = (int)(2 + 5 * debris);
            for (int p = 0; p < pieces; p++)
            {
                double tb = t + 0.1 + 0.4 * r.F(), iv = r.R(0.06f, 0.14f);
                float a = r.R(0.3f, 1f), f = r.R(900f, 2800f);
                for (int b = 0; b < 6 && tb < 1.15; b++)
                {
                    Dsp.Tone(db, tb, f * r.J(1f, 0.02f), r.R(0.015f, 0.04f), a, false);
                    Dsp.Tone(db, tb, f * 2.3f, 0.012f, a * 0.4f, false);
                    tb += iv; iv *= 0.68; a *= 0.6f;
                }
            }
            Dsp.Add(mix, db, 0.12f * debris);
            Dsp.Hp(mix, 30f, 0.7f, 0);
            return Shot(name, mix, 0f);
        }

        static Pcm Handbrake(string name)
        {
            var r = new Rng(name, null);
            int n = M.N(0.34);
            var mix = new float[n];
            var ex = new float[n];
            var lo = new float[n];
            double t = 0.012, iv = 0.017;
            for (int k = 0; k < 8; k++)
            {
                float a = 0.55f + 0.06f * k + 0.1f * r.F();
                Dsp.Pulse(ex, t, a, 0.00008, false);
                Dsp.Pulse(lo, t, a, 0.0006, false);
                t += iv * r.J(1f, 0.1f);
                iv *= 1.13;
            }
            Dsp.Modes(ex, mix, new[] { 2920f, 4310f, 6080f, 7900f }, new[] { 0.01f, 0.008f, 0.006f, 0.004f }, new[] { 0.5f, 0.4f, 0.25f, 0.15f }, 1f, 1f);
            Dsp.Ring(lo, mix, 455f, 0.025f, 0.5f);
            Dsp.Ring(lo, mix, 1020f, 0.015f, 0.25f);
            var cab = new float[n];
            Dsp.Scrape(cab, r, 0.0, 0.26, 1f, 40f, false);
            Dsp.Bp(cab, 520f, 1.4f, 0);
            Dsp.Add(mix, cab, 0.12f);
            var end = new float[n];
            Dsp.Pulse(end, t + 0.006, 1f, 0.0015, false);
            Dsp.Ring(end, mix, 210f, 0.035f, 0.9f);
            Dsp.Ring(end, mix, 640f, 0.02f, 0.3f);
            Dsp.Hp(mix, 60f, 0.7f, 0);
            return Shot(name, mix, 0f);
        }

        // ================================================================== paper, stamp and parcel

        // The pad compresses just before the wooden plate bottoms out. A bright
        // spring clack lines up with the rebound of the passport seal on the HUD.
        static Pcm PassportStamp(string name)
        {
            var r = new Rng(name, null);
            int n = M.N(0.31);
            var pad = new float[n]; var spring = new float[n]; var mix = new float[n];
            Dsp.Pulse(pad, 0.008, 1f, 0.002, false);
            Dsp.Pulse(pad, 0.021, 0.58f, 0.001, false);
            Dsp.Modes(pad, mix, new[] { 137f, 264f, 373f, 751f }, new[] { 0.048f, 0.034f, 0.026f, 0.018f },
                new[] { 1.0f, 0.72f, 0.54f, 0.23f }, 1f, 1f);
            Dsp.Pulse(spring, 0.119, 0.67f, 0.00032, false);
            Dsp.Pulse(spring, 0.132, 0.25f, 0.0002, false);
            Dsp.Modes(spring, mix, new[] { 543f, 1223f, 2556f }, new[] { 0.027f, 0.019f, 0.013f },
                new[] { 0.55f, 0.38f, 0.21f }, 1f, 1f);
            var page = new float[n];
            Dsp.Scrape(page, r, 0.078, 0.122, 1f, 115f, false);
            Dsp.Bp(page, 3100f, 0.8f, 0);
            Dsp.Add(mix, page, 0.09f);
            Dsp.Hp(mix, 64f, 0.7f, 0);
            return Shot(name, mix, 0f);
        }

        static Pcm ParcelPickup(string name)
        {
            var r = new Rng(name, null);
            int n = M.N(0.52);
            var mix = new float[n];
            var sl = new float[n];
            Dsp.Scrape(sl, r, 0.01, 0.085, 1f, 180f, false);
            Dsp.Bp(sl, 1400f, 1.0f, 0);
            Dsp.Add(mix, sl, 0.35f);
            var ex = new float[n];
            Dsp.Pulse(ex, 0.09, 1f, 0.003, false);
            Dsp.Modes(ex, mix, new[] { 176f, 262f, 405f, 618f, 940f }, new[] { 0.08f, 0.06f, 0.045f, 0.03f, 0.02f },
                new[] { 1.4f, 1.0f, 0.7f, 0.45f, 0.25f }, r.R(0.95f, 1.05f), 1f);
            var ins = new float[n];
            Dsp.Pulse(ins, 0.135, 0.5f, 0.002, false);
            Dsp.Pulse(ins, 0.162, 0.25f, 0.002, false);
            Dsp.Ring(ins, mix, 148f, 0.03f, 1.0f);
            Dsp.Ring(ins, mix, 520f, 0.02f, 0.3f);
            var cr = new float[n];
            for (int k = 0; k < 26; k++) Dsp.Burst(cr, r, 0.07 + 0.25 * r.F(), r.R(0.1f, 1f) * r.F(), 0.00003, 0.0006, false);
            Dsp.Bp(cr, 3800f, 0.8f, 0);
            Dsp.Add(mix, cr, 0.18f);
            var air = new float[n];
            Dsp.Burst(air, r, 0.1, 1f, 0.03, 0.08, false);
            Dsp.Bp(air, 700f, 0.7f, 0);
            Dsp.Add(mix, air, 0.08f);
            Dsp.Hp(mix, 60f, 0.7f, 0);
            return Shot(name, mix, 0f);
        }

        static Pcm ParcelHandoff(string name)
        {
            var r = new Rng(name, null);
            int n = M.N(0.62);
            var mix = new float[n];
            var ex = new float[n];
            Dsp.Pulse(ex, 0.02, 1f, 0.004, false);
            Dsp.Pulse(ex, 0.034, 0.35f, 0.002, false);
            Dsp.Modes(ex, mix, new[] { 162f, 241f, 383f, 590f, 870f }, new[] { 0.07f, 0.055f, 0.04f, 0.03f, 0.02f },
                new[] { 1.3f, 1.0f, 0.65f, 0.4f, 0.2f }, 1f, 1f);
            // paper rustle: two gestures of crinkles over a soft swish
            var cr = new float[n];
            var sw = new float[n];
            double[] gs = { 0.11, 0.3 };
            double[] gd = { 0.16, 0.22 };
            for (int g = 0; g < 2; g++)
            {
                int cnt = 90 + r.I(60);
                for (int k = 0; k < cnt; k++)
                {
                    double u = r.F();
                    float env = (float)Math.Sin(Math.PI * u);
                    Dsp.Burst(cr, r, gs[g] + gd[g] * u, env * r.F() * r.F() * (g == 0 ? 1f : 0.7f), 0.00002, r.R(0.0002f, 0.0012f), false);
                }
                Dsp.Scrape(sw, r, gs[g], gd[g], g == 0 ? 1f : 0.7f, 70f, false);
            }
            Dsp.Bp(cr, 4200f, 0.6f, 0);
            Dsp.Bp(sw, 2600f, 0.7f, 0);
            Dsp.Add(mix, cr, 0.4f);
            Dsp.Add(mix, sw, 0.12f);
            Dsp.Hp(mix, 60f, 0.7f, 0);
            return Shot(name, mix, 0f);
        }
    }
}
