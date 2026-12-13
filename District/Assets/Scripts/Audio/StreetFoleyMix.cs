using System;

namespace Zvuk
{
    internal enum ContactTone { Masonry, Timber, Bin, Bodywork }

    // Audio only. The physics owns which face was touched and the two
    // components of relative velocity, before restitution or prop movement.
    internal readonly struct StreetImpact
    {
        public readonly string Main;
        public readonly int Variants;
        public readonly float Gain, Rub, Pitch;
        public StreetImpact(string main, int variants, float gain, float rub, float pitch)
        {
            Main = main; Variants = variants; Gain = gain; Rub = rub; Pitch = pitch;
        }
    }

    internal static class StreetFoleyMix
    {
        public const int ImpactVariants = 3;
        public const int RubVariants = 3;
        public const string RubName = "impact.rub";
        public const string DoorOpen = "trolley.slide.open", DoorClose = "trolley.slide.close";
        public const float ChimeLead = .8f;

        public static string Family(ContactTone material, bool full) => material switch
        {
            ContactTone.Timber => full ? "impact.wood.knock" : "impact.wood.tap",
            ContactTone.Bin => full ? "impact.bin.knock" : "impact.bin.tap",
            ContactTone.Bodywork => full ? "impact.heavy" : "impact.minor",
            _ => full ? "impact.fixed.knock" : "impact.fixed.tap"
        };

        static float Smooth(float value)
        {
            float u = Math.Clamp(value, 0f, 1f);
            return u * u * (3f - 2f * u);
        }

        public static StreetImpact Impact(ContactTone material, float closing, float shear, bool lightBody)
        {
            if (!(closing > .7f) || float.IsInfinity(closing)) return default;

            float load = Smooth((closing - .7f) / 10.3f);
            // Do not turn a fast brush along a kerb into a head-on crash.
            // A glancing scrape is behind, not in place of, the first knock.
            float rub = Smooth((shear - 1.7f) / 5.5f) * (1f - Smooth((closing - 1.5f) / 3.8f));
            if (float.IsNaN(rub)) rub = 0f;
            float upper, threshold, grit;
            switch (material)
            {
                case ContactTone.Timber: upper = .59f; threshold = 4.7f; grit = .15f; break;
                case ContactTone.Bin: upper = .56f; threshold = 3.9f; grit = .13f; break;
                case ContactTone.Bodywork: upper = .86f; threshold = 5.6f; grit = .18f; break;
                default: upper = .9f; threshold = 5.1f; grit = .22f; break;
            }
            float gain = (.13f + (upper - .13f) * load) * (1f - .42f * rub);
            float pitch = 1.045f - .12f * load;
            if (material == ContactTone.Bodywork) pitch *= lightBody ? 1.045f : .965f;
            return new StreetImpact(Family(material, closing >= threshold),
                material == ContactTone.Bodywork ? 4 : ImpactVariants, gain, grit * rub, pitch);
        }
    }
}
