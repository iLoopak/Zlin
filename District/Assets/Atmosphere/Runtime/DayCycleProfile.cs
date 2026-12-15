using System;
using UnityEngine;

namespace Zlin.Atmosphere
{
    /// <summary>
    /// Look of the sky light at one sun elevation. Light colours are linear and go to the shader unconverted,
    /// exactly like the constants that were hard-coded in District/Dusk; the background is an sRGB camera colour.
    /// </summary>
    [Serializable]
    public struct SkyKey
    {
        [Tooltip("Sun elevation in degrees")] public float elevation;
        [Tooltip("Ambient sky light, linear (original .26 .357 .58)")] public Vector3 ambient;
        [Tooltip("Key light colour, linear (original .53 .357 .26)")] public Vector3 key;
        [Tooltip("Distance haze colour, linear (original .19 .2 .29)")] public Vector3 haze;
        [Tooltip("Distance haze amount (original .57)")] public float hazeAmount;
        [Tooltip("Sky tint in wet asphalt reflections (original 1 1 1)")] public Vector3 skyTint;
        [Tooltip("Brightness of reflected sky in glass and car paint (original 1)")] public float skyScale;
        [Tooltip("Camera clear colour, sRGB (original #59607C)")] public Color background;

        public SkyKey(float elevation, Vector3 ambient, Vector3 key, Vector3 haze, float hazeAmount, Vector3 skyTint, float skyScale, Color background)
        {
            this.elevation = elevation; this.ambient = ambient; this.key = key; this.haze = haze; this.hazeAmount = hazeAmount;
            this.skyTint = skyTint; this.skyScale = skyScale; this.background = background;
        }

        public static SkyKey Blend(in SkyKey a, in SkyKey b, float t) => new(
            Mathf.Lerp(a.elevation, b.elevation, t), Vector3.Lerp(a.ambient, b.ambient, t), Vector3.Lerp(a.key, b.key, t),
            Vector3.Lerp(a.haze, b.haze, t), Mathf.Lerp(a.hazeAmount, b.hazeAmount, t), Vector3.Lerp(a.skyTint, b.skyTint, t),
            Mathf.Lerp(a.skyScale, b.skyScale, t), Color.Lerp(a.background, b.background, t));
    }

    /// <summary>
    /// Time-of-day look keyed by sun elevation. Evening keys cover sunset and dusk, morning keys dawn.
    /// Both lists share their highest (day) and lowest (night) keys, so switching branch at solar noon and
    /// solar midnight changes nothing. Between keys the blend is a smoothstep: continuous, no overshoot,
    /// therefore no exposure jumps or bounces.
    /// </summary>
    [Serializable]
    public class DayCycleProfile
    {
        [NonSerialized] public bool vibrantCity;
        [Tooltip("Keys from high sun to deep night, used after solar noon")] public SkyKey[] evening;
        [Tooltip("Keys from high sun to deep night, used before solar noon")] public SkyKey[] morning;
        [Tooltip("Lowest elevation of the shadow-casting key light, original 38°")] public float keyMinimumElevation = 38;
        [Tooltip("Street lamps switch on between these sun elevations (high → low)")] public Vector2 lampsOn = new(1.5f, -3.5f);
        [Tooltip("Windows light up between these sun elevations (high → low)")] public Vector2 windowsOn = new(7, -4.5f);
        [Tooltip("Vehicle lights come on between these sun elevations (high → low)")] public Vector2 vehiclesOn = new(5, -2);
        [Tooltip("Share of occupied rooms by hour; lit windows go out one by one late at night")] public AnimationCurve occupancy;

        public SkyKey Sample(float elevation, bool beforeNoon)
        {
            var keys = beforeNoon && morning != null && morning.Length > 0 ? morning : evening;
            if (elevation >= keys[0].elevation) return keys[0];
            for (int i = 1; i < keys.Length; i++)
            {
                if (elevation < keys[i].elevation) continue;
                float t = Mathf.InverseLerp(keys[i - 1].elevation, keys[i].elevation, elevation);
                return t <= 0 ? keys[i - 1] : t >= 1 ? keys[i] : SkyKey.Blend(keys[i - 1], keys[i], t * t * (3 - 2 * t));
            }
            return keys[^1];
        }

        /// <summary>0 … 1 between <c>on.x</c> (off above) and <c>on.y</c> (fully on below), smooth.</summary>
        public static float Ramp(Vector2 on, float elevation)
        {
            if (elevation >= on.x) return 0;
            if (elevation <= on.y) return 1;
            float t = (on.x - elevation) / (on.x - on.y);
            return t * t * (3 - 2 * t);
        }

        /// <summary>Occupancy for an hour, wrapping smoothly across midnight.</summary>
        public float Occupancy(float hour)
        {
            if (occupancy == null || occupancy.length == 0) return 1;
            return Mathf.Clamp01(occupancy.Evaluate(Mathf.Repeat(hour, 24)));
        }

