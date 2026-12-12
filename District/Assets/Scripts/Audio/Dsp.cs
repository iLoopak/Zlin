using System;
using System.Runtime.CompilerServices;

// Shared DSP toolkit for the procedural sound forge. Pure System code (no Unity),
// no mutable static state: every clip owns its generators, filters and PRNG.
namespace Zvuk
{
    /// <summary>xorshift64* PRNG seeded from a stable FNV-1a hash. One instance per clip/layer.</summary>
    internal sealed class Rng
    {
        ulong s;

        public Rng(ulong seed)
        {
            s = Mix(seed);
            if (s == 0) s = 0x9E3779B97F4A7C15UL;
        }

        /// <summary>Seed = FNV-1a(name) combined with a layer salt, so layers stay independent of each other.</summary>
        public Rng(string name, string salt) : this(Fnv(name, salt)) { }

        public static ulong Fnv(string a, string b)
        {
            ulong h = 14695981039346656037UL;
            h = Feed(h, a);
            if (b != null) { h = Feed(h, "#"); h = Feed(h, b); }
            return h;
        }

        static ulong Feed(ulong h, string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                h = (h ^ (byte)c) * 1099511628211UL;
                h = (h ^ (byte)(c >> 8)) * 1099511628211UL;
            }
            return h;
        }

        static ulong Mix(ulong z)
        {
            z += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ulong Next()
        {
            ulong x = s;
            x ^= x >> 12; x ^= x << 25; x ^= x >> 27;
            s = x;
            return x * 0x2545F4914F6CDD1DUL;
        }

        /// <summary>Uniform [0,1).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float F() { return (Next() >> 40) * (1f / 16777216f); }

        /// <summary>Uniform [-1,1).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Bi() { return (Next() >> 40) * (2f / 16777216f) - 1f; }

        public float R(float a, float b) { return a + (b - a) * F(); }
        public int I(int n) { return (int)(((Next() >> 32) * (ulong)n) >> 32); }
        public bool P(float p) { return F() < p; }
        /// <summary>Approximately standard normal (Irwin-Hall, 4 terms).</summary>
        public float G() { return (F() + F() + F() + F() - 2f) * 1.7320508f; }
        /// <summary>Exponential with the given mean.</summary>
        public float Exp(float mean) { return -mean * (float)Math.Log(1.0 - 0.999999 * F()); }
        /// <summary>v scaled by a random factor in [1-rel, 1+rel].</summary>
        public float J(float v, float rel) { return v * (1f + rel * Bi()); }
        public float Sign() { return (Next() & 1UL) == 0 ? 1f : -1f; }

        /// <summary>Fill with uniform noise in [-amp, amp): two 24-bit values per step, state kept in a register.</summary>
        public void Fill(float[] x, float amp)
        {
            ulong st = s;
            float k = amp * (2f / 16777216f);
            int n = x.Length, i = 0;
            for (; i + 1 < n; i += 2)
            {
                st ^= st >> 12; st ^= st << 25; st ^= st >> 27;
                ulong v = st * 0x2545F4914F6CDD1DUL;
                x[i] = (int)(v >> 40) * k - amp;
                x[i + 1] = (int)((v >> 16) & 0xFFFFFFUL) * k - amp;
            }
            s = st;
            if (i < n) x[i] = amp * Bi();
        }
    }

    internal static class M
    {
        public const int SR = 44100;
        public const float Sr = 44100f;
        public const double Tau = 6.283185307179586;
        const int TabSize = 4096;
        static readonly float[] Tab = MakeTab();

        static float[] MakeTab()
        {
            var t = new float[TabSize + 1];
            for (int i = 0; i <= TabSize; i++) t[i] = (float)Math.Sin(Tau * i / TabSize);
            return t;
        }

        /// <summary>sin(2π·cycles) via interpolated table. Keep |cycles| moderate (wrap phases).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Sin(float cycles)
        {
            float f = cycles * TabSize;
            int i = (int)f;
            if (f < i) i--;
            float fr = f - i;
            i &= TabSize - 1;
            float a = Tab[i];
            return a + (Tab[i + 1] - a) * fr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Tanh(float x)
        {
            if (x > 3f) return 1f;
            if (x < -3f) return -1f;
            float x2 = x * x;
            return x * (27f + x2) / (27f + 9f * x2);
        }

        /// <summary>PolyBLEP residual for a naive saw at phase t (0..1) and increment dt.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Blep(float t, float dt)
        {
            if (t < dt) { t /= dt; return t + t - t * t - 1f; }
            if (t > 1f - dt) { t = (t - 1f) / dt; return t * t + t + t + 1f; }
            return 0f;
        }

        public static float Db(float db) { return (float)Math.Pow(10.0, db / 20.0); }
        public static int N(double sec) { return (int)Math.Round(sec * SR); }
        public static float Hz(float midi) { return 440f * (float)Math.Pow(2.0, (midi - 69f) / 12.0); }
        /// <summary>Per-sample multiplier reaching -60 dB after t60 seconds.</summary>
        public static float Decay(double t60) { return (float)Math.Exp(-6.907755 / (t60 * SR)); }
        /// <summary>Per-sample multiplier for an exponential with time constant tau.</summary>
        public static float Tc(double tau) { return tau <= 0 ? 0f : (float)Math.Exp(-1.0 / (tau * SR)); }
        public static float Tc(double tau, double sr) { return tau <= 0 ? 0f : (float)Math.Exp(-1.0 / (tau * sr)); }
        public static float Coef(double hz, double sr) { return (float)(1.0 - Math.Exp(-Tau * Math.Min(hz, sr * 0.45) / sr)); }
        /// <summary>One-pole smoothing coefficient for a cutoff in Hz.</summary>
        public static float Coef(double hz) { return (float)(1.0 - Math.Exp(-Tau * Math.Min(hz, SR * 0.45) / SR)); }
        public static float Clamp01(float x) { return x < 0f ? 0f : (x > 1f ? 1f : x); }
        public static float Smooth(float x) { x = Clamp01(x); return x * x * (3f - 2f * x); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }

        public static void Pan(float p, out float l, out float r)
        {
            double th = (Math.Max(-1f, Math.Min(1f, p)) + 1.0) * Math.PI * 0.25;
            l = (float)Math.Cos(th); r = (float)Math.Sin(th);
        }
    }

