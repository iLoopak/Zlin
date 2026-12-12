using System;
using System.Collections.Generic;

// Street and café ambiences, drips, espresso machine, cups, trolleybus.
namespace Zvuk
{
    public static partial class Forge
    {
        /// <summary>Scale a layer to a relative RMS level (dB) so layer balance is explicit and seed-independent.</summary>
        static void Level(float[] x, float db)
        {
            float rms = Dsp.Rms(x);
            if (rms > 1e-12f) Dsp.Scale(x, M.Db(db) / rms);
        }

        static void Level2(float[] l, float[] r, float db)
        {
            float rms = (float)Math.Sqrt((Dsp.SumSq(l) + Dsp.SumSq(r)) / (l.Length + r.Length));
            if (rms > 1e-12f) { float g = M.Db(db) / rms; Dsp.Scale(l, g); Dsp.Scale(r, g); }
        }

        static void AddPan(float[] L, float[] R, float[] src, float pan, float g)
        {
            M.Pan(pan, out var gl, out var gr);
            for (int i = 0; i < src.Length; i++) { L[i] += g * gl * src[i]; R[i] += g * gr * src[i]; }
        }

        // ================================================================== street

        static Pcm AmbStreet(string name)
        {
            const double sec = 24.0;
            int n = M.N(sec), pre = M.N(1.0);
            var L = new float[n]; var R = new float[n];

            // drizzle hiss bed: partly shared, mostly independent per side
            {
                var r = new Rng(name, "bed");
                var l = Dsp.Noise(r, n, 0.85f); var rr = Dsp.Noise(r, n, 0.85f); var c = Dsp.Noise(r, n, 0.45f);
                Dsp.Add(l, c, 1f); Dsp.Add(rr, c, 1f);
                Biquad.Hp(450, 0.6).Apply2(l, rr, pre);
                Biquad.Lp(9500, 0.6).Apply2(l, rr, pre);
                Biquad.Peak(3600, 0.6, 3).Apply2(l, rr, pre);
                var mod = Dsp.Lfo(r, n, 1, 5, 3);
                for (int i = 0; i < n; i++) { float g = 1f + 0.12f * mod[i]; l[i] *= g; rr[i] *= g; }
                Level2(l, rr, -30f);
                Dsp.Add(L, l, 1f); Dsp.Add(R, rr, 1f);
            }

            // drops on pavement: thousands of tiny clicks in three spatial lanes, some puddle bubbles
            {
                var r = new Rng(name, "drops");
                var lanes = new[] { new float[n], new float[n], new float[n] };
                int cnt = (int)(sec * 720);
                for (int k = 0; k < cnt; k++)
                {
                    float a = r.F(); a = a * a * a;
                    Dsp.Burst(lanes[r.I(3)], r, r.F() * sec, a, 0.00002, r.R(0.0003f, 0.0016f), true);
                }
                int bub = (int)(sec * 24);
                for (int k = 0; k < bub; k++)
                {
                    float f0 = r.R(1900f, 4200f), a = 0.25f * r.F() * r.F();
                    Dsp.Glide(lanes[r.I(3)], r.F() * sec, f0, f0 * r.R(1.25f, 1.6f), 0.004, r.R(0.008f, 0.025f), a, 0.0002, true);
                }
                var dl = new float[n]; var dr = new float[n];
                AddPan(dl, dr, lanes[0], -0.8f, 1f); AddPan(dl, dr, lanes[1], 0f, 1f); AddPan(dl, dr, lanes[2], 0.8f, 1f);
                Biquad.Hp(1100, 0.7).Apply2(dl, dr, pre);
                Biquad.Lp(11000, 0.7).Apply2(dl, dr, pre);
                Level2(dl, dr, -29f);
                Dsp.Add(L, dl, 1f); Dsp.Add(R, dr, 1f);
            }

            // drops on parked cars: sparse metallic ticks and roof tonks
            {
                var r = new Rng(name, "cars");
                var cl = new float[n]; var cr = new float[n];
                int cnt = (int)(sec * 9);
                var lane = new[] { new float[n], new float[n], new float[n], new float[n] };
                float[] lanePan = { -0.75f, -0.25f, 0.35f, 0.8f };
                for (int k = 0; k < cnt; k++)
                {
                    var x = lane[r.I(4)];
                    double t = r.F() * sec;
                    float a = 0.3f + 0.7f * r.F() * r.F();
                    if (r.P(0.6f))
                    {
                        float f = r.R(2200f, 5200f);
                        Dsp.Tone(x, t, f, r.R(0.03f, 0.09f), a, true);
                        Dsp.Tone(x, t, f * r.R(2.5f, 2.9f), 0.025f, a * 0.35f, true);
                    }
                    else
                    {
                        float f = r.R(520f, 1200f);
                        Dsp.Tone(x, t, f, r.R(0.03f, 0.06f), a * 0.8f, true);
                        Dsp.Tone(x, t, f * 1.93f, 0.03f, a * 0.4f, true);
                        Dsp.Burst(x, r, t, a * 0.3f, 0.00002, 0.0008, true);
                    }
                }
                for (int j = 0; j < 4; j++) AddPan(cl, cr, lane[j], lanePan[j], 1f);
                Biquad.Hp(400, 0.7).Apply2(cl, cr, pre);
                Level2(cl, cr, -34f);
                Dsp.Add(L, cl, 1f); Dsp.Add(R, cr, 1f);
            }

            // gutter downpipe on the left: bubbly trickle through a hollow pipe resonance
            {
                var r = new Rng(name, "gutter");
                var x = new float[n];
                var rate = Dsp.Lfo(r, n, 2, 9, 4);
                int cnt = (int)(sec * 70);
                for (int k = 0; k < cnt; k++)
                {
                    double t = r.F() * sec;
                    float p = 0.5f + 0.5f * rate[(int)(t * M.SR) % n];
                    if (!r.P(0.25f + 0.75f * p)) continue;
                    float f0 = r.R(380f, 1500f);
                    Dsp.Glide(x, t, f0, f0 * r.R(1.15f, 1.45f), 0.006, r.R(0.015f, 0.045f), r.R(0.2f, 1f), 0.0004, true);
                }
                var flow = Dsp.LowNoise(r, n, 4, (lo, sr) => Biquad.Bp(650, 0.8, sr).Apply(lo, lo.Length));
                for (int i = 0; i < n; i++) x[i] += 0.12f * flow[i] * (0.6f + 0.4f * rate[i]);
                var pipe = Dsp.Comb(x, M.N(0.0037), 0.45f, 3000f, pre);
                var refl = new float[n];
                Dsp.AddAt(refl, pipe, M.N(0.011), 0.25f, true);
                Biquad.Hp(200, 0.7).Apply2(pipe, refl, pre);
                Dsp.Lp1(refl, 2500f, pre);
                var gl = new float[n]; var gr = new float[n];
                AddPan(gl, gr, pipe, -0.55f, 1f);
                AddPan(gl, gr, refl, 0.5f, 1f);
                Level2(gl, gr, -31f);
                Dsp.Add(L, gl, 1f); Dsp.Add(R, gr, 1f);
            }

            // distant traffic rumble + city hum (shaped at 1/8 rate, they live below 400 Hz)
            {
                var r = new Rng(name, "rumble");
                Action<float[], float> rumble = (lo, sr) =>
                {
                    var mid = (float[])lo.Clone();
                    Biquad.Bp(340, 0.7, sr).Apply(mid, mid.Length);
                    Biquad.Lp(140, 0.7, sr).Apply(lo, lo.Length); Biquad.Lp(140, 0.7, sr).Apply(lo, lo.Length);
                    Biquad.Hp(28, 0.7, sr).Apply(lo, lo.Length);
                    Level(lo, 0f); Level(mid, -9f);
                    Dsp.Add(lo, mid, 1f);
                };
                var tl = Dsp.LowNoise(r, n, 8, rumble); var tr = Dsp.LowNoise(r, n, 8, rumble);
                var ml = Dsp.Lfo(r, n, 1, 4, 3); var mr = Dsp.Lfo(r, n, 1, 4, 3);
                for (int i = 0; i < n; i++) { tl[i] *= 1f + 0.3f * ml[i]; tr[i] *= 1f + 0.3f * mr[i]; }
                var hum = Dsp.LowNoise(r, n, 8, (lo, sr) =>
                {
                    Biquad.Lp(75, 0.7, sr).Apply(lo, lo.Length); Biquad.Lp(75, 0.7, sr).Apply(lo, lo.Length);
                    Level(lo, -8f);
                    for (int i = 0; i < lo.Length; i++)
                    {
                        double t = i / (double)sr;
                        lo[i] += 0.03f * (float)Math.Sin(M.Tau * 50 * t) + 0.04f * (float)Math.Sin(M.Tau * 100 * t + 0.7);
                    }
                });
                Level2(tl, tr, -28f);
                Level(hum, -38f);
                for (int i = 0; i < n; i++) { L[i] += tl[i] + hum[i]; R[i] += tr[i] + hum[i]; }
            }

            // occasional distant pass-bys on the wet avenue: swell, pan sweep, slight Doppler and air absorption
            {
                var r = new Rng(name, "passby");
                var pl = new float[n]; var pr = new float[n];
                double[] tc = { 4.2, 12.6, 19.1 };
                for (int p = 0; p < tc.Length; p++)
                {
                    double w = r.R(1.1f, 1.8f);
                    float dir = r.P(0.5f) ? 1f : -1f, loud = r.R(0.6f, 1f);
                    int i0 = M.N(tc[p] - 4.5 * w), i1 = M.N(tc[p] + 4.5 * w);
                    var air = new Svf(2000, 0.6f); var lo = new Svf(160, 0.7f);
                    int j = ((i0 % n) + n) % n;
                    float al = 0f, ar = 0f, close = 0f;
                    for (int i = i0; i < i1; i++)
                    {
                        if (((i - i0) & 31) == 0)
                        {
                            double u = (i / (double)M.SR - tc[p]) / w;
                            close = (float)(1.0 / Math.Sqrt(1 + u * u));
                            float dop = 1f - 0.04f * (float)Math.Tanh(u);
                            air.Set((900f + 2600f * close * close) * dop, 0.6f);
                            lo.Set(150f * dop, 0.8f);
                            M.Pan(dir * (float)Math.Tanh(u * 0.9), out var gl, out var gr);
                            float a = loud * close * close;
                            al = a * gl; ar = a * gr;
                        }
                        float s = air.Lp(r.Bi()) * 0.9f + lo.Lp(r.Bi()) * 1.6f * close;
                        pl[j] += al * s; pr[j] += ar * s;
                        if (++j == n) j = 0;
                    }
                }
                Biquad.Hp(60, 0.7).Apply2(pl, pr, pre);
                Level2(pl, pr, -30f);
                Dsp.Add(L, pl, 1f); Dsp.Add(R, pr, 1f);
            }

            // gentle wind, gusting slowly (body shaped at 1/8 rate, airy part at full rate)
            {
                var r = new Rng(name, "wind");
                Action<float[], float> body = (lo, sr) =>
                {
                    Biquad.Lp(420, 0.7, sr).Apply(lo, lo.Length); Biquad.Lp(420, 0.7, sr).Apply(lo, lo.Length);
                    Biquad.Hp(70, 0.7, sr).Apply(lo, lo.Length);
                    Level(lo, 0f);
                };
                var wl = Dsp.LowNoise(r, n, 8, body); var wr = Dsp.LowNoise(r, n, 8, body);
                var al = Dsp.Noise(r, n, 1f); var ar = Dsp.Noise(r, n, 1f);
                Biquad.Bp(2600, 0.5).Apply2(al, ar, pre);
                Level2(al, ar, -14f);
                var gust = Dsp.Lfo(r, n, 1, 6, 4);
                for (int i = 0; i < n; i++)
                {
                    float g = 0.35f + 0.65f * M.Smooth(0.5f + 0.6f * gust[i]);
                    wl[i] = g * (wl[i] + al[i]); wr[i] = g * (wr[i] + ar[i]);
                }
                Level2(wl, wr, -33f);
                Dsp.Add(L, wl, 1f); Dsp.Add(R, wr, 1f);
            }
            return LoopOut(name, new[] { L, R }, -22f, -3f, 3f, 0f);
        }

