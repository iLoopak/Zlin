using System;
using System.Collections.Generic;

// Engines (event-based combustion model), starts, stall, traffic, tyres.
namespace Zvuk
{
    public static partial class Forge
    {
        /// <summary>Engine voicing. Pulses are placed per firing event, then shaped by pipe, body and muffler filters.</summary>
        sealed class Eng
        {
            public int Cyl = 4;
            public float[] CylGain = { 1f, 1f, 1f, 1f };
            public float[] CylShift = { 0f, 0f, 0f, 0f };
            public float Rise = 0.001f, Fall = 0.004f;        // exhaust pressure pulse (s)
            public float Rough = 0.08f, Jitter = 0.004f;      // per-event amplitude / timing variation
            public float CombMs = 6f, CombFb = 0.5f, CombLp = 2000f;
            public float BodyHz = 120f, BodyQ = 1f, BodyDb = 6f;
            public float Lp = 1500f;
            public float Noise = 0.3f, NoiseFall = 0.004f, NoiseHz = 1500f;
            public float Intake = 0.1f, IntakeHz = 800f;
            public float Tick = 0.03f, TickHz = 3500f;
            public float Knock = 0f, KnockHz = 1400f;
            public float Turbo = 0f, TurboHz = 3800f, Whoosh = 0f;
            public float Drive = 1.2f, Wobble = 0.1f, Rumble = 0.15f, Hunt = 0.01f, Load = 0f;
        }

        struct Fire
        {
            public double T, Iv;
            public int C;
            public float A, Load;
            public bool Burn;
        }

        /// <summary>3-cylinder 1.0 petrol hatchback: off-beat thrum, uneven cylinders give the half-order wobble.</summary>
        static Eng Compact(bool load)
        {
            var e = new Eng
            {
                Cyl = 3,
                CylGain = new[] { 1.0f, 0.83f, 0.93f },
                CylShift = new[] { 0f, 0.028f, -0.02f },
                Rise = 0.0011f, Fall = 0.0045f, Rough = 0.1f, Jitter = 0.006f,
                CombMs = 6.3f, CombFb = 0.45f, CombLp = 1800f,
                BodyHz = 135f, BodyQ = 1.2f, BodyDb = 6f, Lp = 1400f,
                Noise = 0.25f, NoiseFall = 0.004f, NoiseHz = 1300f,
                Intake = 0.1f, IntakeHz = 900f, Tick = 0.05f, TickHz = 3600f,
                Drive = 1.3f, Wobble = 0.13f, Rumble = 0.12f, Hunt = 0.012f
            };
            if (load)
            {
                e.Rise = 0.0006f; e.Fall = 0.0028f; e.Rough = 0.07f; e.Jitter = 0.004f;
                e.CombFb = 0.55f; e.CombLp = 2600f; e.BodyHz = 160f; e.Lp = 3200f;
                e.Noise = 0.55f; e.NoiseFall = 0.003f; e.NoiseHz = 1800f;
                e.Intake = 0.32f; e.IntakeHz = 700f; e.Tick = 0.035f; e.Drive = 2.3f; e.Wobble = 0.08f;
                e.Hunt = 0.004f; e.Load = 1f; e.Rumble = 0.08f;
            }
            return e;
        }

        /// <summary>4-cylinder turbo-diesel estate: deeper pipe, heavier body, combustion clatter, turbo on load.</summary>
        static Eng Estate(bool load)
        {
            var e = new Eng
            {
                Cyl = 4,
                CylGain = new[] { 1.0f, 0.95f, 0.98f, 0.91f },
                CylShift = new[] { 0f, 0.012f, -0.01f, 0.007f },
                Rise = 0.0016f, Fall = 0.0065f, Rough = 0.08f, Jitter = 0.004f,
                CombMs = 9.5f, CombFb = 0.5f, CombLp = 1200f,
                BodyHz = 85f, BodyQ = 1.0f, BodyDb = 7f, Lp = 1100f,
                Noise = 0.2f, NoiseFall = 0.005f, NoiseHz = 1000f,
                Intake = 0.08f, IntakeHz = 600f, Tick = 0.04f, TickHz = 5200f,
                Knock = 0.55f, KnockHz = 1350f, Turbo = 0.004f, TurboHz = 4100f,
                Drive = 1.4f, Wobble = 0.045f, Rumble = 0.2f, Hunt = 0.01f
            };
            if (load)
            {
                e.Rise = 0.0009f; e.Fall = 0.004f; e.CombFb = 0.6f; e.CombLp = 2200f;
                e.BodyHz = 95f; e.BodyDb = 6f; e.Lp = 2400f;
                e.Noise = 0.45f; e.NoiseFall = 0.004f; e.NoiseHz = 1400f;
                e.Intake = 0.3f; e.IntakeHz = 550f; e.Knock = 0.32f;
                e.Turbo = 0.05f; e.Whoosh = 0.09f; e.Drive = 2.0f; e.Wobble = 0.03f;
                e.Hunt = 0.004f; e.Load = 1f; e.Rumble = 0.12f;
            }
            return e;
        }

