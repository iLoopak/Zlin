using System;
using System.Collections.Generic;

// Instruments, mission cues, UI blips, radio static and the in-car radio track "radio.night".
// All melodies, chord progressions and arrangements are original to this project.
namespace Zvuk
{
    public static partial class Forge
    {
        // ================================================================== instruments

        /// <summary>FM bell/mallet: carrier + modulator at ratio, decaying index, soft attack.</summary>
        static float[] Bell(Rng r, float midi, double len, float index, float ratio, float t60)
        {
            float f = M.Hz(midi);
            int n = M.N(len);
            var y = new float[n];
            float pc = 0f, pm = r.F(), p2 = 0f, dc = f / M.Sr, dm = f * ratio / M.Sr, d2 = f * 2.76f / M.Sr;
            float kI = M.Tc(0.12), I = index, kA = M.Decay(t60), A = 1f, k2 = M.Decay(t60 * 0.35f), A2 = 0.18f, at = 0f, ka = M.Coef(160);
            for (int i = 0; i < n; i++)
            {
                at += ka * (1f - at);
                y[i] = at * (A * M.Sin(pc + (I + 0.15f * index) * M.Sin(pm)) + A2 * M.Sin(p2));
                pc += dc; if (pc >= 1f) pc -= 1f;
                pm += dm; if (pm >= 1f) pm -= 1f;
                p2 += d2; if (p2 >= 1f) p2 -= 1f;
                I *= kI; A *= kA; A2 *= k2;
            }
            Dsp.Fade(y, 0, Math.Min(n / 4, M.N(0.05)));
            return y;
        }

        /// <summary>Electric-piano-like FM voice: 1:1 body plus a 14:1 "tine" transient, velocity -> brightness.</summary>
        static float[] EpNote(float midi, int len, float vel, float sr)
        {
            float f = M.Hz(midi);
            int rel = (int)(0.28f * sr), n = len + rel;
            var y = new float[n];
            float pc = 0f, pm = 0f, pt = 0f, dc = f / sr, dt = f * 14f / sr;
            float I1 = 0.35f + 1.3f * vel, k1 = M.Tc(0.45, sr), I2 = 0.9f * vel, k2 = M.Tc(0.018, sr);
            float A = 1f, kA = M.Tc(1.6 + Math.Max(0, 72 - midi) * 0.04, sr), at = 0f, ka = M.Coef(250, sr);
            int tineEnd = Math.Min(n, (int)(0.15f * sr));
            for (int i = 0; i < n; i++)
            {
                at += ka * (1f - at);
                float env = at * A * (i < len ? 1f : 0.5f + 0.5f * (float)Math.Cos(Math.PI * (i - len) / rel));
                float mod = (I1 + 0.12f) * M.Sin(pm);
                if (i < tineEnd) { mod += I2 * M.Sin(pt); pt += dt; if (pt >= 1f) pt -= 1f; I2 *= k2; }
                y[i] = env * M.Sin(pc + mod);
                pc += dc; if (pc >= 1f) pc -= 1f;
                pm += dc; if (pm >= 1f) pm -= 1f;
                I1 *= k1; A *= kA;
            }
            Biquad.Lp(5200, 0.7, sr).Apply(y, 0);
            return y;
        }

        /// <summary>Muted FM pluck (kalimba / palm-muted guitar hybrid).</summary>
        static float[] Pluck(Rng r, float midi, double len, float vel, float decay)
        {
            float f = M.Hz(midi);
            int n = M.N(len);
            var y = new float[n];
            float pc = 0f, pm = 0f, dc = f / M.Sr, dm = 2f * f / M.Sr;
            float I = 0.8f + 1.4f * vel, kI = M.Tc(0.03), A = vel, kA = M.Tc(decay), at = 0f, ka = M.Coef(700);
            for (int i = 0; i < n; i++)
            {
                at += ka * (1f - at);
                y[i] = at * A * M.Sin(pc + (I + 0.1f) * M.Sin(pm));
                pc += dc; if (pc >= 1f) pc -= 1f;
                pm += dm; if (pm >= 1f) pm -= 1f;
                I *= kI; A *= kA;
            }
            Dsp.Burst(y, r, 0, 0.05f * vel, 0.00002, 0.001, false);
            Dsp.Fade(y, 0, Math.Min(n / 4, M.N(0.03)));
            return y;
        }

        /// <summary>Round bass: sine with plucked 2nd/3rd harmonics, gentle saturation.</summary>
        static float[] BassNote(float midi, int len, float vel, float sr)
        {
            float f = M.Hz(midi);
            int rel = (int)(0.06f * sr), n = len + rel;
            var y = new float[n];
            float p = 0f, d = f / sr;
            float h2 = 0.35f, k2 = M.Tc(0.06, sr), h3 = 0.22f, k3 = M.Tc(0.04, sr), sus = 0.25f, ks = M.Tc(0.25, sr), body = 1f, kb = M.Tc(3.0, sr);
            float at = 0f, ka = M.Coef(120, sr);
            for (int i = 0; i < n; i++)
            {
                at += ka * (1f - at);
                float env = vel * at * body * (0.75f + sus) * (i < len ? 1f : 0.5f + 0.5f * (float)Math.Cos(Math.PI * (i - len) / rel));
                float s = M.Sin(p) + (0.18f + h2) * M.Sin(2f * p) + (0.05f + h3) * M.Sin(3f * p);
                y[i] = env * M.Tanh(1.2f * s) * 0.8f;
                p += d; if (p >= 1f) p -= 1f;
                h2 *= k2; h3 *= k3; sus *= ks; body *= kb;
            }
            Biquad.Lp(1400, 0.7, sr).Apply(y, 0);
            Biquad.Hp(32, 0.7, sr).Apply(y, 0);
            return y;
        }