        // ================================================================== drips

        static Pcm AmbDrips(string name)
        {
            var r = new Rng(name, null);
            const double sec = 6.0;
            int n = M.N(sec), pre = M.N(0.5);
            var x = new float[n];
            // quasi-regular intervals, rescaled so the wrap gap is just another interval
            var times = new List<double>();
            double t = 0;
            while (t < sec) { times.Add(t); t += Math.Max(0.17, Math.Min(0.9, 0.42 + 0.13 * r.G())); }
            double k = sec / t;
            double off = r.F() * 0.3;
            foreach (double t0 in times)
            {
                double tt = t0 * k + off;
                float a = r.R(0.45f, 1f);
                int kind = r.F() < 0.6f ? 0 : (r.F() < 0.6f ? 1 : 2);
                Drip(r, x, tt, a, kind);
                if (r.P(0.18f)) Drip(r, x, tt + r.R(0.04f, 0.085f), a * 0.35f, 0);
            }
            var bed = Dsp.Noise(r, n, 1f);
            Biquad.Bp(2500, 0.8).Apply(bed, pre);
            Level(bed, -46f);
            Biquad.Hp(150, 0.7).Apply(x, pre);
            Level(x, -24f);
            Dsp.Add(x, bed, 1f);
            return LoopOut(name, new[] { x }, -22f, -3f, 4f, 0f);
        }

