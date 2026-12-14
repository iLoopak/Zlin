using System;

namespace Zvuk
{
    public static partial class Forge
    {
        // Rail detent on Vlasta's car, powered preset in the SUV, tired spring
        // in Patrik's wagon. The spring repeats exactly when Vojta sits back down.
        static Pcm Seat(string name)
        {
            var random = new Rng(name, null);
            bool rail = name == "seat.rail", motor = name == "seat.motor";
            var x = new float[M.N(rail ? .23 : motor ? .73 : .55)];
            if (rail)
            {
                Dsp.Burst(x, random, .005, .42f, .0002, .010, false);
                Dsp.Scrape(x, random, .01, .05, .08f, 136f, false);
                Dsp.Pulse(x, .054, .45f, .001, false);
                Dsp.Tone(x, .055, 465f, .13f, .42f, false);
                Dsp.Tone(x, .055, 1580f, .065f, .29f, false);
            }
            else if (motor)
            {
                Dsp.Pulse(x, .014, .22f, .0014, false);
                double phase = 0;
                for (int i = 0; i < x.Length; i++)
                {
                    double t = (double)i / Rate;
                    double speed = Math.Min(1, Math.Min(t / .073, Math.Max(0, (.638 - t) / .064)));
                    phase += (146 + 154 * speed + 3 * Math.Sin(t * 43)) * Math.PI * 2 / Rate;
                    x[i] += (float)(speed * (.13 * Math.Sin(phase) + .043 * Math.Sin(phase * 2.98) + .008 * random.Bi()));
                }
                Dsp.Burst(x, random, .644, .27f, .0008, .009, false);
            }
            else
            {
                for (int i = 0; i < 8; i++)
                {
                    double t = .015 + .031 * i + .007 * random.F();
                    float f = 445f + 106f * (float)Math.Sin(i * .61);
                    Dsp.Glide(x, t, f, f * .74f, .031, .105, .13f, .002, false);
                    Dsp.Glide(x, t, f * 2.78f, f * 2.3f, .04, .069, .052f, .001, false);
                }
                Dsp.Scrape(x, random, .01, .28, .12f, 127f, false);
                Dsp.Tone(x, .29, 109f, .22f, .24f, false);
                Dsp.Burst(x, random, .29, .41f, .001, .008, false);
            }
            return Shot(name, x, motor ? -5 : -1);
        }
    }
}