    /// <summary>RBJ biquad, transposed direct form II.</summary>
    internal sealed class Biquad
    {
        float b0, b1, b2, a1, a2, z1, z2;

        Biquad(double nb0, double nb1, double nb2, double na0, double na1, double na2)
        {
            b0 = (float)(nb0 / na0); b1 = (float)(nb1 / na0); b2 = (float)(nb2 / na0);
            a1 = (float)(na1 / na0); a2 = (float)(na2 / na0);
        }

        static void W(double f, double q, double sr, out double c, out double al, out double sn)
        {
            double w = M.Tau * Math.Max(5.0, Math.Min(f, sr * 0.45)) / sr;
            c = Math.Cos(w); sn = Math.Sin(w); al = sn / (2 * q);
        }

        public static Biquad Lp(double f, double q, double sr = M.SR)
        {
            W(f, q, sr, out var c, out var al, out _);
            return new Biquad((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + al, -2 * c, 1 - al);
        }

        public static Biquad Hp(double f, double q, double sr = M.SR)
        {
            W(f, q, sr, out var c, out var al, out _);
            return new Biquad((1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + al, -2 * c, 1 - al);
        }

        /// <summary>Band-pass with 0 dB peak gain.</summary>
        public static Biquad Bp(double f, double q, double sr = M.SR)
        {
            W(f, q, sr, out var c, out var al, out _);
            return new Biquad(al, 0, -al, 1 + al, -2 * c, 1 - al);
        }

        public static Biquad Peak(double f, double q, double db, double sr = M.SR)
        {
            W(f, q, sr, out var c, out var al, out _);
            double a = Math.Pow(10, db / 40);
            return new Biquad(1 + al * a, -2 * c, 1 - al * a, 1 + al / a, -2 * c, 1 - al / a);
        }

        public static Biquad LowShelf(double f, double db, double sr = M.SR)
        {
            W(f, 0.7071, sr, out var c, out _, out var sn);
            double a = Math.Pow(10, db / 40), al = sn / 2 * Math.Sqrt(2), sa = 2 * Math.Sqrt(a) * al;
            return new Biquad(a * ((a + 1) - (a - 1) * c + sa), 2 * a * ((a - 1) - (a + 1) * c), a * ((a + 1) - (a - 1) * c - sa),
                (a + 1) + (a - 1) * c + sa, -2 * ((a - 1) + (a + 1) * c), (a + 1) + (a - 1) * c - sa);
        }

        public static Biquad HighShelf(double f, double db, double sr = M.SR)
        {
            W(f, 0.7071, sr, out var c, out _, out var sn);
            double a = Math.Pow(10, db / 40), al = sn / 2 * Math.Sqrt(2), sa = 2 * Math.Sqrt(a) * al;
            return new Biquad(a * ((a + 1) + (a - 1) * c + sa), -2 * a * ((a - 1) + (a + 1) * c), a * ((a + 1) + (a - 1) * c - sa),
                (a + 1) - (a - 1) * c + sa, 2 * ((a - 1) - (a + 1) * c), (a + 1) - (a - 1) * c - sa);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Run(float x)
        {
            float y = b0 * x + z1;
            z1 = b1 * x - a1 * y + z2;
            z2 = b2 * x - a2 * y;
            return y;
        }

        /// <summary>In place over the whole buffer. pre &gt; 0: circular pre-roll so a loop stays seamless.</summary>
        public Biquad Apply(float[] x, int pre)
        {
            int n = x.Length;
            float s1 = z1, s2 = z2, B0 = b0, B1 = b1, B2 = b2, A1 = a1, A2 = a2;
            if (pre > 0)
            {
                for (int i = n - Math.Min(pre, n); i < n; i++)
                {
                    float xi = x[i], y = B0 * xi + s1;
                    s1 = B1 * xi - A1 * y + s2; s2 = B2 * xi - A2 * y;
                }
            }
            for (int i = 0; i < n; i++)
            {
                float xi = x[i], y = B0 * xi + s1;
                s1 = B1 * xi - A1 * y + s2; s2 = B2 * xi - A2 * y;
                x[i] = y;
            }
            z1 = s1; z2 = s2;
            return this;
        }

        /// <summary>Same filter on two buffers in one loop (independent states): twice the throughput.</summary>
        public void Apply2(float[] x, float[] u, int pre)
        {
            int n = x.Length;
            float s1 = 0f, s2 = 0f, t1 = 0f, t2 = 0f, B0 = b0, B1 = b1, B2 = b2, A1 = a1, A2 = a2;
            if (pre > 0)
            {
                for (int i = n - Math.Min(pre, n); i < n; i++)
                {
                    float xi = x[i], y = B0 * xi + s1;
                    s1 = B1 * xi - A1 * y + s2; s2 = B2 * xi - A2 * y;
                    float ui = u[i], v = B0 * ui + t1;
                    t1 = B1 * ui - A1 * v + t2; t2 = B2 * ui - A2 * v;
                }
            }
            for (int i = 0; i < n; i++)
            {
                float xi = x[i], y = B0 * xi + s1;
                s1 = B1 * xi - A1 * y + s2; s2 = B2 * xi - A2 * y;
                float ui = u[i], v = B0 * ui + t1;
                t1 = B1 * ui - A1 * v + t2; t2 = B2 * ui - A2 * v;
                x[i] = y; u[i] = v;
            }
        }
    }

    /// <summary>Topology-preserving state-variable filter (Simper). Safe to modulate.</summary>
    internal sealed class Svf
    {
        float k, a1, a2, a3, ic1, ic2;

        public Svf(float f, float q) { Set(f, q); }

        public void Set(float f, float q) { Set(f, q, M.Sr); }

        public void Set(float f, float q, float sr)
        {
            if (f > 0.45f * sr) f = 0.45f * sr;
            if (f < 5f) f = 5f;
            float g = (float)Math.Tan(Math.PI * f / sr);
            k = 1f / q; a1 = 1f / (1f + g * (g + k)); a2 = g * a1; a3 = g * a2;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Lp(float x)
        {
            float v3 = x - ic2, v1 = a1 * ic1 + a2 * v3, v2 = ic2 + a2 * ic1 + a3 * v3;
            ic1 = 2f * v1 - ic1; ic2 = 2f * v2 - ic2;
            return v2;
        }

        /// <summary>Band-pass normalised to 0 dB at the centre.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Bp(float x)
        {
            float v3 = x - ic2, v1 = a1 * ic1 + a2 * v3, v2 = ic2 + a2 * ic1 + a3 * v3;
            ic1 = 2f * v1 - ic1; ic2 = 2f * v2 - ic2;
            return k * v1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Hp(float x)
        {
            float v3 = x - ic2, v1 = a1 * ic1 + a2 * v3, v2 = ic2 + a2 * ic1 + a3 * v3;
            ic1 = 2f * v1 - ic1; ic2 = 2f * v2 - ic2;
            return x - k * v1 - v2;
        }
    }

    /// <summary>
    /// Stereo 8-line feedback-delay-network reverb (Householder feedback, damped lines, input diffusion),
    /// hand-unrolled for speed. decim = 2 runs the network at half rate (fine for dark tails, half the cost).
    /// Process() with pre &gt; 0 treats the input as a loop: the tail of the loop pre-rolls into the head.
    /// </summary>
    internal sealed class Fdn
    {
        readonly float[] d, ap1, ap2;
        readonly int S, msk, l0, l1, l2, l3, l4, l5, l6, l7, dec;
        readonly float g0, g1, g2, g3, g4, g5, g6, g7, damp;
        float s0, s1, s2, s3, s4, s5, s6, s7, prevL, prevR;
        int w, p1, p2;

        public Fdn(float sizeMs, float rt60, float dampHz, int decim) : this(sizeMs, rt60, dampHz, decim, M.SR) { }

        /// <summary>baseRate: sample rate of the buffers that will be processed (e.g. a half-rate music layer).</summary>
        public Fdn(float sizeMs, float rt60, float dampHz, int decim, double baseRate)
        {
            dec = decim < 2 ? 1 : 2;
            double sr = baseRate / dec;
            float[] ratio = { 1.000f, 1.137f, 1.271f, 1.423f, 1.567f, 1.733f, 1.889f, 2.083f };
            var l = new int[8]; var g = new float[8];
            int mx = 0;
            for (int j = 0; j < 8; j++)
            {
                l[j] = (int)(sizeMs * ratio[j] * sr / 1000.0) | 1;
                mx = Math.Max(mx, l[j]);
                g[j] = (float)Math.Pow(10.0, -3.0 * l[j] / sr / rt60);
            }
            S = 1; while (S < mx + 2) S <<= 1;
            msk = S - 1;
            d = new float[8 * S];
            l0 = l[0]; l1 = l[1]; l2 = l[2]; l3 = l[3]; l4 = l[4]; l5 = l[5]; l6 = l[6]; l7 = l[7];
            g0 = g[0]; g1 = g[1]; g2 = g[2]; g3 = g[3]; g4 = g[4]; g5 = g[5]; g6 = g[6]; g7 = g[7];
            damp = (float)(1.0 - Math.Exp(-M.Tau * Math.Min(dampHz, 0.45 * sr) / sr));
            ap1 = new float[Math.Max(3, (int)(sizeMs * 0.21 * sr / 1000.0))];
            ap2 = new float[Math.Max(3, (int)(sizeMs * 0.077 * sr / 1000.0))];
        }

        /// <summary>Adds wet·reverb(inL,inR) to outL/outR (all the same length).</summary>
        public void Process(float[] inL, float[] inR, float[] outL, float[] outR, float wet, int pre)
        {
            int n = inL.Length, nf = (n + dec - 1) / dec;
            int preF = pre > 0 ? Math.Min(nf, (pre + dec - 1) / dec) : 0;
            float[] dd = d, a1 = ap1, a2 = ap2;
            int na1 = a1.Length, na2 = a2.Length, sz = S, m = msk;
            int L0 = l0, L1 = l1, L2 = l2, L3 = l3, L4 = l4, L5 = l5, L6 = l6, L7 = l7;
            float G0 = g0, G1 = g1, G2 = g2, G3 = g3, G4 = g4, G5 = g5, G6 = g6, G7 = g7, dm = damp;
            float S0 = s0, S1 = s1, S2 = s2, S3 = s3, S4 = s4, S5 = s5, S6 = s6, S7 = s7, pl = prevL, pr = prevR;
            int W = w, P1 = p1, P2 = p2;
            const float nrm = 0.35355339f;
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 0 && preF == 0) continue;
                for (int f = pass == 0 ? nf - preF : 0; f < nf; f++)
                {
                    int i = f * dec;
                    float xl, xr;
                    if (dec == 1) { xl = inL[i]; xr = inR[i]; }
                    else
                    {
                        int i2 = i + 1 < n ? i + 1 : i;
                        xl = 0.5f * (inL[i] + inL[i2]); xr = 0.5f * (inR[i] + inR[i2]);
                    }
                    float mid = 0.5f * (xl + xr), side = 0.5f * (xl - xr);
                    float e1 = a1[P1], v1 = mid + 0.6f * e1; a1[P1] = v1; float y1 = e1 - 0.6f * v1;
                    if (++P1 == na1) P1 = 0;
                    float e2 = a2[P2], v2 = y1 + 0.55f * e2; a2[P2] = v2; float y2 = e2 - 0.55f * v2;
                    if (++P2 == na2) P2 = 0;
                    xl = y2 + side + 1e-18f; xr = y2 - side + 1e-18f;

                    float x0 = dd[(W - L0) & m], x1 = dd[sz + ((W - L1) & m)], x2 = dd[2 * sz + ((W - L2) & m)], x3 = dd[3 * sz + ((W - L3) & m)];
                    float x4 = dd[4 * sz + ((W - L4) & m)], x5 = dd[5 * sz + ((W - L5) & m)], x6 = dd[6 * sz + ((W - L6) & m)], x7 = dd[7 * sz + ((W - L7) & m)];
                    S0 += dm * (x0 - S0); S1 += dm * (x1 - S1); S2 += dm * (x2 - S2); S3 += dm * (x3 - S3);
                    S4 += dm * (x4 - S4); S5 += dm * (x5 - S5); S6 += dm * (x6 - S6); S7 += dm * (x7 - S7);
                    float o0 = S0 * G0, o1 = S1 * G1, o2 = S2 * G2, o3 = S3 * G3, o4 = S4 * G4, o5 = S5 * G5, o6 = S6 * G6, o7 = S7 * G7;
                    float sum = (o0 + o1 + o2 + o3 + o4 + o5 + o6 + o7) * 0.25f;
                    float ol = (o0 - o1 + o2 - o3 + o4 - o5 + o6 - o7) * nrm;
                    float or = (o0 + o1 - o2 - o3 - o4 + o5 + o6 - o7) * nrm;
                    int wi = W & m;
                    dd[wi] = o0 - sum + xl; dd[sz + wi] = o1 - sum + xr; dd[2 * sz + wi] = o2 - sum - xl; dd[3 * sz + wi] = o3 - sum + xr;
                    dd[4 * sz + wi] = o4 - sum + xl; dd[5 * sz + wi] = o5 - sum - xr; dd[6 * sz + wi] = o6 - sum - xl; dd[7 * sz + wi] = o7 - sum + xr;
                    W++;
                    if (pass == 1)
                    {
                        if (dec == 1) { outL[i] += wet * ol; outR[i] += wet * or; }
                        else
                        {
                            outL[i] += wet * 0.5f * (pl + ol); outR[i] += wet * 0.5f * (pr + or);
                            if (i + 1 < n) { outL[i + 1] += wet * ol; outR[i + 1] += wet * or; }
                        }
                    }
                    pl = ol; pr = or;
                }
            }
            s0 = S0; s1 = S1; s2 = S2; s3 = S3; s4 = S4; s5 = S5; s6 = S6; s7 = S7; prevL = pl; prevR = pr;
            w = W; p1 = P1; p2 = P2;
        }
    }

    /// <summary>Buffer-level helpers. "wrap" = write circularly (loops), otherwise clip at the ends.</summary>
    internal static class Dsp
    {
        public static float[] Buf(double sec) { return new float[M.N(sec)]; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Put(float[] x, int i, float v, bool wrap)
        {
            if (wrap)
            {
                int n = x.Length;
                if ((uint)i >= (uint)n) { i %= n; if (i < 0) i += n; }
                x[i] += v;
            }
            else if ((uint)i < (uint)x.Length) x[i] += v;
        }

        public static float[] Noise(Rng r, int n, float amp)
        {
            var x = new float[n];
            r.Fill(x, amp);
            return x;
        }

        public static void Add(float[] dst, float[] src, float g)
        {
            int n = Math.Min(dst.Length, src.Length);
            for (int i = 0; i < n; i++) dst[i] += g * src[i];
        }

        /// <summary>dst[at + i] += g·src[i], wrapping around dst when wrap is set.</summary>
        public static void AddAt(float[] dst, float[] src, int at, float g, bool wrap)
        {
            int n = dst.Length;
            if (!wrap)
            {
                int from = Math.Max(0, -at), to = Math.Min(src.Length, n - at);
                for (int i = from; i < to; i++) dst[at + i] += g * src[i];
                return;
            }
            at %= n; if (at < 0) at += n;
            int k = 0;
            while (k < src.Length)
            {
                int pos = (at + k) % n;
                int run = Math.Min(src.Length - k, n - pos);
                for (int i = 0; i < run; i++) dst[pos + i] += g * src[k + i];
                k += run;
            }
        }

        public static void Scale(float[] x, float g) { for (int i = 0; i < x.Length; i++) x[i] *= g; }

        public static float Peak(float[] x)
        {
            float p = 0f;
            for (int i = 0; i < x.Length; i++) { float a = Math.Abs(x[i]); if (a > p) p = a; }
            return p;
        }

        public static double SumSq(float[] x)
        {
            double s0 = 0, s1 = 0, s2 = 0, s3 = 0;
            int n = x.Length, i = 0;
            for (; i + 3 < n; i += 4)
            {
                float a = x[i], b = x[i + 1], c = x[i + 2], e = x[i + 3];
                s0 += a * a; s1 += b * b; s2 += c * c; s3 += e * e;
            }
            for (; i < n; i++) s0 += x[i] * x[i];
            return s0 + s1 + s2 + s3;
        }

        public static float Rms(float[] x) { return x.Length == 0 ? 0f : (float)Math.Sqrt(SumSq(x) / x.Length); }

        /// <summary>Raised-cosine fade in/out.</summary>
        public static void Fade(float[] x, int fin, int fout)
        {
            int n = x.Length;
            fin = Math.Min(fin, n / 2); fout = Math.Min(fout, n / 2);
            for (int i = 0; i < fin; i++) x[i] *= 0.5f - 0.5f * (float)Math.Cos(Math.PI * i / fin);
            for (int i = 0; i < fout; i++) x[n - 1 - i] *= 0.5f - 0.5f * (float)Math.Cos(Math.PI * i / fout);
        }

        // ---------------------------------------------------------------- simple filters

        public static void Lp1(float[] x, float hz, int pre)
        {
            int n = x.Length; float a = M.Coef(hz), s = 0f;
            if (pre > 0) for (int i = n - Math.Min(pre, n); i < n; i++) s += a * (x[i] - s);
            for (int i = 0; i < n; i++) { s += a * (x[i] - s); x[i] = s; }
        }

        public static void Hp1(float[] x, float hz, int pre)
        {
            int n = x.Length; float a = M.Coef(hz), s = 0f;
            if (pre > 0) for (int i = n - Math.Min(pre, n); i < n; i++) s += a * (x[i] - s);
            for (int i = 0; i < n; i++) { s += a * (x[i] - s); x[i] -= s; }
        }

        public static void Lp(float[] x, float hz, float q, int pre) { Biquad.Lp(hz, q).Apply(x, pre); }
        public static void Hp(float[] x, float hz, float q, int pre) { Biquad.Hp(hz, q).Apply(x, pre); }
        public static void Bp(float[] x, float hz, float q, int pre) { Biquad.Bp(hz, q).Apply(x, pre); }
        public static void Pk(float[] x, float hz, float q, float db, int pre) { Biquad.Peak(hz, q, db).Apply(x, pre); }

        /// <summary>Copy, then band-pass.</summary>
        public static float[] BpCopy(float[] x, float hz, float q, int pre)
        {
            var y = (float[])x.Clone();
            Biquad.Bp(hz, q).Apply(y, pre);
            return y;
        }

        /// <summary>Feedback comb y = x + fb·lp(y[n-d]) (pipe/tube resonance). pre: circular pre-roll.</summary>
        public static float[] Comb(float[] x, int d, float fb, float lpHz, int pre)
        {
            int n = x.Length;
            var y = new float[n];
            var dl = new float[d];
            float a = M.Coef(lpHz), s = 0f;
            int p = 0;
            if (pre > 0)
            {
                for (int i = n - Math.Min(pre, n); i < n; i++)
                {
                    s += a * (dl[p] - s);
                    dl[p] = x[i] + fb * s;
                    if (++p == d) p = 0;
                }
            }
            for (int i = 0; i < n; i++)
            {
                s += a * (dl[p] - s);
                float v = x[i] + fb * s;
                dl[p] = v; y[i] = v;
                if (++p == d) p = 0;
            }
            return y;
        }

        /// <summary>Soft saturation with unity small-signal gain.</summary>
        public static void Saturate(float[] x, float drive)
        {
            float inv = 1f / drive;
            for (int i = 0; i < x.Length; i++) x[i] = M.Tanh(x[i] * drive) * inv;
        }

        // ---------------------------------------------------------------- events

        /// <summary>Area-normalised Hann pulse at a fractional time: an excitation whose width sets hardness.</summary>
        public static void Pulse(float[] x, double t, float amp, double width, bool wrap)
        {
            double w = Math.Max(width * M.SR, 2.0);
            double s0 = t * M.SR;
            int i0 = (int)Math.Ceiling(s0), i1 = (int)Math.Floor(s0 + w);
            float norm = (float)(2.0 / w) * amp;
            for (int i = i0; i <= i1; i++)
            {
                double u = (i - s0) / w;
                Put(x, i, norm * (0.5f - 0.5f * (float)Math.Cos(M.Tau * u)), wrap);
            }
        }

        /// <summary>Noise burst with (1-e^-t/attack)·e^-t/decay envelope.</summary>
        public static void Burst(float[] x, Rng r, double t, float amp, double attack, double decay, bool wrap)
        {
            int i0 = (int)Math.Ceiling(t * M.SR);
            int len = (int)((attack + decay * 6.9) * M.SR) + 1;
            float ka = M.Tc(attack), kd = M.Tc(decay), a = 1f, d = amp;
            for (int k = 0; k < len; k++)
            {
                Put(x, i0 + k, (1f - a) * d * r.Bi(), wrap);
                a *= ka; d *= kd;
            }
        }

        /// <summary>Exponentially decaying sine (modal partial) starting at phase 0, optional soft attack.</summary>
        public static void Tone(float[] x, double t, float f, float t60, float amp, bool wrap, double attack)
        {
            double s0 = t * M.SR;
            int i0 = (int)Math.Ceiling(s0);
            double frac = i0 - s0, w = M.Tau * f / M.SR;
            double c = Math.Cos(w), s = Math.Sin(w), re = Math.Cos(w * frac), im = Math.Sin(w * frac);
            double r = Math.Exp(-6.907755 / (t60 * M.SR)), gg = amp * Math.Pow(r, frac);
            double ka = attack > 0 ? Math.Exp(-1.0 / (attack * M.SR)) : 0.0, a = attack > 0 ? 1.0 : 0.0;
            int len = (int)(t60 * 1.05 * M.SR) + 1;
            for (int k = 0; k < len; k++)
            {
                Put(x, i0 + k, (float)(gg * im * (1.0 - a)), wrap);
                double nr = re * c - im * s; im = re * s + im * c; re = nr;
                gg *= r; a *= ka;
            }
        }

        public static void Tone(float[] x, double t, float f, float t60, float amp, bool wrap) { Tone(x, t, f, t60, amp, wrap, 0); }

        /// <summary>Gliding decaying sine: bubbles (f rising), booms (f falling, exponential glide).</summary>
        public static void Glide(float[] x, double t, float f0, float f1, double glide, double t60, float amp, double attack, bool wrap)
        {
            int i0 = (int)Math.Ceiling(t * M.SR);
            int len = (int)(t60 * 1.05 * M.SR) + 1;
            float kg = M.Tc(glide), kd = M.Decay(t60), ka = M.Tc(attack);
            float g = 1f, d = amp, a = 1f, ph = 0f;
            for (int k = 0; k < len; k++)
            {
                float f = f1 + (f0 - f1) * g;
                Put(x, i0 + k, d * (1f - a) * M.Sin(ph), wrap);
                ph += f / M.Sr; if (ph > 1f) ph -= 1f;
                g *= kg; d *= kd; a *= ka;
            }
        }

        /// <summary>Drive a two-pole resonator (unit impulse -> unit ringing) with exc and add gain·out to dst.</summary>
        public static void Ring(float[] exc, float[] dst, float f, float t60, float gain)
        {
            int n = Math.Min(exc.Length, dst.Length);
            double w = M.Tau * Math.Min(f, M.SR * 0.47f) / M.SR, r = Math.Exp(-6.907755 / (t60 * M.SR));
            double c1 = 2 * r * Math.Cos(w), c2 = r * r, b = gain * Math.Sin(w);
            double y1 = 0, y2 = 0;
            for (int i = 0; i < n; i++)
            {
                double y = b * exc[i] + c1 * y1 - c2 * y2;
                y2 = y1; y1 = y;
                dst[i] += (float)y;
            }
        }

        /// <summary>Circular version of Ring for loops (pre-rolls the loop tail).</summary>
        public static void RingLoop(float[] exc, float[] dst, float f, float t60, float gain)
        {
            int n = exc.Length;
            double w = M.Tau * f / M.SR, r = Math.Exp(-6.907755 / (t60 * M.SR));
            double c1 = 2 * r * Math.Cos(w), c2 = r * r, b = gain * Math.Sin(w);
            double y1 = 0, y2 = 0;
            int pre = Math.Min(n, M.N(t60 * 1.5) + 1);
            for (int i = n - pre; i < n; i++) { double y = b * exc[i] + c1 * y1 - c2 * y2; y2 = y1; y1 = y; }
            for (int i = 0; i < n; i++)
            {
                double y = b * exc[i] + c1 * y1 - c2 * y2;
                y2 = y1; y1 = y;
                dst[i] += (float)y;
            }
        }

        /// <summary>Bank of modes: freqs·scale, t60s, gains.</summary>
        public static void Modes(float[] exc, float[] dst, float[] f, float[] t60, float[] gain, float scale, float decayScale)
        {
            for (int k = 0; k < f.Length; k++) Ring(exc, dst, f[k] * scale, t60[k] * decayScale, gain[k]);
        }

        /// <summary>Friction / scrape: noise with stick-slip grain modulation under a smooth envelope.</summary>
        public static void Scrape(float[] x, Rng r, double t, double dur, float amp, float grainHz, bool wrap)
        {
            int i0 = (int)(t * M.SR), len = M.N(dur);
            float target = r.F(), g = 0f, a = M.Coef(grainHz * 1.5f);
            int hold = 0;
            for (int k = 0; k < len; k++)
            {
                if (--hold <= 0) { target = 0.15f + 0.85f * r.F() * r.F(); hold = (int)(M.Sr / grainHz * r.R(0.4f, 1.6f)); }
                g += a * (target - g);
                float u = k / (float)len;
                float env = (float)Math.Sin(Math.PI * u);
                Put(x, i0 + k, amp * env * g * r.Bi(), wrap);
            }
        }

        // ---------------------------------------------------------------- modulation

        /// <summary>Smooth random signal in [-1,1] that is exactly periodic over n samples (integer cycle counts).</summary>
        public static float[] Lfo(Rng r, int n, int minCyc, int maxCyc, int parts)
        {
            const int step = 64;
            int nc = n / step + 2;
            var ctl = new double[nc];
            for (int p = 0; p < parts; p++)
            {
                int k = minCyc + r.I(maxCyc - minCyc + 1);
                double ph = r.F(), a = (0.5 + r.F()) / Math.Sqrt(Math.Max(1, k));
                double inc = (double)k * step / n;
                for (int j = 0; j < nc; j++) ctl[j] += a * Math.Sin(M.Tau * (inc * j + ph));
            }
            double mx = 1e-9;
            for (int j = 0; j < nc; j++) mx = Math.Max(mx, Math.Abs(ctl[j]));
            var o = new float[n];
            for (int i = 0; i < n; i++)
            {
                int j = i / step;
                float fr = (i - j * step) * (1f / step);
                o[i] = (float)((ctl[j] + (ctl[j + 1] - ctl[j]) * fr) / mx);
            }
            return o;
        }

        // ---------------------------------------------------------------- spaces

        /// <summary>Early reflections: taps (ms, gain, pan) of src added to outL/outR, with a gentle LP per tap order.</summary>
        public static void Early(float[] src, float[] outL, float[] outR, float[] ms, float[] gain, float[] pan, bool wrap)
        {
            Early(src, outL, outR, ms, gain, pan, wrap, M.Sr);
        }

        public static void Early(float[] src, float[] outL, float[] outR, float[] ms, float[] gain, float[] pan, bool wrap, float sr)
        {
            var tmp = (float[])src.Clone();
            for (int k = 0; k < ms.Length; k++)
            {
                if (k == 2 || k == 5) Biquad.Lp(5200, 0.5, sr).Apply(tmp, wrap ? (int)(0.01f * sr) : 0);
                M.Pan(pan[k], out var gl, out var gr);
                int d = (int)Math.Round(ms[k] / 1000.0 * sr);
                AddAt(outL, tmp, d, gain[k] * gl, wrap);
                AddAt(outR, tmp, d, gain[k] * gr, wrap);
            }
        }

        /// <summary>Mono small-room tail: early taps + short FDN, added to dst.</summary>
        public static void Room(float[] dst, float[] src, float sizeMs, float rt60, float damp, float er, float tail, bool wrap)
        {
            int n = src.Length;
            var l = new float[n]; var r = new float[n];
            Early(src, l, r, new[] { sizeMs * 0.31f, sizeMs * 0.52f, sizeMs * 0.77f, sizeMs * 1.06f, sizeMs * 1.43f, sizeMs * 1.9f },
                new[] { 0.55f, 0.45f, 0.38f, 0.3f, 0.24f, 0.18f }, new[] { -0.6f, 0.7f, -0.2f, 0.4f, -0.8f, 0.9f }, wrap);
            for (int i = 0; i < n; i++) dst[i] += er * 0.7f * (l[i] + r[i]);
            var tl = new float[n]; var tr = new float[n];
            new Fdn(sizeMs, rt60, damp, 1).Process(src, src, tl, tr, 1f, wrap ? M.N(rt60 * 1.3) : 0);
            for (int i = 0; i < n; i++) dst[i] += tail * 0.7f * (tl[i] + tr[i]);
        }

        // ---------------------------------------------------------------- finishing

        /// <summary>One-shot DC clean-up: gentle high-pass then Hann-weighted mean removal (edges untouched).</summary>
        public static void CleanShot(float[] x, float hpHz)
        {
            int n = x.Length;
            if (n < 4) return;
            Hp1(x, hpHz, 0);
            double sum = 0; for (int i = 0; i < n; i++) sum += x[i];
            double m = sum / n;
            for (int i = 0; i < n; i++)
            {
                double w = Math.Sin(Math.PI * i / (n - 1));
                x[i] -= (float)(2.0 * m * w * w);
            }
        }

        /// <summary>Loop clean-up: optional circular high-pass, then exact mean removal (a constant shift keeps the seam).</summary>
        public static void CleanLoop(float[][] ch, float hpHz)
        {
            if (hpHz > 0f)
            {
                if (ch.Length == 2) Biquad.Hp(hpHz, 0.6).Apply2(ch[0], ch[1], Math.Min(ch[0].Length, M.N(0.5)));
                else foreach (var x in ch) Biquad.Hp(hpHz, 0.6).Apply(x, Math.Min(x.Length, M.N(0.5)));
            }
            foreach (var x in ch)
            {
                double s0 = 0, s1 = 0;
                int n = x.Length, i = 0;
                for (; i + 1 < n; i += 2) { s0 += x[i]; s1 += x[i + 1]; }
                if (i < n) s0 += x[i];
                float m = (float)((s0 + s1) / n);
                for (i = 0; i < n; i++) x[i] -= m;
            }
        }

        /// <summary>
        /// Look-ahead peak limiter: gain requirement spread ±1.5 ms (min filter) then box-smoothed over ±1.5 ms,
        /// which guarantees |y| ≤ ceil with click-free ramps. Only the neighbourhoods of overs are touched.
        /// Circular for loops (the work is rotated to start in the widest over-free gap).
        /// </summary>
        public static void Limit(float[][] ch, float ceil, bool circ)
        {
            int n = ch[0].Length, a = M.N(0.0015), span = 2 * a + 1;
            var idx = new System.Collections.Generic.List<int>();
            var req = new System.Collections.Generic.List<float>();
            float[] x0 = ch[0], x1 = ch.Length > 1 ? ch[1] : ch[0];
            for (int i = 0; i < n; i++)
            {
                float u = x0[i], v = x1[i];
                if (u < 0f) u = -u;
                if (v < 0f) v = -v;
                if (v > u) u = v;
                if (u > ceil) { idx.Add(i); req.Add(ceil / u); }
            }
            int m = idx.Count;
            if (m == 0) return;
            // pivot: middle of the widest gap between overs (wrap gap included when circular)
            int p = 0, first = 0;
            if (circ)
            {
                int best = idx[0] + n - idx[m - 1], bk = 0;
                for (int k = 1; k < m; k++) { int gap = idx[k] - idx[k - 1]; if (gap > best) { best = gap; bk = k; } }
                if (best <= 2 * span + 2) { LimitDense(ch, ceil, circ); return; }
                int prev = bk == 0 ? idx[m - 1] - n : idx[bk - 1];
                p = prev + best / 2; if (p < 0) p += n;
                first = bk;
            }
            int kk = 0;
            while (kk < m)
            {
                // gather one cluster in virtual (rotated) coordinates
                int k0 = kk;
                int vs = Virt(idx[(first + kk) % m], p, n), ve = vs;
                kk++;
                while (kk < m)
                {
                    int v = Virt(idx[(first + kk) % m], p, n);
                    if (v - ve > 2 * span) break;
                    ve = v; kk++;
                }
                int r0 = vs - span, r1 = ve + span;           // region, inclusive
                if (!circ) { r0 = Math.Max(0, r0); r1 = Math.Min(n - 1, r1); }
                int len = r1 - r0 + 1;
                var g = new float[len];
                for (int j = 0; j < len; j++) g[j] = 1f;
                for (int k = k0; k < kk; k++)
                {
                    int c = Virt(idx[(first + k) % m], p, n) - r0;
                    float q = req[(first + k) % m];
                    int lo = Math.Max(0, c - a), hi = Math.Min(len - 1, c + a);
                    for (int j = lo; j <= hi; j++) if (g[j] > q) g[j] = q;
                }
                double acc = 0;
                for (int j = -a; j <= a; j++) acc += j >= 0 && j < len ? g[j] : 1f;
                for (int j = 0; j < len; j++)
                {
                    float sm = (float)(acc / span);
                    int si = r0 + j + p; if (si >= n) si -= n; if (si >= n) si -= n;
                    for (int c = 0; c < ch.Length; c++)
                    {
                        float v = ch[c][si] * sm;
                        ch[c][si] = v > ceil ? ceil : (v < -ceil ? -ceil : v);
                    }
                    int add = j + a + 1, sub = j - a;
                    acc += (add < len ? g[add] : 1f) - (sub >= 0 ? g[sub] : 1f);
                }
            }
        }

        static int Virt(int i, int p, int n) { int v = i - p; return v < 0 ? v + n : v; }

        /// <summary>Fallback for material that is over the ceiling almost everywhere.</summary>
        static void LimitDense(float[][] ch, float ceil, bool circ)
        {
            int n = ch[0].Length, a = M.N(0.0015);
            var g = new float[n];
            for (int j = 0; j < n; j++) g[j] = 1f;
            for (int c = 0; c < ch.Length; c++)
            {
                var x = ch[c];
                for (int i = 0; i < n; i++)
                {
                    float v = Math.Abs(x[i]);
                    if (v <= ceil) continue;
                    float q = ceil / v;
                    for (int k = -a; k <= a; k++)
                    {
                        int j = i + k;
                        if (j < 0) { if (!circ) continue; j += n; } else if (j >= n) { if (!circ) continue; j -= n; }
                        if (g[j] > q) g[j] = q;
                    }
                }
            }
            int w = 2 * a + 1;
            double acc = 0;
            for (int k = -a; k <= a; k++) acc += k < 0 ? (circ ? g[k + n] : 1f) : g[k];
            var sm = new float[n];
            for (int i = 0; i < n; i++)
            {
                sm[i] = (float)(acc / w);
                int add = i + a + 1, sub = i - a;
                acc += (add < n ? g[add] : (circ ? g[add - n] : 1f)) - (sub >= 0 ? g[sub] : (circ ? g[sub + n] : 1f));
            }
            for (int c = 0; c < ch.Length; c++)
            {
                var x = ch[c];
                for (int i = 0; i < n; i++) { float v = x[i] * sm[i]; x[i] = v > ceil ? ceil : (v < -ceil ? -ceil : v); }
            }
        }

        // ---------------------------------------------------------------- multirate

        /// <summary>dst += g · (lo interpolated up by an integer factor), circular (dst.Length == lo.Length · factor).</summary>
        public static void UpAdd(float[] lo, int factor, float[] dst, float g)
        {
            int m = lo.Length;
            float inv = 1f / factor;
            for (int k = 0; k < m; k++)
            {
                float a = lo[k] * g, d = ((k + 1 == m ? lo[0] : lo[k + 1]) * g - a) * inv;
                int o = k * factor;
                for (int j = 0; j < factor; j++) dst[o + j] += a + d * j;
            }
        }

        /// <summary>dst (half length) += g · pair average of src, circular-safe.</summary>
        public static void DownAdd(float[] src, float[] dst, float g)
        {
            int m = Math.Min(dst.Length, src.Length / 2);
            for (int k = 0; k < m; k++) dst[k] += 0.5f * g * (src[2 * k] + src[2 * k + 1]);
        }

        /// <summary>Noise generated and shaped at SR/factor (cheap for low-frequency beds), interpolated up to n.</summary>
        public static float[] LowNoise(Rng r, int n, int factor, Action<float[], float> shape)
        {
            var lo = Noise(r, n / factor, 1f);
            shape(lo, M.Sr / factor);
            var y = new float[n];
            UpAdd(lo, factor, y, 1f);
            return y;
        }
    }
}
