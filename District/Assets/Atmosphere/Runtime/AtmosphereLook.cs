using UnityEngine;

namespace Zlin.Atmosphere
{
    /// <summary>
    /// Everything the director applies in one frame. A pure function of the hour, the weather state and the
    /// profile, so tests can check continuity and the blue-hour match without a scene.
    /// </summary>
    public struct AtmosphereLook
    {
        public float sunElevation, sunAzimuth, hourAngle, daylight;
        public Quaternion keyRotation;
        public float shadowStrength;
        public Vector3 ambient, key, haze, skyTint;
        public float hazeAmount, hazeStart, skyScale;
        public float cityColour;
        public Color background;
        public float lamps, windows, vehicles, entrances;
        public float rain, wetness, cloud;
        public Vector3 rainColor;
        public float rainOpacity;

        public const float LegacyHazeStart = 41;

        static float Luminance(Vector3 c) => .2126f * c.x + .7152f * c.y + .0722f * c.z;

        public static AtmosphereLook Evaluate(in SolarSettings solar, DayCycleProfile profile, double hourOfDay, in WeatherState weather, RainSettings rainSettings)
        {
            var l = new AtmosphereLook();
            SolarPath.Evaluate(solar, hourOfDay, out l.sunElevation, out l.sunAzimuth, out l.hourAngle);
            l.keyRotation = SolarPath.KeyRotation(solar, l.sunElevation, l.sunAzimuth, profile.keyMinimumElevation);
            l.daylight = Smooth(-6, 6, l.sunElevation);

            var sky = profile.Sample(l.sunElevation, l.hourAngle < 0);
            float c = weather.Cloud, r = weather.Rain;
            l.cloud = c;
            l.rain = r;
            l.wetness = weather.wetness;
            l.hazeStart = LegacyHazeStart - 15 * r;

            if (profile.vibrantCity)
            {
                // Add sky fill to vertical faces in shade; keep the sun warmer than the
                // fill. At dawn allow a little peach light back into the café street,
                // without shifting the story clock or turning off the lamps.
                float rise = Smooth(-10, -3, l.sunElevation);
                float sun = Smooth(-3, 17, l.sunElevation);
                float clear = 1 - c;
                sky.ambient += rise * Vector3.Lerp(new Vector3(.155f, .156f, .105f),
                    new Vector3(.17f, .24f, .29f), sun) * (.66f + .34f * clear);
                sky.key += rise * Vector3.Lerp(new Vector3(.19f, .135f, .073f),
                    new Vector3(.29f, .19f, .084f), sun);
                sky.background = Color.Lerp(sky.background,
                    Color.Lerp(new Color(.83f, .61f, .54f, 1), new Color(.36f, .73f, .965f, 1), sun),
                    rise * (.35f + .65f * clear));
                sky.haze = Vector3.Lerp(sky.haze, new Vector3(.52f, .72f, .93f), sun * clear);
                // Open the middle distance only in clear daylight. Keep the 104 m
                // shoulder of the fog curve, far clip and the weather falloff.
                float visibility = Smooth(6, 22, l.sunElevation) * clear * (1 - r);
                l.hazeStart += 10 * visibility;
                sky.hazeAmount *= 1 - .27f * sun * clear - .07f * visibility;
                // Reflected sky reads a little cooler than sunlit stone. Leave
                // highlights on paint/glass alone: they already receive a specular pass.
                sky.skyTint = Vector3.Lerp(sky.skyTint, new Vector3(3.2f, 3.65f, 3.94f), sun * clear);
                l.cityColour = rise * (.54f + .46f * sun) * (.5f + .5f * clear);
            }

            // Overcast: the key light hides behind cloud, the sky goes grey, the haze closes in.
            // Every term below is exactly the clear-sky value when c = r = 0.
            l.key = sky.key * (1 - .72f * c);
            var grey = Luminance(sky.ambient) * new Vector3(.95f, .98f, 1.06f) * .9f;
            l.ambient = Vector3.Lerp(sky.ambient, grey, .65f * c) + c * (1 - l.daylight) * new Vector3(.03f, .024f, .018f);
            var hazeGrey = Luminance(sky.haze) * new Vector3(1, 1.02f, 1.08f) * 1.05f;
            l.haze = Vector3.Lerp(sky.haze, hazeGrey, .6f * c);
            l.hazeAmount = Mathf.Min(.82f, sky.hazeAmount + .12f * c);
            l.skyTint = Vector3.Lerp(sky.skyTint, Luminance(sky.skyTint) * new Vector3(1, 1, 1.05f), .5f * c);
            l.skyScale = sky.skyScale * (1 - .2f * c);
            float bgGrey = sky.background.grayscale * .9f;
            l.background = Color.Lerp(sky.background, new Color(bgGrey, bgGrey, bgGrey * 1.04f, 1), .6f * c);
            l.shadowStrength = AtmosphereDefaults.LegacyShadowStrength * (1 - .6f * c);

            l.lamps = DayCycleProfile.Ramp(profile.lampsOn, l.sunElevation);
            l.windows = Mathf.Max(DayCycleProfile.Ramp(profile.windowsOn, l.sunElevation) * profile.Occupancy((float)hourOfDay), .35f * c * l.daylight);
            l.vehicles = Mathf.Max(DayCycleProfile.Ramp(profile.vehiclesOn, l.sunElevation), .85f * r);
            l.entrances = 1 - .7f * (1 - l.lamps);

            // Streaks pick up the sky light, plus warm city light after dark.
            l.rainColor = l.ambient * .8f + l.key * .15f + new Vector3(.12f, .08f, .045f) * (l.lamps * (1 - l.daylight));
            l.rainOpacity = (rainSettings?.opacity ?? .22f) * Mathf.Lerp(1.15f, .85f, l.daylight);
            return l;
        }

        static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3 - 2 * t);
        }
    }
}
