using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Zvuk;

// Audio lab: renders every Zvuk.Forge clip, writes 16-bit WAVs (+ loops played 3x), prints a level / seam table
// and exits non-zero when a clip clips, carries DC, or a loop seam is rougher than the clip itself.
static partial class Lab
{
    const float ClipLimit = 0.98f, DcLimit = 0.002f;

    sealed class Row
    {
        public string Name;
        public Pcm Pcm;
        public double Ms;
        public double Sec, PeakDb, RmsDb, Dc, Seam, SeamD;
        public List<string> Errors = new List<string>();
    }

    static int Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (args.Length < 1)
        {
            Console.Error.WriteLine("usage: dotnet run -c Release -- <outDir> [name-filter | --barumka | --nocni | --ulice]");
            return 2;
        }
        string outDir = args[0];
        string filter = args.Length > 1 ? args[1] : null;
        bool square = filter == "--barumka";
        bool night = filter == "--nocni";
        bool street = filter == "--ulice";
        if (square) filter = "rally.";
        if (night) filter = "night.";
        Directory.CreateDirectory(outDir);

        var names = Forge.All();
        if (names.Distinct().Count() != names.Length) { Console.Error.WriteLine("duplicate clip names"); return 1; }
        var pick = names.Where(n => street
            ? n.StartsWith("impact.", StringComparison.Ordinal) || n.StartsWith("trolley.", StringComparison.Ordinal)
            : filter == null || n.Contains(filter)).ToArray();

        // 1) cold, sequential, single thread: this is the startup cost (JIT included)
        var rows = new List<Row>();
        var total = Stopwatch.StartNew();
        foreach (var n in pick)
        {
            var sw = Stopwatch.StartNew();
            var p = Forge.Make(n);
            sw.Stop();
            rows.Add(new Row { Name = n, Pcm = p, Ms = sw.Elapsed.TotalMilliseconds });
        }
        total.Stop();
        double coldMs = total.Elapsed.TotalMilliseconds;

        // 2) warm sequential pass (steady-state JIT) for reference
        var warm = Stopwatch.StartNew();
        foreach (var n in pick) Forge.Make(n);
        warm.Stop();

        // 3) concurrent pass on worker threads: must reproduce identical data (determinism + no shared state)
        var par = new Pcm[pick.Length];
        var psw = Stopwatch.StartNew();
        Parallel.For(0, pick.Length, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i => par[i] = Forge.Make(pick[i]));
        psw.Stop();

        bool unknownThrows = false;
        try { Forge.Make("no.such.clip"); } catch (ArgumentException) { unknownThrows = true; }