        /// <summary>Crank revolutions at every sample. Loops are scaled to an even revolution count (whole 4-stroke cycles).</summary>
        static double[] Revs(int n, Func<double, double> rpm, bool loop)
        {
            var rev = new double[n + 1];
            double acc = 0;
            for (int i = 0; i <= n; i++) { rev[i] = acc; acc += Math.Max(0.0, rpm((i + 0.5) / M.SR)) / 60.0 / M.SR; }
            if (loop)
            {
                double target = 2 * Math.Max(1, Math.Round(rev[n] / 2)), k = target / rev[n];
                for (int i = 0; i <= n; i++) rev[i] *= k;
            }
            return rev;
        }

        static List<Fire> Events(Eng e, Rng r, double[] rev, bool loop)
        {
            var list = new List<Fire>();
            int n = rev.Length - 1;
            double per = 2.0 / e.Cyl, total = rev[n];
            int count = (int)Math.Round(total / per) + (loop ? 0 : 1);
            for (int k = 0; k < count; k++)
            {
                int c = k % e.Cyl;
                double thr = (k + e.CylShift[c] + e.Jitter * r.G()) * per;
                if (loop) { thr %= total; if (thr < 0) thr += total; }
                else if (thr < 0 || thr >= total) continue;
                int lo = 0, hi = n;
                while (hi - lo > 1) { int mid = (lo + hi) >> 1; if (rev[mid] <= thr) lo = mid; else hi = mid; }
                double slope = rev[lo + 1] - rev[lo];
                double t = (lo + (slope > 1e-12 ? (thr - rev[lo]) / slope : 0)) / M.SR;
                double rps = slope * M.SR;
                list.Add(new Fire
                {
                    T = t, C = c, Iv = Math.Min(0.4, per / Math.Max(1e-3, rps)),
                    A = Math.Max(0.2f, e.CylGain[c] * (1f + e.Rough * r.G())), Load = e.Load, Burn = true
                });
            }
            return list;
        }

        static void ExhaustPulse(float[] x, double t, float amp, float rise, float fall, bool wrap)
        {
            double s0 = t * M.SR, rs = rise * M.SR;
            int i0 = (int)Math.Ceiling(s0), len = (int)(rs + fall * M.SR * 7) + 2;
            float kd = M.Tc(fall);
            float d = 0f;
            for (int k = 0; k < len; k++)
            {
                double u = i0 + k - s0;
                float v;
                if (u < rs) v = amp * (0.5f - 0.5f * (float)Math.Cos(Math.PI * u / rs));
                else { if (d == 0f) d = amp * (float)Math.Exp(-(u - rs) / (fall * M.SR)); v = d; d *= kd; }
                Dsp.Put(x, i0 + k, v, wrap);
            }
        }

        static void Res(float[] exc, float[] dst, float f, float t60, float g, bool loop)
        {
            if (loop) Dsp.RingLoop(exc, dst, f, t60, g); else Dsp.Ring(exc, dst, f, t60, g);
        }