        static Vector3 V(float r, float g, float b) => new(r, g, b);
        static Color C(float r, float g, float b) => new(r, g, b, 1);

        /// <summary>
        /// Defaults tuned for the district. The evening key at <see cref="AtmosphereDefaults.StartElevation"/>
        /// holds the exact constants of the original shader, so the default start time reproduces it.
        /// </summary>
        public static DayCycleProfile CreateDefault()
        {
            // The blue-hour key sits at the elevation the solar model itself returns for the start hour, so the
            // start samples it exactly (t = 1) instead of a hair-thin blend of its neighbours.
            SolarPath.Evaluate(SolarSettings.Zlin, AtmosphereDefaults.StartHour, out float start, out _, out _);
            var day = new SkyKey(30, V(.5f, .56f, .68f), V(1.02f, .95f, .82f), V(.55f, .62f, .74f), .4f, V(4.2f, 3.3f, 2.4f), 2.4f, C(.64f, .7f, .78f));
            var afternoon = new SkyKey(12, V(.47f, .51f, .62f), V(1.05f, .9f, .7f), V(.52f, .56f, .66f), .42f, V(3.8f, 2.9f, 2.2f), 2.2f, C(.62f, .66f, .74f));
            var golden = new SkyKey(4, V(.42f, .43f, .56f), V(1.02f, .7f, .44f), V(.5f, .44f, .46f), .46f, V(3, 2.1f, 1.6f), 1.8f, C(.62f, .56f, .58f));
            var sunset = new SkyKey(0, V(.35f, .38f, .56f), V(.82f, .5f, .33f), V(.34f, .3f, .38f), .52f, V(2, 1.5f, 1.3f), 1.4f, C(.5f, .46f, .54f));
            var afterglow = new SkyKey(-2.5f, V(.3f, .37f, .57f), V(.66f, .42f, .29f), V(.25f, .24f, .33f), .55f, V(1.4f, 1.2f, 1.1f), 1.15f, C(.42f, .42f, .52f));
            var blueHour = new SkyKey(start, V(.26f, .357f, .58f), V(.53f, .357f, .26f), V(.19f, .2f, .29f), .57f,
                V(1, 1, 1), 1, AtmosphereDefaults.LegacyBackground);
            var dusk = new SkyKey(-9, V(.2f, .27f, .46f), V(.3f, .26f, .3f), V(.13f, .145f, .22f), .6f, V(.75f, .75f, .8f), .75f, C(.24f, .26f, .36f));
            var night = new SkyKey(-14, V(.125f, .168f, .305f), V(.135f, .152f, .235f), V(.075f, .088f, .145f), .62f, V(.5f, .53f, .6f), .5f, C(.12f, .14f, .21f));

            // Dawn: the same structure with a cooler sky and a pinker first light.
            var dawnBlue = new SkyKey(start, V(.27f, .33f, .54f), V(.5f, .38f, .36f), V(.21f, .2f, .27f), .57f, V(1.05f, 1, 1), 1, C(.38f, .38f, .5f));
            var dawnGlow = new SkyKey(-2.5f, V(.31f, .36f, .55f), V(.68f, .46f, .38f), V(.27f, .25f, .33f), .55f, V(1.45f, 1.25f, 1.15f), 1.15f, C(.46f, .43f, .52f));
            var sunrise = new SkyKey(0, V(.36f, .38f, .53f), V(.88f, .56f, .4f), V(.36f, .32f, .38f), .52f, V(2.1f, 1.6f, 1.35f), 1.4f, C(.54f, .48f, .54f));
            var morningGold = new SkyKey(4, V(.42f, .44f, .56f), V(1.04f, .74f, .5f), V(.5f, .46f, .5f), .46f, V(3, 2.2f, 1.7f), 1.8f, C(.62f, .58f, .62f));

            var occupancy = new AnimationCurve(
                new Keyframe(-2, 1), new Keyframe(0, .55f), new Keyframe(1.5f, .3f), new Keyframe(5, .3f), new Keyframe(6.5f, .8f),
                new Keyframe(8, 1), new Keyframe(22, 1), new Keyframe(24, .55f), new Keyframe(25.5f, .3f));
            for (int i = 0; i < occupancy.length; i++) occupancy.SmoothTangents(i, 0);
            occupancy.preWrapMode = occupancy.postWrapMode = WrapMode.Clamp;

            return new DayCycleProfile
            {
                evening = new[] { day, afternoon, golden, sunset, afterglow, blueHour, dusk, night },
                morning = new[] { day, afternoon, morningGold, sunrise, dawnGlow, dawnBlue, dusk, night },
                occupancy = occupancy,
            };
        }
    }
}