        /// <summary>One drop: puddle (click + rising bubble), metal (ping), or dull pavement tick.</summary>
        static void Drip(Rng r, float[] x, double t, float a, int kind)
        {
            Dsp.Burst(x, r, t, a * 0.6f, 0.00002, 0.0005, true);
            if (kind == 0)
            {
                float f0 = r.R(900f, 2300f);
                Dsp.Glide(x, t + 0.002, f0, f0 * r.R(1.3f, 1.8f), 0.006, r.R(0.02f, 0.05f), a * 0.8f, 0.0003, true);
                for (int s = 0; s < 3; s++) Dsp.Burst(x, r, t + 0.003 + 0.02 * r.F(), a * 0.15f, 0.00002, 0.0006, true);
            }
            else if (kind == 1)
            {
                float f = r.R(1500f, 3600f);
                Dsp.Tone(x, t, f, r.R(0.12f, 0.25f), a * 0.55f, true, 0.0002);
                Dsp.Tone(x, t, f * r.R(2.6f, 2.95f), 0.08f, a * 0.25f, true, 0.0002);
                Dsp.Tone(x, t, r.R(380f, 620f), 0.06f, a * 0.25f, true, 0.0005);
            }
            else
            {
                Dsp.Burst(x, r, t, a * 0.9f, 0.0001, 0.003, true);
                Dsp.Tone(x, t, r.R(250f, 420f), 0.03f, a * 0.3f, true, 0.0008);
            }
        }

        // ================================================================== café

        static readonly float[][] Vowels =
        {
            new[] { 750f, 1300f, 2500f }, new[] { 520f, 1800f, 2550f }, new[] { 310f, 2200f, 2950f },
            new[] { 480f, 880f, 2450f }, new[] { 340f, 760f, 2350f }, new[] { 500f, 1450f, 2500f }
        };