        /// <summary>Render the engine from firing events. Loop mode keeps every layer circular.</summary>
        static float[] RenderEngine(Eng e, Rng r, int n, List<Fire> ev, double[] rev, bool loop)
        {
            bool w = loop;
            int pre = loop ? n : 0;
            var exh = new float[n]; var cn = new float[n]; var intake = new float[n]; var tick = new float[n]; var knock = new float[n];
            foreach (var f in ev)
            {
                float ld = f.Load;
                ExhaustPulse(exh, f.T, f.A, e.Rise * (1f - 0.3f * ld), e.Fall * (1f - 0.25f * ld), w);
                Dsp.Pulse(tick, f.T + 0.31 * f.Iv, r.R(0.4f, 1f), 0.00006, w);
                Dsp.Pulse(tick, f.T + 0.74 * f.Iv, r.R(0.3f, 0.8f), 0.00006, w);
                if (!f.Burn) continue;
                Dsp.Burst(cn, r, f.T + 0.0003, f.A * (0.7f + 0.6f * ld), 0.0003, e.NoiseFall, w);
                Dsp.Burst(intake, r, f.T + 0.45 * f.Iv, f.A * (0.6f + 0.6f * ld), 0.002, 0.25 * f.Iv + 0.004, w);
                if (e.Knock > 0f)
                {
                    float ka = f.A * r.R(0.65f, 1.25f);
                    Dsp.Pulse(knock, f.T - 0.0002, ka, 0.00005, w);
                    Dsp.Burst(knock, r, f.T - 0.0002, ka * 0.08f, 0.00005, 0.0015, w);
                }
            }

            Biquad.Bp(e.NoiseHz, 0.7).Apply(cn, pre);
            Dsp.Add(exh, cn, e.Noise);
            var y = Dsp.Comb(exh, Math.Max(8, M.N(e.CombMs / 1000.0)), e.CombFb, e.CombLp, pre);
            Biquad.Peak(e.BodyHz, e.BodyQ, e.BodyDb).Apply(y, pre);
            Biquad.Lp(e.Lp, 0.75).Apply(y, pre);
            Biquad.Hp(28, 0.7).Apply(y, pre);
            float pk = Dsp.Peak(y);
            if (pk > 0f) Dsp.Scale(y, 1f / pk);
            float dn = 1f / M.Tanh(e.Drive);
            float ph = r.F();
            for (int i = 0; i < n; i++)
            {
                float wob = 1f + e.Wobble * M.Sin((float)(rev[i] * 0.5 % 1.0) + ph);
                y[i] = M.Tanh(e.Drive * y[i]) * dn * wob;
            }

            Biquad.Bp(e.IntakeHz, 1.3).Apply(intake, pre);
            Dsp.Add(y, intake, e.Intake * 2.5f);

            var tk = new float[n];
            Res(tick, tk, e.TickHz, 0.005f, 1f, loop);
            Res(tick, tk, e.TickHz * 1.43f, 0.004f, 0.6f, loop);
            Res(tick, tk, e.TickHz * 2.1f, 0.003f, 0.35f, loop);
            Biquad.Hp(1500, 0.7).Apply(tk, pre);
            Dsp.Add(y, tk, e.Tick * 4f);

            if (e.Knock > 0f)
            {
                var kn = new float[n];
                float[] kr = { 1f, 1.52f, 2.11f, 2.83f, 3.6f };
                float[] kt = { 0.02f, 0.015f, 0.011f, 0.008f, 0.006f };
                for (int k = 0; k < kr.Length; k++) Res(knock, kn, e.KnockHz * kr[k], kt[k], 1f / (k + 1), loop);
                Biquad.Hp(700, 0.7).Apply(kn, pre);
                Dsp.Add(y, kn, e.Knock * 0.5f);
            }

            if (e.Turbo > 0f || e.Whoosh > 0f)
            {
                var nz = Dsp.Noise(r, n, 1f);
                var t1 = Dsp.BpCopy(nz, e.TurboHz, 45, pre);
                var t2 = Dsp.BpCopy(nz, e.TurboHz * 1.065f, 30, pre);
                var wh = Dsp.BpCopy(nz, 1900, 1.2f, pre);
                var mod = Dsp.Lfo(r, n, 2, 5, 3);
                for (int i = 0; i < n; i++)
                    y[i] += (1f + 0.15f * mod[i]) * (e.Turbo * 6f * (t1[i] + 0.5f * t2[i]) + e.Whoosh * wh[i]);
            }

            if (e.Rumble > 0f)
            {
                var ru = Dsp.Noise(r, n, 1f);
                Biquad.Lp(110, 0.7).Apply(ru, pre);
                Biquad.Lp(110, 0.7).Apply(ru, pre);
                Dsp.Add(y, ru, e.Rumble * 6f);
            }
            return y;
        }

