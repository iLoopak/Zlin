using System;

namespace Zvuk
{
    public static partial class Forge
    {
        // Original material-specific contacts. Short and dry: ambient street
        // and wet tyres are their own sounds, not printed into these clips.
        static Pcm StreetContact(string name, ContactTone material, bool full, int variant)
        {
            var r = new Rng(name, "material");
            int n = M.N(full ? .50 : .26);
            var voice = new float[n];
            var taps = new float[n];
            var grains = new float[n];
            double t = .003 + .0013 * variant;
            float bend = 1f + (variant - 1f) * .068f;
            switch (material)
            {
                case ContactTone.Timber:
                    // The bumper unloads into two dry slats. A tiny bolt
                    // buzz is inside the hit, not a second airborne landing.
                    Dsp.Pulse(taps, t, 1f, .00115, false);
                    Dsp.Pulse(taps, t + .014 + .006 * variant, full ? .72f : .33f, .0016, false);
                    if (full) Dsp.Pulse(taps, t + .046 + .008 * variant, .38f, .0022, false);
                    Dsp.Modes(taps, voice, new[] { 218f, 464f, 689f, 1267f, 1793f, 2428f },
                        new[] { .12f, .085f, .063f, .058f, .037f, .024f },
                        new[] { .94f, 1f, .74f, .48f, .27f, .17f }, bend, full ? 1f : .66f);
                    for (int i = 0; i < (full ? 12 : 4); i++)
                        Dsp.Burst(grains, r, t + (full ? .085 : .028) * r.F() * r.F(),
                            r.R(.15f, .85f), .00025, r.R(.0016f, .0036f), false);
                    Dsp.Bp(grains, 1710f * bend, .78f, 0);
                    Dsp.Add(voice, grains, full ? 1f : .74f);
                    Dsp.Hp(voice, 89f, .7f, 0);
                    Dsp.Lp(voice, 5200f, .74f, 0);
                    break;
                case ContactTone.Bin:
                    // Pressed sheet rings around the rim, then flutters.
                    // Modes are not integer multiples: this is not a bell.
                    Dsp.Pulse(taps, t, 1f, .00050, false);
                    if (full) Dsp.Pulse(taps, t + .027 + .005 * variant, -.55f, .00064, false);
                    Dsp.Modes(taps, voice, new[] { 351f, 817f, 1132f, 1576f, 2314f, 3329f, 4182f },
                        new[] { .19f, .23f, .28f, .21f, .16f, .12f, .10f },
                        new[] { .55f, .94f, .67f, .42f, .7f, .39f, .24f }, bend, full ? 1f : .73f);
                    var rattles = new float[n];
                    for (int i = 0; i < (full ? 8 : 3); i++)
                        Dsp.Pulse(rattles, t + .017 + (full ? .115 : .035) * r.F(),
                            r.R(.10f, .32f) * r.Sign(), .00024, false);
                    Dsp.Modes(rattles, voice, new[] { 783f, 1529f, 2717f, 3593f },
                        new[] { .10f, .08f, .078f, .04f },
                        new[] { .42f, .37f, .22f, .21f }, bend, 1f);
                    Dsp.Burst(grains, r, t, 1f, .00016, .006, false);
                    Dsp.Bp(grains, 3270f * bend, .85f, 0);
                    Dsp.Add(voice, grains, .35f);
                    Dsp.Hp(voice, 160f, .7f, 0);
                    Dsp.Lp(voice, 7200f, .72f, 0);
                    break;
                default:
                    // Fixed masonry/kerb: the car's own frame supplies the
                    // low knock; the surface supplies a short grain, no glass.
                    Dsp.Pulse(taps, t, 1f, .0018, false);
                    Dsp.Pulse(taps, t + .011 + .003 * variant, .56f, .0026, false);
                    Dsp.Modes(taps, voice, new[] { 121f, 237f, 372f, 559f, 892f },
                        new[] { .19f, .14f, .12f, .069f, .046f },
                        new[] { 1.18f, .73f, .46f, .33f, .14f }, bend, full ? 1f : .60f);
                    if (full) Dsp.Glide(voice, t, 114f * bend, 56f, .04, .20, 1.38f, .002, false);
                    for (int i = 0; i < (full ? 31 : 9); i++)
                        Dsp.Burst(grains, r, t + (full ? .13 : .04) * r.F() * r.F(),
                            r.R(.20f, .92f), .00019, r.R(.0015f, .0070f), false);
                    if (full) Dsp.Scrape(grains, r, .024, .158, .36f, 89f, false);
                    Dsp.Bp(grains, 1970f * bend, .74f, 0);
                    Dsp.Add(voice, grains, full ? 1.2f : .70f);
                    Dsp.Hp(voice, 46f, .7f, 0);
                    Dsp.Lp(voice, 9100f, .72f, 0);
                    break;
            }
            return Shot(name, voice, (full ? -.18f : -2.05f) - .45f * variant);
        }