        /// <summary>
        /// One spoken-like phrase with no words: glottal saw through three moving formants, random vowel/consonant
        /// sequence, declining intonation. Intelligibility is impossible by construction (random formant paths).
        /// Rendered at rate sr with the speaker's distance low-pass baked in.
        /// </summary>
        static float[] Phrase(Rng r, float f0, float fs, int syl, float sr, float lpHz)
        {
            const int cr = 32;
            var dur = new float[syl];
            double total = 0.05;
            for (int k = 0; k < syl; k++) { dur[k] = r.R(0.11f, 0.24f); total += dur[k]; }
            total += 0.12;
            int n = (int)(total * sr), nc = n / cr + 2;
            var F1 = new float[nc]; var F2 = new float[nc]; var F3 = new float[nc];
            var av = new float[nc]; var an = new float[nc]; var pf = new float[nc];
            float[] cur = { Vowels[5][0] * fs, Vowels[5][1] * fs, Vowels[5][2] * fs };
            double t = 0.05;
            for (int k = 0; k < syl; k++)
            {
                var vw = Vowels[r.I(Vowels.Length)];
                float[] tgt = { vw[0] * fs * r.R(0.92f, 1.08f), vw[1] * fs * r.R(0.92f, 1.08f), vw[2] * fs * r.R(0.95f, 1.05f) };
                int ct = r.I(4);          // 0 none, 1 plosive, 2 fricative, 3 nasal
                float locus = r.R(1100f, 2100f) * fs;
                float stress = (k == 0 || r.P(0.3f)) ? r.R(1.05f, 1.15f) : r.R(0.85f, 1f);
                int c0 = (int)(t * sr / cr), c1 = (int)((t + dur[k]) * sr / cr);
                for (int c = c0; c < c1 && c < nc; c++)
                {
                    float u = (c - c0) / (float)Math.Max(1, c1 - c0);
                    float on = ct == 0 ? 0.12f : 0.32f;
                    float g = M.Smooth(u / on);
                    float from1 = ct != 0 ? locus : cur[1];
                    F1[c] = cur[0] + (tgt[0] - cur[0]) * g;
                    F2[c] = from1 + (tgt[1] - from1) * g;
                    F3[c] = cur[2] + (tgt[2] - cur[2]) * g;
                    float env = M.Smooth(u / 0.2f) * M.Smooth((1f - u) / 0.3f);
                    float voiced = ct == 0 ? env : (u < on ? (ct == 3 ? 0.35f : (ct == 2 ? 0.12f : 0f)) : env);
                    av[c] = voiced * stress;
                    an[c] = ct == 2 && u < on ? 0.5f * M.Smooth(u / 0.05f) * M.Smooth((on - u) / 0.05f) :
                            (ct == 1 && u >= on && u < on + 0.06f ? 0.6f : 0f);
                    double tt = t + u * dur[k];
                    float decl = 1f + 0.12f * (float)(1 - 2 * tt / total);
                    pf[c] = f0 * decl * (stress > 1f ? 1f + 0.12f * (float)Math.Sin(Math.PI * u) : 1f);
                }
                cur = tgt;
                t += dur[k];
            }
            if (r.P(0.25f))
            {
                int c0 = Math.Max(0, (int)((t - dur[syl - 1] * 0.6) * sr / cr));
                for (int c = c0; c < nc; c++) pf[c] *= 1f + 0.18f * M.Clamp01((c - c0) / (float)Math.Max(1, nc - c0));
            }
            for (int c = 0; c < nc; c++) if (pf[c] <= 0f) pf[c] = f0;

            var y = new float[n];
            var s1 = new Svf(500, 6); var s2 = new Svf(1500, 9); var s3 = new Svf(2500, 11); var sn = new Svf(4500, 2);
            sn.Set(4500, 2, sr);
            float ph = r.F(), tilt = 0f, tk = M.Coef(900, sr), sav = 0f, san = 0f, sf = f0, jit = 0f, k1 = M.Coef(60, sr);
            for (int i = 0; i < n; i++)
            {
                int c = i / cr;
                if ((i & (cr - 1)) == 0)
                {
                    s1.Set(Math.Max(200f, F1[c]), 6f, sr); s2.Set(Math.Max(600f, F2[c]), 9f, sr); s3.Set(Math.Max(1500f, F3[c]), 11f, sr);
                    jit = 0.01f * r.Bi();
                }
                sav += k1 * (av[c] - sav); san += k1 * (an[c] - san); sf += k1 * (pf[c] - sf);
                float dt = sf * (1f + jit) / sr;
                ph += dt; if (ph >= 1f) ph -= 1f;
                float saw = 2f * ph - 1f - M.Blep(ph, dt);
                tilt += tk * (saw - tilt);
                float src = sav * (tilt + 0.04f * r.Bi());
                y[i] = s1.Bp(src) + 0.5f * s2.Bp(src) + 0.22f * s3.Bp(src) + san * 0.25f * sn.Bp(r.Bi());
            }
            Biquad.Lp(lpHz, 0.7, sr).Apply(y, 0);
            Biquad.Hp(120, 0.7, sr).Apply(y, 0);
            Dsp.Fade(y, (int)(0.01f * sr), (int)(0.04f * sr));
            return y;
        }