        static Pcm EngineLoop(string name, Eng e, float rpm, double sec)
        {
            var r = new Rng(name, null);
            int n = M.N(sec);
            double hc = 1 + r.I(2), ph = r.F();
            float hunt = e.Hunt;
            var rev = Revs(n, t => rpm * (1 + hunt * Math.Sin(M.Tau * (hc * t / sec + ph))), true);
            var ev = Events(e, r, rev, true);
            var y = RenderEngine(e, r, n, ev, rev, true);
            return LoopOut(name, new[] { y }, -18f, -3f, 2.5f, rpm);
        }

        static Pcm TrafficEngine(string name)
        {
            var r = new Rng(name, null);
            const double sec = 2.0;
            const float rpm = 1800f;
            int n = M.N(sec);
            var e = new Eng
            {
                Cyl = 4, CylGain = new[] { 1f, 0.97f, 0.99f, 0.95f }, CylShift = new[] { 0f, 0.006f, -0.004f, 0.003f },
                Rise = 0.0014f, Fall = 0.005f, Rough = 0.06f, Jitter = 0.003f,
                CombMs = 7.2f, CombFb = 0.35f, CombLp = 1200f, BodyHz = 110f, BodyQ = 0.9f, BodyDb = 4f, Lp = 900f,
                Noise = 0.15f, NoiseHz = 1000f, Intake = 0.05f, IntakeHz = 700f, Tick = 0.008f,
                Drive = 1.1f, Wobble = 0.02f, Rumble = 0.1f, Hunt = 0.004f, Load = 0.3f
            };
            var rev = Revs(n, t => rpm * (1 + 0.004 * Math.Sin(M.Tau * t / sec)), true);
            var y = RenderEngine(e, r, n, Events(e, r, rev, true), rev, true);
            // tyre hiss and road roar so it reads as a car going by, not an idling engine
            var hiss = Dsp.Noise(r, n, 1f);
            Biquad.Hp(320, 0.6).Apply(hiss, n);
            Biquad.Lp(3800, 0.6).Apply(hiss, n);
            Biquad.Peak(1100, 0.8, 4).Apply(hiss, n);
            var mod = Dsp.Lfo(r, n, 2, 6, 3);
            for (int i = 0; i < n; i++) y[i] = 0.75f * y[i] + 0.11f * (1f + 0.2f * mod[i]) * hiss[i];
            return LoopOut(name, new[] { y }, -18f, -3f, 2.5f, rpm);
        }

        // ================================================================== starts and stall

        static Pcm EngineStart(string name, bool estate)
        {
            var r = new Rng(name, null);
            var e = estate ? Estate(false) : Compact(false);
            double tc = estate ? 0.56 : 0.42;
            float idle = estate ? 800f : 900f, peak = estate ? 1150f : 1500f, crank = estate ? 200f : 245f;
            double len = estate ? 1.45 : 1.3;
            int n = M.N(len);
            double compRate = crank / 60.0 * e.Cyl / 2.0;
            Func<double, double> rpm = t =>
            {
                if (t < tc)
                {
                    double spin = 1 - Math.Exp(-t / 0.05);
                    return crank * spin * (1 - 0.24 * Math.Max(0, Math.Sin(M.Tau * compRate * t)));
                }
                double u = t - tc;
                double up = crank + (peak - crank) * (1 - Math.Exp(-u / 0.06));
                double settle = idle + (peak - idle) * Math.Exp(-Math.Max(0, u - 0.15) / 0.22);
                return Math.Min(up, settle);
            };
            var rev = Revs(n, rpm, false);
            var ev = Events(e, r, rev, false);
            int fired = 0;
            for (int k = 0; k < ev.Count; k++)
            {
                var f = ev[k];
                if (f.T < tc) { f.Burn = false; f.A *= 0.16f; f.Load = 0f; }
                else
                {
                    fired++;
                    f.Load = M.Clamp01((float)((rpm(f.T) - idle) / (peak - idle))) * 0.8f;
                    if (fired == 1) f.A *= 0.55f; else if (fired == 2) f.A *= 0.85f;
                    f.A *= 1f + 0.3f * f.Load;
                }
                ev[k] = f;
            }
            var eng = RenderEngine(e, r, n, ev, rev, false);
            var mix = new float[n];
            float cr = Dsp.Peak(eng);
            Dsp.Add(mix, eng, 0.8f / Math.Max(1e-6f, cr));

            // starter motor: armature ~11x crank, gear mesh 9th order, commutator 23rd order, brush noise
            var st = new float[n];
            var brush = Dsp.Noise(r, n, 1f);
            double tOff = tc + 0.05;
            float phs = 0f, fz = 1f, amp = 0f;
            float ka = M.Coef(40), kOff = M.Tc(0.05);
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)M.SR;
                float fs;
                if (t < tOff) { fs = (float)(rpm(Math.Min(t, tc - 1e-4)) / 60.0 * 11.0); amp += ka * (1f - amp); }
                else { fz = 1f + 0.35f * (float)Math.Exp(-(t - tOff) / 0.03); fs = (float)(crank / 60.0 * 11.0) * fz * (float)Math.Exp(-(t - tOff) / 0.12); amp *= kOff; }
                phs += fs / M.Sr; if (phs >= 1f) phs -= 1f;
                float tone = 0.5f * M.Sin(9f * phs) + 0.28f * M.Sin(18f * phs) + 0.24f * M.Sin(23f * phs) + 0.1f * M.Sin(46f * phs);
                st[i] = amp * (tone + 0.5f * brush[i] * (0.6f + 0.4f * M.Sin(23f * phs)));
                if (amp < 1e-5f && t > tOff) break;
            }
            Biquad.Bp(1500, 0.5).Apply(st, 0);
            Biquad.Hp(180, 0.7).Apply(st, 0);
            Dsp.Add(mix, st, estate ? 0.2f : 0.23f);