        /// <summary>Mellow lead: soft FM with a hollow 2nd carrier and delayed vibrato.</summary>
        static float[] LeadNote(float midi, int len, float vel, float sr)
        {
            float f = M.Hz(midi);
            int rel = (int)(0.16f * sr), n = len + rel;
            var y = new float[n];
            float pc = 0f, pm = 0f, p2 = 0f, vib = 0f;
            float I = 0.9f, kI = M.Tc(0.3, sr), at = 0f, ka = M.Coef(30, sr), A = 1f, kA = M.Tc(4.0, sr);
            for (int i = 0; i < n; i++)
            {
                float t = i / sr;
                at += ka * (1f - at);
                float vd = 0.0105f * M.Smooth((t - 0.22f) / 0.3f);
                float fr = f * (1f + vd * M.Sin(vib));
                vib += 5.2f / sr; if (vib >= 1f) vib -= 1f;
                float env = vel * at * A * (i < len ? 1f : 0.5f + 0.5f * (float)Math.Cos(Math.PI * (i - len) / rel));
                y[i] = env * (M.Sin(pc + (I + 0.3f) * M.Sin(pm)) + 0.18f * M.Sin(p2));
                float dc = fr / sr;
                pc += dc; if (pc >= 1f) pc -= 1f;
                pm += dc; if (pm >= 1f) pm -= 1f;
                p2 += 2f * dc; if (p2 >= 1f) p2 -= 1f;
                I *= kI; A *= kA;
            }
            return y;
        }

        /// <summary>Warm pad chord: two detuned band-limited saws per note, one per side, slow attack/release.</summary>
        static void PadChord(float[] midis, int len, float sr, out float[] L, out float[] R)
        {
            int rel = (int)(1.3f * sr), n = len + rel, att = (int)(0.7f * sr);
            L = new float[n]; R = new float[n];
            var env = new float[n];
            for (int i = 0; i < n; i++)
                env[i] = i < att ? M.Smooth(i / (float)att) : (i < len ? 1f : 0.5f + 0.5f * (float)Math.Cos(Math.PI * (i - len) / rel));
            for (int k = 0; k < midis.Length; k++)
            {
                float f = M.Hz(midis[k]);
                for (int side = 0; side < 2; side++)
                {
                    var o = side == 0 ? L : R;
                    float d = f * (side == 0 ? 0.9965f : 1.0035f) / sr, p = (k * 0.37f + side * 0.61f) % 1f;
                    for (int i = 0; i < n; i++)
                    {
                        o[i] += env[i] * (2f * p - 1f - M.Blep(p, d));
                        p += d; if (p >= 1f) p -= 1f;
                    }
                }
            }
        }

        // ---- drums (pre-rendered variants, placed as copies)

        static float[] Kick(Rng r, float vel)
        {
            int n = M.N(0.45);
            var y = new float[n];
            Dsp.Glide(y, 0, 132f, 47f, 0.03, 0.55, 1f, 0.0008, false);
            Dsp.Burst(y, r, 0, 0.25f, 0.0001, 0.002, false);
            Dsp.Lp(y, 3500f, 0.7f, 0);
            Dsp.Saturate(y, 1.6f);
            Dsp.Scale(y, vel);
            Dsp.Fade(y, 0, M.N(0.05));
            return y;
        }

        static float[] Snare(Rng r, float vel, bool ghost)
        {
            int n = M.N(0.38);
            var y = new float[n];
            if (!ghost)
            {
                Dsp.Tone(y, 0, r.R(180f, 192f), 0.12f, 0.45f, false, 0.0005);
                Dsp.Tone(y, 0, r.R(285f, 300f), 0.08f, 0.22f, false, 0.0005);
                var nz = new float[n];
                Dsp.Burst(nz, r, 0, 1f, 0.001, 0.065, false);
                Dsp.Bp(nz, 2200f, 0.6f, 0);
                Dsp.Add(y, nz, 1.1f);
            }
            var br = new float[n];
            Dsp.Burst(br, r, 0, 1f, ghost ? 0.012 : 0.006, ghost ? 0.06 : 0.11, false);
            Dsp.Bp(br, 4300f, 0.7f, 0);
            Dsp.Add(y, br, ghost ? 1.2f : 0.9f);
            Dsp.Lp(y, 8500f, 0.7f, 0);
            Dsp.Scale(y, vel);
            Dsp.Fade(y, 0, M.N(0.05));
            return y;
        }

        static float[] Hat(Rng r, float vel, bool open)
        {
            int n = M.N(open ? 0.4 : 0.12);
            var y = new float[n];
            Dsp.Burst(y, r, 0, 1f, 0.0002, open ? 0.06 : r.R(0.006f, 0.011f), false);
            Dsp.Hp(y, 6800f, 0.7f, 0);
            Dsp.Pk(y, 8300f, 4f, 6f, 0);
            Dsp.Lp(y, 12500f, 0.7f, 0);
            Dsp.Scale(y, vel);
            Dsp.Fade(y, 0, M.N(0.02));
            return y;
        }

        static float[] Rim(Rng r, float vel)
        {
            int n = M.N(0.12);
            var y = new float[n];
            Dsp.Tone(y, 0, 1720f, 0.03f, 0.6f, false);
            Dsp.Tone(y, 0, 2470f, 0.02f, 0.35f, false);
            Dsp.Tone(y, 0, 480f, 0.04f, 0.5f, false, 0.0003);
            Dsp.Burst(y, r, 0, 0.5f, 0.00002, 0.0007, false);
            Dsp.Scale(y, vel);
            Dsp.Fade(y, 0, M.N(0.02));
            return y;
        }

        // ================================================================== radio.night

        struct Hit
        {
            public float[] S;
            public int P;
            public float G;
            public Hit(float[] s, int p, float g) { S = s; P = p; G = g; }
        }

        /// <summary>Gain that brings a list of (mostly non-overlapping) hits to a loop RMS of db, from summed energy.</summary>
        static float HitGain(List<Hit> hits, int n, float db, Dictionary<float[], double> cache)
        {
            double e = 0;
            foreach (var h in hits)
            {
                double s;
                if (!cache.TryGetValue(h.S, out s)) { s = Dsp.SumSq(h.S); cache[h.S] = s; }
                e += h.G * h.G * s;
            }
            return e > 0 ? M.Db(db) / (float)Math.Sqrt(e / n) : 0f;
        }

        static void PlaceHits(List<Hit> hits, float[] dst, float g)
        {
            foreach (var h in hits) Dsp.AddAt(dst, h.S, h.P, g * h.G, true);
        }