        int failures = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            Analyse(row);
            if (!Same(row.Pcm, par[i])) row.Errors.Add("non-deterministic under concurrency");
            Write(Path.Combine(outDir, row.Name + ".wav"), row.Pcm, 1);
            if (row.Pcm.Loop) Write(Path.Combine(outDir, row.Name + ".x3.wav"), row.Pcm, 3);
            if (row.Errors.Count > 0) failures++;
        }

        Console.WriteLine();
        Console.WriteLine("{0,-22} {1,7} {2,2} {3,4} {4,7} {5,7} {6,8} {7,6} {8,6} {9,8} {10}",
            "clip", "sec", "ch", "loop", "peak", "rms", "dc", "seam", "seam'", "ms", "status");
        Console.WriteLine(new string('-', 104));
        foreach (var row in rows)
        {
            var p = row.Pcm;
            string seam = p.Loop ? row.Seam.ToString("0.00") : "-";
            string seamD = p.Loop ? row.SeamD.ToString("0.00") : "-";
            string loop = p.Loop ? (p.RefRpm > 0 ? ((int)p.RefRpm).ToString() : "yes") : "";
            Console.WriteLine("{0,-22} {1,7:0.000} {2,2} {3,4} {4,7:0.0} {5,7:0.0} {6,8:0.00000} {7,6} {8,6} {9,8:0.0} {10}",
                row.Name, row.Sec, p.Channels, loop, row.PeakDb, row.RmsDb, row.Dc, seam, seamD, row.Ms,
                row.Errors.Count == 0 ? "ok" : string.Join("; ", row.Errors));
        }
        Console.WriteLine(new string('-', 104));
        Console.WriteLine("seam = |x[0]-x[n-1]| / p99.9(|x[i+1]-x[i]|); seam' = same for the first derivative (must be <= 1)");
        Console.WriteLine("render, cold single-thread (JIT incl.): {0,8:0.0} ms for {1} clips", coldMs, rows.Count);
        Console.WriteLine("render, warm single-thread:             {0,8:0.0} ms", warm.Elapsed.TotalMilliseconds);
        Console.WriteLine("render, parallel x{0}:                    {1,8:0.0} ms", Environment.ProcessorCount, psw.Elapsed.TotalMilliseconds);
        Console.WriteLine("slowest: " + string.Join(", ", rows.OrderByDescending(r => r.Ms).Take(6).Select(r => r.Name + " " + r.Ms.ToString("0") + " ms")));
        double audio = rows.Sum(r => r.Sec);
        Console.WriteLine("audio: {0:0.0} s total, {1:0.0} MB as float PCM", audio, rows.Sum(r => r.Pcm.Data.Length) * 4 / 1048576.0);
        if (!unknownThrows) { Console.WriteLine("FAIL: Make(unknown) did not throw ArgumentException"); failures++; }
        if (failures > 0) { Console.WriteLine("FAILED: {0} clip(s)", failures); return 1; }
        if (square) RallyPreview(outDir, rows);
        if (night) NightPreview(outDir, rows);
        if (street) StreetPreview(outDir, rows);
        Console.WriteLine("all checks passed -> " + Path.GetFullPath(outDir));
        return 0;
    }

    static void Analyse(Row row)
    {
        var p = row.Pcm;
        int ch = p.Channels;
        if (p.Name != row.Name) row.Errors.Add("name mismatch");
        if (p.Rate != Forge.Rate) row.Errors.Add("rate " + p.Rate);
        if (ch != 1 && ch != 2) row.Errors.Add("channels " + ch);
        if (p.Data == null || p.Data.Length == 0 || p.Data.Length % ch != 0) { row.Errors.Add("bad data length"); return; }
        if (p.Name.StartsWith("engine.") && p.Loop && p.RefRpm <= 0) row.Errors.Add("engine loop without RefRpm");
        int n = p.Data.Length / ch;
        row.Sec = n / (double)p.Rate;
        double ss = 0, peak = 0, dcMax = 0;
        bool bad = false;
        for (int c = 0; c < ch; c++)
        {
            double sum = 0;
            for (int i = 0; i < n; i++)
            {
                float v = p.Data[i * ch + c];
                if (float.IsNaN(v) || float.IsInfinity(v)) bad = true;
                sum += v; ss += (double)v * v;
                peak = Math.Max(peak, Math.Abs(v));
            }
            dcMax = Math.Max(dcMax, Math.Abs(sum / n));
        }
        if (bad) row.Errors.Add("NaN/Inf");
        row.PeakDb = 20 * Math.Log10(Math.Max(1e-12, peak));
        row.RmsDb = 10 * Math.Log10(Math.Max(1e-24, ss / (n * (double)ch)));
        row.Dc = dcMax;
        if (peak > ClipLimit) row.Errors.Add("clips");
        if (dcMax > DcLimit) row.Errors.Add("DC");
        if (!p.Loop) return;
        for (int c = 0; c < ch; c++)
        {
            var x = new float[n];
            for (int i = 0; i < n; i++) x[i] = p.Data[i * ch + c];
            var d1 = new float[n - 1];
            for (int i = 0; i < n - 1; i++) d1[i] = Math.Abs(x[i + 1] - x[i]);
            var d2 = new float[n - 2];
            for (int i = 0; i < n - 2; i++) d2[i] = Math.Abs(x[i + 2] - 2 * x[i + 1] + x[i]);
            double q1 = Quantile(d1, 0.999), q2 = Quantile(d2, 0.999);
            double jump = Math.Abs(x[0] - x[n - 1]);
            double dd = Math.Max(Math.Abs(x[0] - 2 * x[n - 1] + x[n - 2]), Math.Abs(x[1] - 2 * x[0] + x[n - 1]));
            row.Seam = Math.Max(row.Seam, jump / Math.Max(1e-12, q1));
            row.SeamD = Math.Max(row.SeamD, dd / Math.Max(1e-12, q2));
        }
        if (row.Seam > 1) row.Errors.Add("seam");
        if (row.SeamD > 1) row.Errors.Add("seam'");
    }

    /// <summary>q-quantile by in-place quickselect.</summary>
    static double Quantile(float[] a, double q)
    {
        int k = (int)(q * (a.Length - 1)), lo = 0, hi = a.Length - 1;
        var rnd = new Random(1);
        while (lo < hi)
        {
            float pivot = a[lo + rnd.Next(hi - lo + 1)];
            int i = lo, j = hi;
            while (i <= j)
            {
                while (a[i] < pivot) i++;
                while (a[j] > pivot) j--;
                if (i <= j) { float t = a[i]; a[i] = a[j]; a[j] = t; i++; j--; }
            }
            if (k <= j) hi = j; else if (k >= i) lo = i; else break;
        }
        return a[k];
    }

    static bool Same(Pcm a, Pcm b)
    {
        if (a.Channels != b.Channels || a.Loop != b.Loop || a.RefRpm != b.RefRpm || a.Data.Length != b.Data.Length) return false;
        for (int i = 0; i < a.Data.Length; i++) if (BitConverter.SingleToInt32Bits(a.Data[i]) != BitConverter.SingleToInt32Bits(b.Data[i])) return false;
        return true;
    }

    static void Write(string path, Pcm p, int repeat)
    {
        int frames = p.Data.Length / p.Channels * repeat;
        int bytes = frames * p.Channels * 2;
        using (var w = new BinaryWriter(File.Create(path)))
        {
            w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes);
            w.Write(new[] { 'W', 'A', 'V', 'E' }); w.Write(new[] { 'f', 'm', 't', ' ' });
            w.Write(16); w.Write((short)1); w.Write((short)p.Channels); w.Write(p.Rate);
            w.Write(p.Rate * p.Channels * 2); w.Write((short)(p.Channels * 2)); w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
            var buf = new byte[p.Data.Length * 2];
            for (int i = 0; i < p.Data.Length; i++)
            {
                int v = (int)Math.Round(Math.Max(-1f, Math.Min(1f, p.Data[i])) * 32767f);
                buf[2 * i] = (byte)v; buf[2 * i + 1] = (byte)(v >> 8);
            }
            for (int k = 0; k < repeat; k++) w.Write(buf);
        }
    }
}