        /// <summary>Ceramic / spoon contact sounds shared by the café loop and the clink one-shots.</summary>
        static void Clink(Rng r, float[] x, double t, int kind, float amp, bool wrap)
        {
            float cup = r.R(1650f, 2350f), sau = r.R(1080f, 1500f), sp = r.R(1900f, 2700f);
            float[] cupR = { 1f, 2.32f, 4.03f, 6.1f }; float[] cupT = { 0.32f, 0.2f, 0.11f, 0.06f }; float[] cupG = { 1f, 0.6f, 0.35f, 0.2f };
            float[] sauR = { 1f, 1.63f, 2.71f, 3.9f, 5.3f }; float[] sauT = { 0.22f, 0.16f, 0.1f, 0.07f, 0.045f }; float[] sauG = { 0.8f, 0.7f, 0.5f, 0.35f, 0.2f };
            float[] spR = { 1f, 2.76f, 5.4f }; float[] spT = { 0.35f, 0.18f, 0.09f }; float[] spG = { 0.7f, 0.5f, 0.3f };
            Action<double, float, float, float[], float[], float[], float> hit = (tt, a, f, rr, tl, gg, damp) =>
            {
                for (int k = 0; k < rr.Length; k++) Dsp.Tone(x, tt, f * rr[k] * r.J(1f, 0.006f), tl[k] * damp, a * gg[k], wrap);
            };
            switch (kind)
            {
                case 0: // cup set on saucer: two rocking contacts and a tiny rattle
                {
                    double d = r.R(0.006f, 0.014f);
                    hit(t, amp, sau, sauR, sauT, sauG, 0.6f); hit(t, amp * 0.45f, cup, cupR, cupT, cupG, 0.4f);
                    Dsp.Burst(x, r, t, amp * 0.6f, 0.00002, 0.0006, wrap);
                    hit(t + d, amp * 0.5f, sau, sauR, sauT, sauG, 0.5f);
                    Dsp.Burst(x, r, t + d, amp * 0.3f, 0.00002, 0.0005, wrap);
                    if (r.P(0.6f)) hit(t + d + r.R(0.03f, 0.07f), amp * 0.15f, sau, sauR, sauT, sauG, 0.4f);
                    break;
                }
                case 1: // spoon taps on the cup rim
                {
                    int taps = 2 + r.I(2);
                    double tt = t;
                    for (int k = 0; k < taps; k++)
                    {
                        float a = amp * (k == 0 ? 1f : r.R(0.5f, 0.85f));
                        hit(tt, a, cup, cupR, cupT, cupG, 0.8f); hit(tt, a * 0.45f, sp, spR, spT, spG, 0.5f);
                        Dsp.Burst(x, r, tt, a * 0.5f, 0.00001, 0.0003, wrap);
                        tt += r.R(0.09f, 0.15f);
                    }
                    break;
                }
                case 2: // stirring: light ticks damped by the liquid + swirl
                {
                    int taps = 3 + r.I(3);
                    double tt = t;
                    for (int k = 0; k < taps; k++)
                    {
                        float a = amp * r.R(0.25f, 0.6f);
                        hit(tt, a, cup, cupR, cupT, cupG, 0.35f); hit(tt, a * 0.3f, sp, spR, spT, spG, 0.3f);
                        Dsp.Burst(x, r, tt, a * 0.3f, 0.00001, 0.0003, wrap);
                        tt += r.R(0.08f, 0.2f);
                    }
                    var sw = new float[M.N(tt - t + 0.2)];
                    Dsp.Scrape(sw, r, 0, (tt - t) + 0.15, amp * 0.06f, 25f, false);
                    Dsp.Bp(sw, 900f, 1.2f, 0);
                    Dsp.AddAt(x, sw, M.N(t), 1f, wrap);
                    break;
                }
                default: // spoon laid on the saucer, short slide
                {
                    hit(t, amp, sp, spR, spT, spG, 0.8f); hit(t, amp * 0.5f, sau, sauR, sauT, sauG, 0.5f);
                    Dsp.Burst(x, r, t, amp * 0.5f, 0.00001, 0.0004, wrap);
                    hit(t + 0.011, amp * 0.35f, sp, spR, spT, spG, 0.6f);
                    var sl = new float[M.N(0.12)];
                    Dsp.Scrape(sl, r, 0, 0.09, amp * 0.12f, 160f, false);
                    Dsp.Bp(sl, 3200f, 1.2f, 0);
                    Dsp.AddAt(x, sl, M.N(t + 0.014), 1f, wrap);
                    break;
                }
            }
        }