        /// <summary>
        /// "Noční linka": original late-night instrumental, D minor, 87.5 BPM, 48 bars = one exact loop (131.7 s).
        /// Intro, groove, motif, breakdown, groove B, motif B, outro that flows back into the intro.
        /// Drums, hats and bass run at 44.1 kHz; keys, pad, lead, delay and reverb run on a 22.05 kHz layer
        /// (everything there is darker than 6 kHz) that is interpolated up at the end.
        /// Notes, delays and reverb tails are written circularly, so the wrap is just another bar line.
        /// </summary>
        static Pcm RadioNight(string name)
        {
            Prof.T(null);
            const int Beat = 30240, Bar = Beat * 4, Bars = 48, Step = Beat / 4, HBeat = Beat / 2;
            const float Hs = M.Sr / 2;
            int n = Bar * Bars, h = n / 2;
            var r = new Rng(name, "arr");
            var L = new float[n]; var R = new float[n];

            Func<int, int> sec = b => b < 4 ? 0 : b < 12 ? 1 : b < 20 ? 2 : b < 28 ? 3 : b < 36 ? 4 : b < 44 ? 5 : 6;
            Func<int, int, int> pos = (b, s) => b * Bar + (s / 2) * (Beat / 2) + ((s & 1) == 1 ? (int)(0.56 * Beat / 2) : 0);

            // chords: [Dm9, Bbmaj9, Gm9, A7sus4, A7b9, Am11]
            float[][] voic =
            {
                new[] { 53f, 57f, 60f, 64f }, new[] { 53f, 57f, 60f, 62f }, new[] { 53f, 57f, 58f, 62f },
                new[] { 55f, 57f, 62f, 64f }, new[] { 55f, 58f, 61f, 64f }, new[] { 55f, 60f, 62f, 64f }
            };
            float[] root = { 38f, 34f, 31f, 33f, 33f, 33f };
            Func<int, int, int> chordAt = (b, s) =>
            {
                int k = b & 3;
                if (k == 3) return s < 8 ? 3 : 4;
                if (sec(b) == 3) return k == 0 ? 1 : (k == 1 ? 5 : 2);
                return k;
            };
            var energy = new Dictionary<float[], double>();

            Prof.T("----");
            // ---- drums: pre-rendered variants placed as copies, swung 16ths, light humanising
            var kicks = new[] { Kick(r, 1f), Kick(r, 0.95f), Kick(r, 0.9f) };
            var snares = new[] { Snare(r, 1f, false), Snare(r, 0.95f, false), Snare(r, 0.9f, false), Snare(r, 1f, false) };
            var ghosts = new[] { Snare(r, 1f, true), Snare(r, 1f, true), Snare(r, 1f, true) };
            var hc = new[] { Hat(r, 1f, false), Hat(r, 1f, false), Hat(r, 1f, false), Hat(r, 1f, false) };
            var ho = new[] { Hat(r, 1f, true), Hat(r, 1f, true) };
            var rims = new[] { Rim(r, 1f), Rim(r, 1f) };
            var drums = new List<Hit>(); var hats = new List<Hit>(); var roomHits = new List<Hit>();
            Action<List<Hit>, float[], int, float, float> hit = (list, smp, p, vel, jitMs) =>
            {
                int at = p + (int)(r.Bi() * jitMs * 44.1f);
                list.Add(new Hit(smp, at, vel));
                if (list == drums && (Array.IndexOf(snares, smp) >= 0 || Array.IndexOf(rims, smp) >= 0)) roomHits.Add(new Hit(smp, at, vel));
            };
            for (int b = 0; b < Bars; b++)
            {
                int s = sec(b);
                bool full = s == 1 || s == 2 || s == 4 || s == 5 || (s == 6 && b < 46);
                float hv = s == 2 || s == 5 ? 0.85f : 1f;
                if (full)
                {
                    float dv = s == 6 ? 0.8f : 1f;
                    hit(drums, kicks[r.I(3)], pos(b, 0), 1f * dv, 0.5f);
                    hit(drums, kicks[r.I(3)], pos(b, 10), 0.8f * dv, 1f);
                    if ((b & 1) == 1) hit(drums, kicks[r.I(3)], pos(b, 7), 0.55f * dv, 1.5f);
                    if ((b & 3) == 3 && s != 6) hit(drums, kicks[r.I(3)], pos(b, 13), 0.5f * dv, 1.5f);
                    hit(drums, snares[r.I(4)], pos(b, 4), 0.9f * dv, 2f);
                    hit(drums, snares[r.I(4)], pos(b, 12), 0.95f * dv, 2f);
                    float gp = s == 4 ? 0.5f : 0.3f;
                    foreach (int g in new[] { 2, 7, 9, 15 }) if (r.P(gp)) hit(drums, ghosts[r.I(3)], pos(b, g), r.R(0.15f, 0.32f), 3f);
                    float p16 = s == 4 ? 0.55f : 0.3f;
                    for (int st = 0; st < 16; st++)
                    {
                        if ((st & 1) == 0)
                        {
                            bool open = s == 4 && st == 14 && (b & 3) == 3;
                            float v = (st & 3) == 0 ? 0.5f : 0.36f;
                            hit(hats, open ? ho[r.I(2)] : hc[r.I(4)], pos(b, st), v * hv * r.R(0.85f, 1.1f), 2f);
                        }
                        else if (r.P(p16)) hit(hats, hc[r.I(4)], pos(b, st), r.R(0.15f, 0.27f) * hv, 2.5f);
                    }
                }
                else if ((s == 0 && b >= 2) || s == 6)
                {
                    for (int st = 0; st < 16; st += 2) hit(hats, hc[r.I(4)], pos(b, st), ((st & 3) == 0 ? 0.32f : 0.22f) * r.R(0.85f, 1.1f), 2f);
                    if (s == 6 || b == 3) hit(drums, rims[r.I(2)], pos(b, 12), 0.35f, 2f);
                }
                else if (s == 3)
                {
                    bool build = b >= 24;
                    for (int st = 0; st < 16; st += 2) hit(hats, hc[r.I(4)], pos(b, st), ((st & 3) == 0 ? 0.3f : 0.2f) * (build ? 1.15f : 1f), 2f);
                    if (build) for (int st = 1; st < 16; st += 2) if (r.P(0.4f)) hit(hats, hc[r.I(4)], pos(b, st), r.R(0.12f, 0.2f), 2.5f);
                    hit(drums, rims[r.I(2)], pos(b, 12), 0.5f, 2f);
                    if (build) { hit(drums, kicks[r.I(3)], pos(b, 0), 0.8f, 0.5f); hit(drums, rims[r.I(2)], pos(b, 4), 0.45f, 2f); }
                    if (b == 27) for (int st = 8; st < 16; st++) hit(drums, ghosts[r.I(3)], pos(b, st), 0.15f + 0.06f * (st - 8), 2f);
                }
            }
            float gDrums = HitGain(drums, n, -20.5f, energy);
            PlaceHits(drums, L, gDrums); PlaceHits(drums, R, gDrums);
            {
                float gh = HitGain(hats, n, -30f, energy);
                M.Pan(0.25f, out var hl, out var hr);
                PlaceHits(hats, L, gh * hl * 1.41f); PlaceHits(hats, R, gh * hr * 1.41f);
            }

            Prof.T("----");
            // ---- half-rate layer
            var hL = new float[h]; var hR = new float[h]; var ep = new float[h]; var lead = new float[h]; var send = new float[h];
            Func<int, int, int> hpos = (b, s) => pos(b, s) / 2;

            // pad: cached chords, then a slow section-automated low-pass (circular)
            {
                var cache = new Dictionary<int, float[][]>();
                float[] padLvl = { 1f, 0.35f, 0.6f, 1f, 0.4f, 0.65f, 0.9f };
                for (int b = 0; b < Bars; b++)
                {
                    int s = sec(b);
                    int[] starts = (b & 3) == 3 ? new[] { 0, 8 } : new[] { 0 };
                    foreach (int st in starts)
                    {
                        int c = chordAt(b, st), steps = (b & 3) == 3 ? 8 : 16;
                        int key = c * 100 + steps;
                        float[][] pc;
                        if (!cache.TryGetValue(key, out pc))
                        {
                            var v = voic[c];
                            PadChord(new[] { v[1] + 12f, v[2] + 12f, v[3] + 12f }, steps * Step / 2, Hs, out var pl, out var pr);
                            pc = new[] { pl, pr };
                            cache[key] = pc;
                        }
                        Dsp.AddAt(hL, pc[0], hpos(b, st), padLvl[s], true);
                        Dsp.AddAt(hR, pc[1], hpos(b, st), padLvl[s], true);
                    }
                }
                var cutAt = new float[Bars + 1];
                for (int b = 0; b < Bars; b++)
                {
                    int s = sec(b);
                    cutAt[b] = s == 0 ? 650f + 40f * b : s == 1 ? 750f : s == 2 ? 950f : s == 3 ? 750f + 220f * (b - 20) : s == 4 ? 900f : s == 5 ? 1100f : 1050f - 100f * (b - 44);
                }
                cutAt[Bars] = cutAt[0];
                var lfo = Dsp.Lfo(new Rng(name, "padlfo"), h, 3, 7, 2);
                var fl = new Svf(800, 0.9f); var fr = new Svf(800, 0.9f);
                int pre = (int)(2.0f * Hs), hbar = Bar / 2;
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = pass == 0 ? h - pre : 0; i < h; i++)
                    {
                        if ((i & 31) == 0)
                        {
                            float bp = i / (float)hbar; int b0 = (int)bp;
                            float c = M.Lerp(cutAt[b0], cutAt[b0 + 1], M.Smooth(bp - b0)) * (1f + 0.2f * lfo[i]);
                            fl.Set(c, 0.9f, Hs); fr.Set(c, 0.9f, Hs);
                        }
                        float a = fl.Lp(hL[i]), b2 = fr.Lp(hR[i]);
                        if (pass == 1) { hL[i] = a; hR[i] = b2; }
                    }
                }
                Level2(hL, hR, -28f);
            }

