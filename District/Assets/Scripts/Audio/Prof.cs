using System;
using System.Diagnostics;
namespace Zvuk {
  static class Prof {
    [ThreadStatic] static Stopwatch sw;
    [Conditional("ZVUK_PROFILE")]
    public static void T(string label) {
      if (sw == null) sw = Stopwatch.StartNew();
      if (label != null) Console.WriteLine("  prof {0,-8} {1,7:0.0} ms", label, sw.Elapsed.TotalMilliseconds);
      sw.Restart();
    }
  }
}