        static Pcm AmbCafe(string name)
        {
            const double sec = 20.0;
            const float Hs = M.Sr / 2;
            int n = M.N(sec), h = n / 2, pre = M.N(1.5), hpre = (int)(1.5f * Hs);
            var L = new float[n]; var R = new float[n];
            var hL = new float[h]; var hR = new float[h]; var hSend = new float[h];   // half-rate voices + room

            // ---- voices: two tables and the counter, turn-taking conversations (half rate: all below 3.5 kHz)
            {
                var r = new Rng(name, "voices");
                // f0, formant scale, pan, gain, low-pass, reverb send, table
                float[] f0 = { 112f, 208f, 226f, 98f, 128f, 192f };
                float[] fs = { 1.0f, 1.16f, 1.18f, 0.96f, 1.02f, 1.14f };
                float[] pan = { -0.5f, -0.22f, 0.32f, 0.55f, 0.72f, 0.05f };
                float[] gain = { 1.0f, 0.95f, 0.6f, 0.58f, 0.5f, 0.38f };
                float[] lp = { 3300f, 3400f, 2600f, 2500f, 2300f, 2000f };
                float[] wet = { 0.25f, 0.25f, 0.45f, 0.45f, 0.5f, 0.6f };
                int[] table = { 0, 0, 1, 1, 1, 2 };
                Action<int, float[], double, float> say = (v, ph, t, g) =>
                {
                    float rms = Dsp.Rms(ph);
                    if (rms < 1e-9f) return;
                    float k = g * gain[v] / rms;
                    M.Pan(pan[v], out var gl, out var gr);
                    int at = (int)(t * Hs);
                    float dry = k * (1f - wet[v] * 0.5f);
                    Dsp.AddAt(hL, ph, at, dry * gl, true);
                    Dsp.AddAt(hR, ph, at, dry * gr, true);
                    Dsp.AddAt(hSend, ph, at, k * wet[v], true);
                };
                for (int tb = 0; tb < 3; tb++)
                {
                    var who = new List<int>();
                    for (int v = 0; v < f0.Length; v++) if (table[v] == tb) who.Add(v);
                    double t = r.R(0f, 1.2f);
                    int sp = who[r.I(who.Count)];
                    while (t < sec - 0.3)
                    {
                        if (tb == 2 && r.P(0.5f)) { t += r.R(2f, 4f); continue; }
                        int phrases = 1 + r.I(tb == 2 ? 1 : 3);
                        for (int p = 0; p < phrases; p++)
                        {
                            var ph = Phrase(r, f0[sp] * r.R(0.95f, 1.05f), fs[sp], 3 + r.I(8), Hs, lp[sp]);
                            say(sp, ph, t, r.R(0.75f, 1.1f));
                            // the listener's short "mm" acknowledgements
                            if (who.Count > 1 && r.P(0.3f))
                            {
                                int ls = who[(who.IndexOf(sp) + 1) % who.Count];
                                var mm = Phrase(r, f0[ls], fs[ls] * 0.8f, 1, Hs, lp[ls]);
                                say(ls, mm, t + ph.Length / (double)Hs * r.R(0.3f, 0.8f), 0.35f);
                            }
                            t += ph.Length / (double)Hs + r.R(0.12f, 0.4f);
                        }
                        t += r.R(-0.15f, 0.7f);
                        if (who.Count > 1) { int nx; do nx = who[r.I(who.Count)]; while (nx == sp); sp = nx; }
                    }
                }
                float vr = (float)Math.Sqrt((Dsp.SumSq(hL) + Dsp.SumSq(hR)) / (2.0 * h));
                float g = M.Db(-17.5f) / Math.Max(1e-9f, vr);
                Dsp.Scale(hL, g); Dsp.Scale(hR, g); Dsp.Scale(hSend, g);
            }

            // ---- cups, saucers, spoons around the room (full rate, they sparkle)
            {
                var r = new Rng(name, "cups");
                var lanes = new[] { new float[n], new float[n], new float[n], new float[n] };
                float[] lp = { -0.6f, -0.1f, 0.4f, 0.75f };
                float[] near = { 1f, 0.7f, 0.5f, 0.4f };
                double t = r.R(0.2f, 0.8f);
                while (t < sec)
                {
                    int ln = r.I(4);
                    Clink(r, lanes[ln], t, r.I(4), near[ln] * r.R(0.4f, 1f), true);
                    t += r.Exp(0.9f) + 0.25;
                }
                var cl = new float[n]; var crr = new float[n]; var cs = new float[n];
                for (int j = 0; j < 4; j++) { AddPan(cl, crr, lanes[j], lp[j], 1f); Dsp.Add(cs, lanes[j], 0.35f + 0.15f * j); }
                Biquad.Lp(9000, 0.7).Apply2(cl, crr, pre);
                float cr = (float)Math.Sqrt((Dsp.SumSq(cl) + Dsp.SumSq(crr)) / (2.0 * n));
                float g = M.Db(-29f) / Math.Max(1e-9f, cr);
                Dsp.Add(L, cl, g); Dsp.Add(R, crr, g);
                Dsp.DownAdd(cs, hSend, g);
            }

            // ---- distant espresso steam, once
            {
                var r = new Rng(name, "steam");
                var st = new float[n];
                Steam(r, st, 8.6, 2.6, 1f, true);
                Dsp.Lp1(st, 5000f, pre);
                Level(st, -38f);
                AddPan(L, R, st, 0.15f, 0.6f);
                Dsp.DownAdd(st, hSend, 0.8f);
            }

            // ---- room at half rate: early reflections + short diffuse tail on everything with a send
            {
                Level(hSend, -24f);
                Dsp.Early(hSend, hL, hR, new[] { 4.3f, 7.9f, 11.6f, 15.2f, 19.7f, 26.1f, 33.4f },
                    new[] { 0.5f, 0.42f, 0.36f, 0.3f, 0.24f, 0.18f, 0.12f }, new[] { -0.7f, 0.6f, -0.3f, 0.8f, -0.9f, 0.2f, -0.4f }, true, Hs);
                new Fdn(19f, 0.62f, 4200f, 1, Hs).Process(hSend, hSend, hL, hR, 0.9f, hpre);
                Dsp.UpAdd(hL, 2, L, 1f); Dsp.UpAdd(hR, 2, R, 1f);
            }

            // ---- room tone: HVAC air and a fridge compressor hum (shaped at 1/4 rate)
            {
                var r = new Rng(name, "hum");
                Action<float[], float> hvac = (lo, sr) => { Biquad.Lp(650, 0.7, sr).Apply(lo, lo.Length); Biquad.Hp(60, 0.7, sr).Apply(lo, lo.Length); };
                var al = Dsp.LowNoise(r, n, 4, hvac); var ar = Dsp.LowNoise(r, n, 4, hvac);
                Level2(al, ar, -38f);
                var mod = Dsp.Lfo(r, n / 4, 1, 3, 2);
                var hum = Dsp.LowNoise(r, n, 4, (lo, sr) =>
                {
                    for (int i = 0; i < lo.Length; i++)
                    {
                        double t = i / (double)sr;
                        lo[i] = (1f + 0.15f * mod[i]) * (float)(Math.Sin(M.Tau * 50 * t) + 0.6 * Math.Sin(M.Tau * 100 * t + 0.4) +
                            0.3 * Math.Sin(M.Tau * 150 * t + 1.1) + 0.2 * Math.Sin(M.Tau * 200 * t + 2.0));
                    }
                });
                Level(hum, -40f);
                Dsp.Add(L, al, 1f); Dsp.Add(R, ar, 1f);
                AddPan(L, R, hum, 0.3f, 1f);
            }
            return LoopOut(name, new[] { L, R }, -22f, -3f, 3f, 0f);
        }