            Prof.T("electric");
            // electric piano comping (velocity in three layers, per-hit variation as gain)
            {
                var cache = new Dictionary<long, float[]>();
                int[][] epR =
                {
                    new[] { 0, 16 }, new[] { 0, 6, 6, 3, 10, 6 }, new[] { 0, 14 }, new[] { 0, 16 },
                    new[] { 0, 3, 3, 3, 8, 5, 14, 2 }, new[] { 0, 7, 8, 8 }, new[] { 0, 16 }
                };
                float[] epV = { 0.4f, 0.6f, 0.5f, 0.4f, 0.6f, 0.5f, 0.4f };
                for (int b = 0; b < Bars; b++)
                {
                    int s = sec(b);
                    var pat = epR[s];
                    for (int k = 0; k < pat.Length; k += 2)
                    {
                        int st = pat[k], len = pat[k + 1];
                        var segs = new List<int[]>();
                        if ((b & 3) == 3 && st < 8 && st + len > 8) { segs.Add(new[] { st, 8 - st }); segs.Add(new[] { 8, st + len - 8 }); }
                        else segs.Add(new[] { st, len });
                        foreach (var sg in segs)
                        {
                            var ch = voic[chordAt(b, sg[0])];
                            float v = epV[s];
                            float g = (sg[0] == 0 ? 1f : 0.85f) * r.R(0.9f, 1.08f);
                            int ln = sg[1] * Step / 2 - (int)(0.02f * Hs);
                            for (int q = 0; q < ch.Length; q++)
                            {
                                long key = ((long)(ch[q] * 4) << 32) | ((long)ln << 4) | (long)(v * 10);
                                float[] o;
                                if (!cache.TryGetValue(key, out o)) { o = EpNote(ch[q], ln, v, Hs); cache[key] = o; }
                                Dsp.AddAt(ep, o, hpos(b, sg[0]) + (int)((0.004f * q + 0.003f * r.F()) * Hs), g, true);
                            }
                        }
                    }
                }
                Level(ep, -24f);
            }