        static Pcm StreetRub(string name, int variant)
        {
            var r = new Rng(name, "stick-slip");
            int n = M.N(.28 + .02 * variant);
            var body = new float[n];
            var edge = new float[n];
            Dsp.Scrape(body, r, .005, .205 + .022 * variant, .82f, 55f + 14f * variant, false);
            Dsp.Scrape(edge, r, .024, .17 + .026 * variant, .5f, 128f - 11f * variant, false);
            Dsp.Bp(body, 820f + 135f * variant, .74f, 0);
            Dsp.Bp(edge, 2450f + 120f * variant, .85f, 0);
            Dsp.Add(body, edge, .67f);
            Dsp.Lp(body, 4800f, .65f, 0);
            return Shot(name, body, -4.7f - .45f * variant);
        }

        static Pcm SlidingTrolley(string name, bool closing)
        {
            var r = new Rng(name, "line-9");
            int n = M.N(closing ? .66 : .60);
            var mix = new float[n];
            var seal = new float[n];
            var rails = new float[n];
            var latch = new float[n];
            var motor = new float[n];
            // On open, a quick seal and handle release. No shut-door slam.
            // On close, leave the short chime to Sound; end with a damped catch.
            Dsp.Burst(seal, r, .006, 1f, .004, closing ? .029 : .071, false);
            Dsp.Bp(seal, closing ? 2590f : 3510f, .83f, 0);
            Dsp.Add(mix, seal, closing ? .28f : .81f);
            Dsp.Scrape(rails, r, closing ? .028 : .051, closing ? .422 : .344, .91f, 55f, false);
            Dsp.Bp(rails, closing ? 416f : 537f, .77f, 0);
            Dsp.Add(mix, rails, .78f);
            Dsp.Glide(motor, .026, closing ? 276f : 234f, closing ? 222f : 315f,
                .055, closing ? .37 : .31, .092f, .012, false);
            Dsp.Glide(motor, .036, closing ? 494f : 503f, closing ? 447f : 609f,
                .083, closing ? .30 : .32, .036f, .016, false);
            Dsp.Add(mix, motor, 1f);
            Dsp.Pulse(latch, closing ? .484 : .009, 1f, closing ? .0017 : .0006, false);
            Dsp.Pulse(latch, closing ? .501 : .405, closing ? .61f : .24f, .00044, false);
            Dsp.Modes(latch, mix,
                closing ? new[] { 149f, 276f, 465f, 1239f, 2118f }
                        : new[] { 383f, 728f, 1239f, 1818f, 3983f },
                new[] { .13f, .085f, .056f, .042f, .024f },
                closing ? new[] { 1.04f, .76f, .51f, .27f, .13f }
                        : new[] { .25f, .35f, .53f, .33f, .17f }, 1f, 1f);
            Dsp.Hp(mix, 74f, .74f, 0);
            Dsp.Lp(mix, closing ? 5400f : 6350f, .74f, 0);
            return Shot(name, mix, closing ? -3.2f : -3.7f);
        }
    }
}