        /// <summary>Steam wand: purge burst, steady hiss with a wandering milk "screech" and gurgle.</summary>
        static void Steam(Rng r, float[] x, double t, double dur, float amp, bool wrap)
        {
            int i0 = M.N(t), len = M.N(dur);
            var hs = new Svf(4500, 0.8f); var sc = new Svf(2800, 7f); var gu = new Svf(500, 2f);
            float wob = r.F(), wf = r.R(0.4f, 0.9f), gl = 0f, gt = 0f;
            int hold = 0;
            for (int k = 0; k < len; k++)
            {
                float u = k / (float)len;
                float env = M.Smooth(u / 0.04f) * M.Smooth((1f - u) / 0.15f);
                float purge = (float)Math.Exp(-k / (0.12 * M.SR)) * 1.4f;
                if ((k & 31) == 0) sc.Set(2500f + 900f * M.Sin(wob + wf * k / M.Sr) + 200f * r.Bi(), 7f);
                if (--hold <= 0) { gt = r.F() * r.F(); hold = (int)(M.Sr * r.R(0.015f, 0.05f)); }
                gl += 0.002f * (gt - gl);
                float nz = r.Bi();
                float v = hs.Bp(nz) * (1f + purge) + 0.5f * sc.Bp(nz) * M.Smooth((u - 0.15f) / 0.2f) + 0.6f * gl * gu.Bp(r.Bi());
                Dsp.Put(x, i0 + k, amp * env * v, wrap);
            }
        }

        static Pcm CafeEspresso(string name)
        {
            var r = new Rng(name, null);
            int n = M.N(4.1);
            var mix = new float[n];
            // grinder: motor harmonics with spin-up/down, gritty bean crackle
            double g0 = 0.02, g1 = 1.3;
            var motor = new float[n];
            float ph = 0f;
            for (int i = M.N(g0); i < M.N(g1 + 0.25); i++)
            {
                double t = i / (double)M.SR;
                float sp = M.Smooth((float)((t - g0) / 0.09)) * (t > g1 ? (float)Math.Exp(-(t - g1) / 0.09) : 1f);
                float f = 228f * (0.4f + 0.6f * sp);
                ph += f / M.Sr; if (ph >= 1f) ph -= 1f;
                motor[i] = sp * (M.Sin(ph) * 0.4f + M.Sin(2f * ph) * 0.5f + M.Sin(3f * ph) * 0.3f + M.Sin(6f * ph) * 0.2f + M.Sin(11f * ph) * 0.12f + 0.25f * r.Bi());
            }
            Biquad.Bp(900, 0.5).Apply(motor, 0);
            Dsp.Add(mix, motor, 0.25f);
            var grit = new float[n];
            int cnt = 1400;
            for (int k = 0; k < cnt; k++)
            {
                double t = g0 + 0.06 + (g1 - g0 - 0.02) * r.F();
                Dsp.Burst(grit, r, t, r.F() * r.F(), 0.00002, r.R(0.0002f, 0.0012f), false);
            }
            Biquad.Bp(3000, 0.6).Apply(grit, 0);
            Dsp.Add(mix, grit, 0.7f);
            // steam wand
            var st = new float[n];
            Steam(r, st, 1.5, 2.5, 1f, false);
            Dsp.Add(mix, st, 0.35f);
            var ex = new float[n];
            Dsp.Pulse(ex, 1.47, 1f, 0.0003, false);
            Dsp.Modes(ex, mix, new[] { 1850f, 2900f, 4400f }, new[] { 0.03f, 0.02f, 0.012f }, new[] { 0.15f, 0.1f, 0.06f }, 1f, 1f);
            Dsp.Hp(mix, 80f, 0.7f, 0);
            var room = (float[])mix.Clone();
            Dsp.Room(room, mix, 17f, 0.5f, 4000f, 0.2f, 0.18f, false);
            return Shot(name, room, 0f);
        }

        static Pcm CafeClink(string name, int v)
        {
            var r = new Rng(name, null);
            int n = M.N(v == 2 ? 0.9 : 0.6);
            var x = new float[n];
            Clink(r, x, 0.004, v, 1f, false);
            Dsp.Lp(x, 12000f, 0.7f, 0);
            var y = (float[])x.Clone();
            Dsp.Room(y, x, 15f, 0.45f, 4500f, 0.18f, 0.12f, false);
            return Shot(name, y, 0f);
        }

        // ================================================================== trolleybus

        /// <summary>
        /// Traction drive at cruise: inverter carrier with motor sidebands, magnetic and gear whine, 100 Hz hum,
        /// rolling noise. Every partial is a multiple of 1/4 Hz, so the 4 s loop is sample-exact.
        /// </summary>
        static Pcm TrolleyWhine(string name)
        {
            var r = new Rng(name, null);
            const double sec = 4.0;
            int n = M.N(sec), pre = n;
            const double fm = 148.5, fc = 2240.0, fg = 611.75;
            double[] f = { fm * 2, fm * 4, fm * 6, fm * 12, fc, fc - 2 * fm, fc + 2 * fm, fc - 4 * fm, fc + 4 * fm, fg, fg * 2, 100, 200, 300 };
            float[] a = { 0.25f, 0.4f, 0.22f, 0.1f, 0.3f, 0.45f, 0.4f, 0.15f, 0.14f, 0.3f, 0.12f, 0.35f, 0.15f, 0.06f };
            var y = new float[n];
            var mods = new float[f.Length][];
            for (int k = 0; k < f.Length; k++) mods[k] = Dsp.Lfo(r, n, 1, 7, 3);
            var jit = Dsp.Lfo(r, n, 9, 31, 6);
            for (int k = 0; k < f.Length; k++)
            {
                double inc = f[k] / M.SR, p = r.F();
                float ak = a[k], beta = f[k] > 1000 ? 0.6f : 0.15f;
                var md = mods[k];
                for (int i = 0; i < n; i++)
                {
                    y[i] += ak * (1f + 0.25f * md[i]) * M.Sin((float)p + beta * jit[i]);
                    p += inc; if (p >= 1.0) p -= 1.0;
                }
            }
            // rough narrow-band noise around the carrier and the strongest motor order
            var nz = Dsp.Noise(r, n, 1f);
            var c1 = Dsp.BpCopy(nz, (float)fc, 25, pre);
            var c2 = Dsp.BpCopy(nz, (float)(fm * 4), 18, pre);
            Level(y, -6f);
            Level(c1, -18f); Level(c2, -20f);
            Dsp.Add(y, c1, 1f); Dsp.Add(y, c2, 1f);
            // rolling noise + body
            var roll = Dsp.Noise(r, n, 1f);
            Biquad.Lp(900, 0.7).Apply(roll, pre);
            Biquad.Peak(180, 1.0, 5).Apply(roll, pre);
            Biquad.Hp(40, 0.7).Apply(roll, pre);
            Level(roll, -9f);
            Dsp.Add(y, roll, 1f);
            var air = Dsp.Noise(r, n, 1f);
            Biquad.Bp(3000, 0.5).Apply(air, pre);
            Level(air, -22f);
            Dsp.Add(y, air, 1f);
            return LoopOut(name, new[] { y }, -18f, -3f, 2f, 0f);
        }