            Prof.T("lead");
            // lead motif (bar-in-phrase, beat, beats, midi)
            {
                float[] motifA =
                {
                    0, 0.5f, 0.5f, 69, 0, 1, 0.5f, 72, 0, 1.5f, 2, 74,
                    1, 0, 1, 77, 1, 1, 0.5f, 76, 1, 1.5f, 0.5f, 74, 1, 2, 1.5f, 72,
                    2, 0.5f, 0.5f, 70, 2, 1, 1, 74, 2, 2, 2, 69,
                    3, 1.5f, 0.5f, 69, 3, 2, 1, 76, 3, 3, 1, 73,
                    4, 0, 1, 74, 4, 1, 0.5f, 77, 4, 1.5f, 2.5f, 81,
                    5, 0.5f, 0.5f, 79, 5, 1, 0.5f, 77, 5, 1.5f, 0.5f, 74, 5, 2, 2, 72,
                    6, 0, 1, 74, 6, 1, 1, 70, 6, 2, 1.5f, 69, 6, 3.5f, 0.5f, 67,
                    7, 0, 3, 69
                };
                float[] motifB =
                {
                    0, 0.5f, 0.5f, 69, 0, 1, 0.5f, 72, 0, 1.5f, 1, 74, 0, 2.5f, 1.5f, 77,
                    1, 0.5f, 0.5f, 76, 1, 1, 0.5f, 74, 1, 1.5f, 0.5f, 72, 1, 2, 2, 69,
                    2, 0, 0.5f, 70, 2, 0.5f, 0.5f, 72, 2, 1, 1.5f, 74, 2, 3, 1, 77,
                    3, 0, 1.5f, 76, 3, 2, 0.5f, 73, 3, 2.5f, 1.5f, 76,
                    4, 0, 1.5f, 81, 4, 2, 0.5f, 79, 4, 2.5f, 1.5f, 77,
                    5, 0.5f, 0.5f, 74, 5, 1, 0.5f, 77, 5, 1.5f, 2, 76,
                    6, 0, 1, 74, 6, 1, 0.5f, 72, 6, 1.5f, 0.5f, 70, 6, 2, 2, 69,
                    7, 0, 2, 69, 7, 2.5f, 1, 73
                };
                float[] frag =
                {
                    0, 1, 0.5f, 74, 0, 1.5f, 2.5f, 77, 1, 2, 2, 76, 2, 1, 3, 74, 3, 2, 2, 73,
                    4, 1, 0.5f, 72, 4, 1.5f, 2.5f, 74, 5, 2, 2, 72, 6, 0.5f, 3.5f, 70, 7, 1, 2, 69
                };
                Action<float[], int, float> phrase = (mt, bar0, vel) =>
                {
                    for (int k = 0; k < mt.Length; k += 4)
                    {
                        int b = bar0 + (int)mt[k];
                        int p = (b * Bar + (int)(mt[k + 1] * Beat)) / 2 + (int)(r.Bi() * 0.004f * Hs);
                        int ln = (int)(mt[k + 2] * HBeat) - (int)(0.03f * Hs);
                        Dsp.AddAt(lead, LeadNote(mt[k + 3], ln, vel * r.R(0.88f, 1.05f), Hs), p, 1f, true);
                    }
                };
                phrase(motifA, 12, 1f);
                phrase(frag, 20, 0.7f);
                phrase(motifB, 36, 1f);
                Level(lead, -27.5f);
            }

            Prof.T("snare/rim");
            // snare/rim room send (decimated copies)
            {
                var half = new Dictionary<float[], float[]>();
                foreach (var hh in roomHits)
                {
                    float[] d;
                    if (!half.TryGetValue(hh.S, out d))
                    {
                        d = new float[hh.S.Length / 2];
                        for (int i = 0; i < d.Length; i++) d[i] = 0.5f * (hh.S[2 * i] + hh.S[2 * i + 1]);
                        half[hh.S] = d;
                    }
                    Dsp.AddAt(send, d, hh.P / 2, 0.12f * gDrums * hh.G, true);
                }
            }

            Prof.T("keys");
            // keys tremolo (2 cycles per beat), lead, sends
            {
                M.Pan(0.12f, out var gl, out var gr);
                for (int i = 0, bi = 0; i < h; i++, bi = bi + 1 == HBeat ? 0 : bi + 1)
                {
                    float trem = 0.28f * M.Sin(bi * (2f / HBeat));
                    float e = ep[i], ld = lead[i];
                    send[i] += 0.175f * (hL[i] + hR[i]) + 0.25f * e + 0.3f * ld;
                    hL[i] += e * (1f + trem) + 1.1f * gl * ld;
                    hR[i] += e * (1f - trem) + 1.1f * gr * ld;
                }
            }

            Prof.T("ping-pong");
            // ---- bass (half-rate layer, added after the sends are formed so it stays dry)
            {
                var cache = new Dictionary<long, float[]>();
                var notes = new List<Hit>();
                int[][] bR =
                {
                    new[] { 0, 15, 0, 70 }, new[] { 0, 5, 0, 90, 6, 2, 12, 60, 10, 4, 0, 75, 14, 2, -1, 60 },
                    new[] { 0, 9, 0, 85, 10, 4, 7, 65, 14, 2, -1, 55 }, new[] { 0, 16, 0, 60 },
                    new[] { 0, 3, 0, 90, 3, 3, 0, 55, 6, 3, 7, 65, 10, 2, 12, 60, 12, 2, 0, 60, 14, 2, -1, 55 },
                    new[] { 0, 9, 0, 85, 10, 4, 7, 65, 14, 2, -1, 55 }, new[] { 0, 16, 0, 55 }
                };
                for (int b = 0; b < Bars; b++)
                {
                    int s = sec(b);
                    if (s == 0 && b < 2) continue;
                    var pat = bR[s];
                    if (s == 3 && b >= 24) pat = new[] { 0, 10, 0, 70, 10, 6, 0, 55 };
                    float rt = root[chordAt(b, 0)], nx = root[chordAt((b + 1) % Bars, 0)];
                    for (int k = 0; k < pat.Length; k += 4)
                    {
                        int st = pat[k], len = pat[k + 1], iv = pat[k + 2];
                        float m = iv == -1 ? nx + (nx > rt ? -1f : 1f) : rt + iv;
                        if (iv == -1 && Math.Abs(nx - rt) < 0.5f) m = rt + 7f;
                        int ln = len * Step / 2 - (int)(0.03f * Hs);
                        long key = ((long)(m * 4) << 32) | (long)ln;
                        float[] o;
                        if (!cache.TryGetValue(key, out o)) { o = BassNote(m, ln, 1f, Hs); cache[key] = o; }
                        notes.Add(new Hit(o, hpos(b, st), pat[k + 3] / 100f * r.R(0.94f, 1.04f)));
                    }
                }
                float gb = HitGain(notes, h, -21f, energy);
                PlaceHits(notes, hL, gb); PlaceHits(notes, hR, gb);
            }