            // solenoid clack
            var ex = new float[n];
            Dsp.Pulse(ex, 0.004, 1f, 0.00015, false);
            Dsp.Modes(ex, mix, new[] { 1250f, 2480f, 3900f, 5600f }, new[] { 0.03f, 0.02f, 0.012f, 0.008f }, new[] { 0.3f, 0.22f, 0.14f, 0.08f }, 1f, 1f);
            var ex2 = new float[n];
            Dsp.Pulse(ex2, 0.004, 1f, 0.002, false);
            Dsp.Ring(ex2, mix, 140f, 0.05f, 0.6f);

            int fo = M.N(0.2);
            for (int i = 0; i < fo; i++) mix[n - 1 - i] *= (float)Math.Sin(0.5 * Math.PI * i / fo);
            return Shot(name, mix, 0f);
        }

        static Pcm EngineFail(string name)
        {
            var r = new Rng(name, null);
            var e = Compact(false);
            e.Rough = 0.25f;
            int n = M.N(1.55);
            const double stop = 1.12;
            Func<double, double> rpm = t =>
            {
                if (t >= stop) return 0;
                double u = t / stop;
                return 780 * Math.Pow(1 - u, 0.55) * (1 + 0.12 * Math.Sin(M.Tau * 2.7 * t) * u);
            };
            var rev = Revs(n, rpm, false);
            var ev = Events(e, r, rev, false);
            for (int k = 0; k < ev.Count; k++)
            {
                var f = ev[k];
                float u = (float)(f.T / stop);
                float pBurn = 0.9f - 0.8f * u;
                if (r.P(pBurn))
                {
                    if (r.P(0.13f)) { f.A *= 1.9f; f.Load = 1f; }
                    else f.A *= r.R(0.5f, 1.1f);
                }
                else { f.Burn = false; f.A *= 0.18f; }
                ev[k] = f;
            }
            var mix = RenderEngine(e, r, n, ev, rev, false);
            float pk = Dsp.Peak(mix);
            Dsp.Scale(mix, 1f / Math.Max(1e-6f, pk));
            // final shudder as the crank rocks back on compression, then a body clunk and a cooling tick
            Dsp.Glide(mix, stop - 0.01, 52f, 30f, 0.08, 0.3, 0.9f, 0.004, false);
            var ex = new float[n];
            Dsp.Pulse(ex, stop + 0.02, 1f, 0.002, false);
            Dsp.Modes(ex, mix, new[] { 260f, 470f, 780f }, new[] { 0.06f, 0.04f, 0.03f }, new[] { 0.5f, 0.3f, 0.15f }, 1f, 1f);
            Dsp.Tone(mix, 1.38, 3150f, 0.03f, 0.02f, false);
            Dsp.Tone(mix, 1.38, 4730f, 0.02f, 0.01f, false);
            return Shot(name, mix, 0f);
        }

        // ================================================================== tyres

        static Pcm TiresWet(string name)
        {
            var r = new Rng(name, null);
            int n = M.N(3.0), pre = n;
            var hiss = Dsp.Noise(r, n, 1f);
            Biquad.Hp(250, 0.6).Apply(hiss, pre);
            Biquad.Lp(7500, 0.6).Apply(hiss, pre);
            Biquad.Peak(1900, 0.7, 4).Apply(hiss, pre);
            Biquad.LowShelf(500, -3).Apply(hiss, pre);
            // spray: dense droplets thrown off the tread
            var spray = new float[n];
            int dn = (int)(3.0 * 1900);
            for (int k = 0; k < dn; k++)
            {
                float a = r.F(); a = a * a * a;
                Dsp.Burst(spray, r, r.F() * 3.0, a, 0.00003, r.R(0.0004f, 0.002f), true);
            }
            Biquad.Bp(3600, 0.7).Apply(spray, pre);
            // road texture roar
            var road = Dsp.Noise(r, n, 1f);
            Biquad.Lp(180, 0.7).Apply(road, pre);
            Biquad.Hp(40, 0.7).Apply(road, pre);
            var slow = Dsp.Lfo(r, n, 2, 9, 4);
            var fast = Dsp.Lfo(r, n, 40, 120, 5);
            var y = new float[n];
            for (int i = 0; i < n; i++)
            {
                float swish = 1f + 0.22f * slow[i] + 0.08f * fast[i];
                y[i] = swish * (hiss[i] + 0.9f * spray[i]) + 1.6f * road[i];
            }
            return LoopOut(name, new[] { y }, -18f, -3f, 2f, 0f);
        }

        static Pcm TiresSlide(string name)
        {
            var r = new Rng(name, null);
            int n = M.N(2.0), pre = n;
            // stick-slip grains drive both the scrub noise and a damp squeal resonance
            var grains = new float[n];
            var ex = new float[n];
            double t = 0;
            while (t < 2.0)
            {
                float a = r.R(0.3f, 1f);
                Dsp.Burst(grains, r, t, a, 0.0004, r.R(0.002f, 0.008f), true);
                Dsp.Pulse(ex, t, a * r.Sign(), 0.0002, true);
                t += r.R(0.008f, 0.022f);
            }
            var scrub = (float[])grains.Clone();
            Biquad.Bp(1100, 0.5).Apply(scrub, pre);
            Biquad.Hp(250, 0.7).Apply(scrub, pre);
            var bed = Dsp.Noise(r, n, 1f);
            Biquad.Bp(1500, 0.6).Apply(bed, pre);
            // subdued wet squeal: noisy narrow band that wanders and comes and goes
            var nz = Dsp.Noise(r, n, 1f);
            var wob = Dsp.Lfo(r, n, 3, 8, 3);
            var gate = Dsp.Lfo(r, n, 2, 5, 3);
            var sq = new float[n];
            var sv = new Svf(1150, 22);
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < n; i++)
                {
                    if ((i & 15) == 0) sv.Set(1150f * (1f + 0.045f * wob[i]), 22f);
                    float v = sv.Bp(nz[i] + 6f * ex[i]);
                    if (pass == 1) sq[i] = v;
                }
            }
            var water = new float[n];
            for (int k = 0; k < 2600; k++) { float a = r.F(); Dsp.Burst(water, r, r.F() * 2.0, a * a * a, 0.00003, r.R(0.0005f, 0.003f), true); }
            Biquad.Bp(3000, 0.7).Apply(water, pre);
            var slush = Dsp.Noise(r, n, 1f);
            Biquad.Lp(400, 0.7).Apply(slush, pre);
            var y = new float[n];
            for (int i = 0; i < n; i++)
            {
                float g = M.Smooth(0.5f + 0.7f * gate[i]);
                y[i] = scrub[i] * 1.0f + bed[i] * 0.25f + sq[i] * 0.22f * g + water[i] * 0.7f + slush[i] * 0.8f;
            }
            return LoopOut(name, new[] { y }, -18f, -3f, 2f, 0f);
        }
    }
}