        /// <summary>Original three-tone door chime: Bb5 - F5 - G5, soft glassy FM through a small PA speaker.</summary>
        static Pcm TrolleyChime(string name)
        {
            var r = new Rng(name, null);
            int n = M.N(1.3);
            var x = new float[n];
            float[] notes = { 82f, 77f, 79f };
            double[] at = { 0.01, 0.24, 0.47 };
            float[] amp = { 0.9f, 0.8f, 1f };
            float[] len = { 0.55f, 0.55f, 0.8f };
            for (int k = 0; k < 3; k++)
            {
                var b = Bell(r, notes[k], len[k], 1.0f, 1.4f, 0.45f);
                Dsp.AddAt(x, b, M.N(at[k]), amp[k], false);
            }
            Biquad.Hp(450, 0.7).Apply(x, 0);
            Biquad.Lp(6000, 0.7).Apply(x, 0);
            Biquad.Peak(1800, 1.0, 3).Apply(x, 0);
            var y = (float[])x.Clone();
            Dsp.Room(y, x, 14f, 0.5f, 5000f, 0.2f, 0.18f, false);
            return Shot(name, y, 0f);
        }

        static Pcm TrolleyDoors(string name)
        {
            var r = new Rng(name, null);
            int n = M.N(1.55);
            var mix = new float[n];
            // valve click + pneumatic release
            var ex = new float[n];
            Dsp.Pulse(ex, 0.006, 1f, 0.0002, false);
            Dsp.Modes(ex, mix, new[] { 2200f, 3700f, 5100f }, new[] { 0.02f, 0.014f, 0.01f }, new[] { 0.3f, 0.2f, 0.12f }, 1f, 1f);
            var hiss = new float[n];
            Dsp.Burst(hiss, r, 0.01, 1f, 0.006, 0.16, false);
            var hiss2 = new float[n];
            Dsp.Burst(hiss2, r, 1.12, 0.55f, 0.01, 0.09, false);
            Dsp.Add(hiss, hiss2, 1f);
            var h1 = Dsp.BpCopy(hiss, 5200f, 0.7f, 0);
            var h2 = Dsp.BpCopy(hiss, 1600f, 0.9f, 0);
            Dsp.Add(mix, h1, 0.55f); Dsp.Add(mix, h2, 0.18f);
            // door leaves rolling/folding on their guides
            var roll = new float[n];
            Dsp.Scrape(roll, r, 0.08, 0.86, 1f, 22f, false);
            Biquad.Lp(650, 0.8).Apply(roll, 0);
            Biquad.Peak(240, 1.5, 6).Apply(roll, 0);
            Dsp.Add(mix, roll, 0.5f);
            var sq = new float[n];
            Dsp.Scrape(sq, r, 0.3, 0.4, 1f, 60f, false);
            Biquad.Bp(1900, 6).Apply(sq, 0);
            Dsp.Add(mix, sq, 0.06f);
            // leaves meeting: rubber-sealed thud, glass rattle, latch
            double tc = 0.95;
            var th = new float[n];
            Dsp.Pulse(th, tc, 1f, 0.004, false);
            Dsp.Pulse(th, tc + 0.012, 0.6f, 0.004, false);
            Dsp.Modes(th, mix, new[] { 92f, 158f, 276f, 411f }, new[] { 0.13f, 0.09f, 0.07f, 0.05f }, new[] { 1.6f, 1.0f, 0.6f, 0.4f }, 1f, 1f);
            var gl = new float[n];
            for (int k = 0; k < 5; k++) Dsp.Pulse(gl, tc + 0.004 + r.Exp(0.015f), r.R(0.2f, 0.6f), 0.0003, false);
            Dsp.Modes(gl, mix, new[] { 1240f, 2130f, 3050f }, new[] { 0.045f, 0.035f, 0.025f }, new[] { 0.14f, 0.1f, 0.06f }, 1f, 1f);
            var la = new float[n];
            Dsp.Pulse(la, tc + 0.03, 1f, 0.00015, false);
            Dsp.Modes(la, mix, new[] { 1900f, 3100f, 4600f }, new[] { 0.025f, 0.018f, 0.012f }, new[] { 0.3f, 0.2f, 0.12f }, 1f, 1f);
            Dsp.Hp(mix, 45f, 0.7f, 0);
            return Shot(name, mix, 0f);
        }
    }
}