            Prof.T("----");
            // ping-pong delay, dotted eighth, band-limited feedback
            {
                int d = HBeat * 3 / 4;
                var bl = new float[d]; var br = new float[d];
                float fb = 0.42f, la = M.Coef(2600, Hs), ha = M.Coef(260, Hs), sl = 0f, sr = 0f, xl = 0f, xr = 0f;
                int p = 0;
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = pass == 0 ? h - (int)(9f * Hs) : 0; i < h; i++)
                    {
                        float ol = bl[p], or = br[p];
                        sl += la * (ol - sl); xl += ha * (sl - xl);
                        sr += la * (or - sr); xr += ha * (sr - xr);
                        float dl = sl - xl, dr = sr - xr;
                        bl[p] = 0.5f * lead[i] + 0.12f * ep[i] + fb * dr;
                        br[p] = fb * dl;
                        if (++p == d) p = 0;
                        if (pass == 1) { hL[i] += 0.55f * dl; hR[i] += 0.55f * dr; send[i] += 0.15f * (dl + dr); }
                    }
                }
            }
            new Fdn(31f, 2.3f, 4800f, 1, Hs).Process(send, send, hL, hR, 0.55f, (int)(5f * Hs));

            Prof.T("up");
            // up to 44.1 kHz (linear interpolation; the layer is dark, images land far above it)
            for (int k = 0; k < h; k++)
            {
                int k1 = k + 1 == h ? 0 : k + 1;
                L[2 * k] += hL[k]; L[2 * k + 1] += 0.5f * (hL[k] + hL[k1]);
                R[2 * k] += hR[k]; R[2 * k + 1] += 0.5f * (hR[k] + hR[k1]);
            }

            Prof.T("----");
            // ---- tape: wow & flutter (in place, circular), saturation, tone, vinyl surface
            {
                var rr = new Rng(name, "tape");
                const int k1 = 53, k2 = 816;
                double ph1 = rr.F(), ph2 = rr.F();
                int cn = n / 32 + 2;
                var dv = new float[cn];
                for (int j = 0; j < cn; j++)
                {
                    double u = (double)j * 32 / n;
                    dv[j] = (float)((0.0022 + 0.0011 * Math.Sin(M.Tau * (u * k1 + ph1)) + 0.00003 * Math.Sin(M.Tau * (u * k2 + ph2))) * M.SR);
                }
                float pk = Math.Max(Dsp.Peak(L), Dsp.Peak(R));
                float g = 1.25f / Math.Max(1e-6f, pk);
                int keep = M.N(0.0034) + 4;
                var tl = new float[keep]; var tr = new float[keep];
                Array.Copy(L, n - keep, tl, 0, keep); Array.Copy(R, n - keep, tr, 0, keep);
                for (int i = n - 1; i >= 0; i--)
                {
                    int j = i >> 5;
                    double rp = i - (dv[j] + (dv[j + 1] - dv[j]) * ((i & 31) * (1f / 32f)));
                    int i0 = (int)Math.Floor(rp);
                    float fr = (float)(rp - i0), a0, a1, b0, b1;
                    if (i0 >= 0) { a0 = L[i0]; a1 = L[i0 + 1]; b0 = R[i0]; b1 = R[i0 + 1]; }
                    else
                    {
                        int t0 = i0 + keep;
                        a0 = tl[t0]; b0 = tr[t0];
                        if (i0 + 1 >= 0) { a1 = L[i0 + 1]; b1 = R[i0 + 1]; } else { a1 = tl[t0 + 1]; b1 = tr[t0 + 1]; }
                    }
                    // tape saturation on the way out (soft, symmetric)
                    L[i] = M.Tanh(g * (a0 + (a1 - a0) * fr)) * 0.8f;
                    R[i] = M.Tanh(g * (b0 + (b1 - b0) * fr)) * 0.8f;
                }

                float mus = (float)Math.Sqrt((Dsp.SumSq(L) + Dsp.SumSq(R)) / (2.0 * n));
                // crackle: sparse tiny band-limited cracks, heavy-tailed amplitudes
                int clicks = (int)(n / M.Sr * 5);
                for (int k = 0; k < clicks; k++)
                {
                    float a = rr.F(); a = a * a * a * a * mus * 0.5f * rr.Sign();
                    var tgt = rr.P(0.5f) ? L : R;
                    double t = rr.F() * (n / (double)M.SR);
                    Dsp.Tone(tgt, t, rr.R(2600f, 4200f), rr.R(0.0006f, 0.0014f), a, true);
                    Dsp.Tone(tgt, t, rr.R(5000f, 7000f), 0.0005f, a * 0.5f, true);
                }
                // surface hiss: one filtered bar-long tile repeated (inaudible at this level, cheap)
                var tile = Dsp.Noise(rr, Bar, 1f);
                Biquad.Bp(2500, 0.4).Apply(tile, Bar);
                Level(tile, 20f * (float)Math.Log10(Math.Max(1e-9f, mus)) - 50f);
                for (int i = 0, ti = 0, tj = Bar / 2; i < n; i++)
                {
                    L[i] += tile[ti]; R[i] += tile[tj];
                    if (++ti == Bar) ti = 0;
                    if (++tj == Bar) tj = 0;
                }
            }
            Prof.T("LoopOut(na");
            return LoopOut(name, new[] { L, R }, -17f, -1f, 3.5f, 0f, 0f);
        }

        // ================================================================== mission cues

        static Pcm CueStart(string name)
        {
            var r = new Rng(name, null);
            int n = M.N(6.0);
            var L = new float[n]; var R = new float[n]; var send = new float[n];
            // soft hit
            var hitb = new float[n];
            Dsp.Glide(hitb, 0.02, 66f, 38f, 0.09, 1.0, 1f, 0.003, false);
            var nz = new float[n];
            Dsp.Burst(nz, r, 0.02, 1f, 0.004, 0.3, false);
            Dsp.Lp(nz, 900f, 0.7f, 0);
            Dsp.Add(hitb, nz, 0.35f);
            Dsp.Glide(hitb, 4.1, 60f, 40f, 0.09, 0.9, 0.5f, 0.003, false);
            Level(hitb, -16f);
            Dsp.Add(L, hitb, 1f); Dsp.Add(R, hitb, 1f); Dsp.Add(send, hitb, 0.4f);
            // bass swell on D
            var bs = new float[n];
            {
                float p = 0f, q = 0f, d = M.Hz(38) / M.Sr, ds = M.Hz(26) / M.Sr;
                var f = new Svf(150, 1.4f);
                for (int i = 0; i < n; i++)
                {
                    float t = i / M.Sr;
                    float env = M.Smooth(t / 2.3f) * M.Smooth((5.6f - t) / 2.4f);
                    if ((i & 31) == 0) f.Set(140f + 560f * M.Smooth(t / 2.6f) * M.Smooth((5.5f - t) / 2.5f), 1.4f);
                    float saw = 2f * p - 1f - M.Blep(p, d);
                    bs[i] = env * (f.Lp(saw) + 0.8f * M.Sin(q));
                    p += d; if (p >= 1f) p -= 1f;
                    q += ds; if (q >= 1f) q -= 1f;
                }
            }
            Level(bs, -19f);
            Dsp.Add(L, bs, 1f); Dsp.Add(R, bs, 1f);
            // muted plucks, D minor ostinato
            float[] seq = { 62, 69, 65, 69, 72, 69, 64, 69, 62, 69, 65, 74, 76, 72, 69, 64 };
            var pl = new float[n];
            for (int k = 0; k < seq.Length; k++)
            {
                double t = 0.05 + k * 0.2727;
                float v = (k % 4 == 0 ? 0.9f : 0.62f) * r.R(0.9f, 1.05f) * (k > 11 ? 1f - 0.12f * (k - 11) : 1f);
                Dsp.AddAt(pl, Pluck(r, seq[k], 0.6, v, 0.14f), M.N(t), 1f, false);
            }
            Level(pl, -24f);
            var pdL = new float[n]; var pdR = new float[n];
            {
                int d = M.N(0.2727 * 1.5);
                for (int i = 0; i < n; i++)
                {
                    float a = pl[i], e1 = i >= d ? pdR[i - d] * 0.45f : 0f, e2 = i >= d ? pdL[i - d] * 0.45f : 0f;
                    pdL[i] = (i >= d ? pl[i - d] * 0.5f : 0f) + e1;
                    pdR[i] = e2;
                    L[i] += a * 0.9f; R[i] += a * 0.7f;
                }
                Dsp.Lp(pdL, 3000f, 0.7f, 0); Dsp.Lp(pdR, 3000f, 0.7f, 0);
                Dsp.Add(L, pdL, 0.6f); Dsp.Add(R, pdR, 0.6f);
                Dsp.Add(send, pl, 0.5f);
            }
            // pad Dm(add9)
            PadChord(new[] { 50f, 57f, 64f, 65f }, M.N(3.6), M.Sr, out var aL, out var aR);
            var padL = new float[n]; var padR = new float[n];
            Dsp.AddAt(padL, aL, M.N(0.3), 1f, false); Dsp.AddAt(padR, aR, M.N(0.3), 1f, false);
            Dsp.Lp(padL, 900f, 0.8f, 0); Dsp.Lp(padR, 900f, 0.8f, 0);
            Level2(padL, padR, -27f);
            Dsp.Add(L, padL, 1f); Dsp.Add(R, padR, 1f); Dsp.Add(send, padL, 0.3f); Dsp.Add(send, padR, 0.3f);
            new Fdn(29f, 2.0f, 4500f, 1).Process(send, send, L, R, 0.35f, 0);
            return Shot2(name, L, R, 0f);
        }

        static Pcm CueDone(string name)
        {
            var r = new Rng(name, null);
            int n = M.N(5.0);
            var L = new float[n]; var R = new float[n]; var send = new float[n];
            // arpeggios: Bbmaj7 -> C -> resolve to F(add9)
            float[] arp = { 58, 62, 65, 69, 60, 64, 67, 70 };
            var pl = new float[n];
            for (int k = 0; k < arp.Length; k++)
                Dsp.AddAt(pl, Pluck(r, arp[k], 0.8, 0.6f + 0.04f * k, 0.22f), M.N(0.02 + k * 0.135), 1f, false);
            double tr = 0.02 + 8 * 0.135 + 0.02;
            float[] res = { 53, 57, 60, 67, 69 };
            for (int k = 0; k < res.Length; k++)
                Dsp.AddAt(pl, Pluck(r, res[k], 1.6, 0.85f, 0.5f), M.N(tr + 0.012 * k), 1f, false);
            Level(pl, -22f);
            AddPan(L, R, pl, -0.1f, 1f); Dsp.Add(send, pl, 0.5f);
            var bel = new float[n];
            Dsp.AddAt(bel, Bell(r, 81, 2.4, 0.8f, 3.5f, 2.2f), M.N(tr + 0.06), 1f, false);
            Dsp.AddAt(bel, Bell(r, 84, 2.2, 0.7f, 3.5f, 2.0f), M.N(tr + 0.2), 0.7f, false);
            Level(bel, -28f);
            AddPan(L, R, bel, 0.3f, 1f); Dsp.Add(send, bel, 0.6f);
            // warm hit + F bass at the resolution
            var hb = new float[n];
            Dsp.Glide(hb, tr, 70f, 43.65f, 0.08, 1.4, 1f, 0.003, false);
            var nz = new float[n];
            Dsp.Burst(nz, r, tr, 1f, 0.006, 0.25, false);
            Dsp.Lp(nz, 1100f, 0.7f, 0);
            Dsp.Add(hb, nz, 0.3f);
            var bn = BassNote(41, M.N(2.2), 1f, M.Sr);
            Dsp.AddAt(hb, bn, M.N(tr), 0.7f, false);
            Level(hb, -19f);
            Dsp.Add(L, hb, 1f); Dsp.Add(R, hb, 1f); Dsp.Add(send, hb, 0.2f);
            // pad F(add9)
            PadChord(new[] { 53f, 60f, 64f, 67f, 69f }, M.N(2.6), M.Sr, out var aL, out var aR);
            var padL = new float[n]; var padR = new float[n];
            Dsp.AddAt(padL, aL, M.N(tr - 0.3), 1f, false); Dsp.AddAt(padR, aR, M.N(tr - 0.3), 1f, false);
            Dsp.Lp(padL, 1300f, 0.8f, 0); Dsp.Lp(padR, 1300f, 0.8f, 0);
            Level2(padL, padR, -27f);
            Dsp.Add(L, padL, 1f); Dsp.Add(R, padR, 1f); Dsp.Add(send, padL, 0.3f); Dsp.Add(send, padR, 0.3f);
            new Fdn(29f, 2.2f, 5000f, 1).Process(send, send, L, R, 0.35f, 0);
            return Shot2(name, L, R, 0f);
        }

        static Pcm CueAttention(string name)
        {
            var r = new Rng(name, null);
            int n = M.N(1.25);
            var x = new float[n];
            Dsp.AddAt(x, Bell(r, 69, 1.1, 1.1f, 1f, 0.9f), M.N(0.01), 0.8f, false);
            Dsp.AddAt(x, Bell(r, 70, 1.0, 1.1f, 1f, 0.8f), M.N(0.1), 0.65f, false);
            Dsp.Glide(x, 0.0, 82f, 72f, 0.05, 0.35, 0.9f, 0.006, false);
            Dsp.Glide(x, 0.3, 80f, 70f, 0.05, 0.3, 0.7f, 0.006, false);
            Dsp.Lp(x, 4000f, 0.7f, 0);
            var y = (float[])x.Clone();
            Dsp.Room(y, x, 21f, 0.7f, 3500f, 0.15f, 0.2f, false);
            return Shot(name, y, 0f);
        }

        /// <summary>Fictional city-patrol chirp: two short stepped pulse tones with a warble, horn speaker, street echo.</summary>
        static Pcm PatrolChirp(string name)
        {
            var r = new Rng(name, null);
            int n = M.N(1.0);
            var x = new float[n];
            double[] t0 = { 0.012, 0.15 }, t1 = { 0.115, 0.33 };
            float[] f0 = { 1180f, 1580f };
            float p = 0f;
            for (int k = 0; k < 2; k++)
            {
                int a = M.N(t0[k]), b = M.N(t1[k]);
                for (int i = a; i < b; i++)
                {
                    float u = (i - a) / M.Sr, dur = (b - a) / M.Sr;
                    float f = f0[k] * (k == 0 ? 0.86f + 0.14f * M.Smooth(u / 0.015f) : 1f - 0.12f * M.Smooth((u - dur + 0.045f) / 0.045f));
                    float d = f / M.Sr;
                    float q = p + 0.35f; if (q >= 1f) q -= 1f;
                    float pulse = (2f * p - 1f - M.Blep(p, d)) - (2f * q - 1f - M.Blep(q, d));
                    float env = M.Smooth(u / 0.003f) * M.Smooth((dur - u) / 0.012f);
                    x[i] = env * pulse * (0.78f + 0.22f * M.Sin(28f * u));
                    p += d; if (p >= 1f) p -= 1f;
                }
            }
            Dsp.Bp(x, 1700f, 0.9f, 0);
            Dsp.Saturate(x, 2.5f);
            Dsp.Hp(x, 500f, 0.7f, 0);
            var y = (float[])x.Clone();
            var e1 = (float[])x.Clone(); Dsp.Lp(e1, 3000f, 0.7f, 0);
            var e2 = (float[])x.Clone(); Dsp.Lp(e2, 2000f, 0.7f, 0);
            Dsp.AddAt(y, e1, M.N(0.085), 0.3f, false);
            Dsp.AddAt(y, e2, M.N(0.21), 0.15f, false);
            Dsp.AddAt(y, e2, M.N(0.37), 0.07f, false);
            return Shot(name, y, 0f);
        }

        static Pcm UiTick(string name)
        {
            int n = M.N(0.08);
            var ex = new float[n]; var x = new float[n];
            Dsp.Pulse(ex, 0.003, 1f, 0.00025, false);
            Dsp.Modes(ex, x, new[] { 2100f, 3400f, 900f }, new[] { 0.014f, 0.01f, 0.02f }, new[] { 0.6f, 0.3f, 0.4f }, 1f, 1f);
            Dsp.Lp(x, 7000f, 0.7f, 0);
            return Shot(name, x, 0f);
        }

        static Pcm UiConfirm(string name)
        {
            var r = new Rng(name, null);
            int n = M.N(0.42);
            var x = new float[n];
            Dsp.AddAt(x, Bell(r, 81, 0.35, 0.6f, 1f, 0.25f), M.N(0.005), 0.8f, false);
            Dsp.AddAt(x, Bell(r, 88, 0.33, 0.6f, 1f, 0.3f), M.N(0.075), 1f, false);
            Dsp.Lp(x, 6000f, 0.7f, 0);
            var y = (float[])x.Clone();
            Dsp.Room(y, x, 12f, 0.3f, 5000f, 0.12f, 0.1f, false);
            return Shot(name, y, 0f);
        }

        static Pcm RadioStatic(string name)
        {
            var r = new Rng(name, null);
            int n = M.N(0.62);
            var x = new float[n];
            // switch pop and speaker thump
            var ex = new float[n];
            Dsp.Pulse(ex, 0.005, 1f, 0.001, false);
            Dsp.Ring(ex, x, 72f, 0.05f, 2.5f);
            Dsp.Burst(x, r, 0.005, 0.5f, 0.00001, 0.0003, false);
            // static with fast fading, tuning whistles, a faint unmodulated station warble (no voice)
            var st = new float[n];
            float g = 0f, tg = 0f; int hold = 0;
            for (int i = M.N(0.03); i < n; i++)
            {
                if (--hold <= 0) { tg = 0.2f + 0.8f * r.F(); hold = (int)(M.Sr / r.R(20f, 60f)); }
                g += 0.01f * (tg - g);
                st[i] = g * r.Bi();
            }
            Dsp.Bp(st, 1800f, 0.5f, 0);
            Dsp.Add(x, st, 0.6f);
            float p1 = 0f, p2 = 0f, p3 = 0f, pv = 0f;
            for (int i = M.N(0.08); i < M.N(0.5); i++)
            {
                float t = i / M.Sr;
                float e1 = M.Smooth((t - 0.08f) / 0.03f) * M.Smooth((0.4f - t) / 0.06f);
                float f1 = 700f + 2500f * (float)Math.Exp(-(t - 0.08f) / 0.12f);
                float e2 = M.Smooth((t - 0.25f) / 0.03f) * M.Smooth((0.45f - t) / 0.05f);
                float f2 = 1500f + 900f * M.Smooth((t - 0.25f) / 0.2f);
                float e3 = M.Smooth((t - 0.35f) / 0.04f) * M.Smooth((0.5f - t) / 0.05f);
                pv += 8f / M.Sr; if (pv >= 1f) pv -= 1f;
                float f3 = 220f * (1f + 0.03f * M.Sin(pv));
                x[i] += 0.12f * e1 * M.Sin(p1) + 0.06f * e2 * M.Sin(p2) + 0.1f * e3 * M.Tanh(2f * M.Sin(p3));
                p1 += f1 / M.Sr; if (p1 >= 1f) p1 -= 1f;
                p2 += f2 / M.Sr; if (p2 >= 1f) p2 -= 1f;
                p3 += f3 / M.Sr; if (p3 >= 1f) p3 -= 1f;
            }
            for (int k = 0; k < 14; k++) Dsp.Burst(x, r, 0.03 + 0.5 * r.F(), r.R(0.1f, 0.5f), 0.00001, 0.0002, false);
            Dsp.Hp(x, 250f, 0.7f, 0);
            Dsp.Lp(x, 5200f, 0.7f, 0);
            Dsp.Saturate(x, 1.5f);
            int fo = M.N(0.12);
            for (int i = 0; i < fo; i++) x[n - 1 - i] *= i / (float)fo;
            return Shot(name, x, 0f);
        }
    }
}
