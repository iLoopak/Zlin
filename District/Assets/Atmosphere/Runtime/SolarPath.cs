using System;
using UnityEngine;

namespace Zlin.Atmosphere
{
    /// <summary>Constants that tie the module to the original look.</summary>
    public static class AtmosphereDefaults
    {
        /// <summary>
        /// 20:05:43 on 31 August. At this moment the sun, 5.25° below the horizon (blue hour), stands at
        /// geographic azimuth 290.199°, which is exactly the bearing of the original "Evening sun" key light
        /// (Euler 38°, 132°) once the map's north offset of 21.801° is applied. The day cycle therefore starts
        /// on the original look and moves away from it continuously.
        /// </summary>
        public const double StartHour = 20.095144202;
        public const float StartElevation = -5.252854f;
        /// <summary>Original key light: elevation 38°, travelling towards yaw 132°.</summary>
        public static readonly Quaternion LegacyKeyRotation = Quaternion.Euler(38, 132, 0);
        public const float LegacyShadowStrength = .91f;
        /// <summary>Original camera clear colour, District Ink(0x59607c).</summary>
        public static readonly Color LegacyBackground = new Color32(0x59, 0x60, 0x7c, 255);
    }

    /// <summary>Where on Earth and on which day the district sits. One fixed day keeps the cycle periodic.</summary>
    [Serializable]
    public struct SolarSettings
    {
        [Tooltip("Degrees north")] public float latitude;
        [Tooltip("Degrees east")] public float longitude;
        [Tooltip("Local clock offset from UTC in hours (CEST = 2)")] public float utcOffsetHours;
        [Tooltip("Day of year used every game day, so midnight joins seamlessly")] [Range(1, 365)] public int dayOfYear;
        [Tooltip("Geographic north measured clockwise from Unity +Z (Data/Survey/README.md)")] public float northYawDegrees;

        /// <summary>Building 21, Zlín, 31 August, local summer time.</summary>
        public static SolarSettings Zlin => new()
        {
            latitude = 49.2225f, longitude = 17.658f, utcOffsetHours = 2, dayOfYear = 243, northYawDegrees = 21.801f,
        };
    }

    /// <summary>
    /// NOAA low-precision solar position for a fixed calendar day. Pure function of the hour, so the same
    /// hour always gives the same sun and 24:00 equals 00:00 exactly.
    /// </summary>
    public static class SolarPath
    {
        /// <param name="elevation">Degrees above the horizon.</param>
        /// <param name="azimuth">Geographic degrees clockwise from north.</param>
        /// <param name="hourAngle">Degrees, negative before solar noon (morning), positive after.</param>
        public static void Evaluate(in SolarSettings s, double hourOfDay, out float elevation, out float azimuth, out float hourAngle)
        {
            double g = 2 * Math.PI / 365 * (s.dayOfYear - 1);
            double equation = 229.18 * (.000075 + .001868 * Math.Cos(g) - .032077 * Math.Sin(g)
                - .014615 * Math.Cos(2 * g) - .040849 * Math.Sin(2 * g));
            double declination = .006918 - .399912 * Math.Cos(g) + .070257 * Math.Sin(g) - .006758 * Math.Cos(2 * g)
                + .000907 * Math.Sin(2 * g) - .002697 * Math.Cos(3 * g) + .00148 * Math.Sin(3 * g);
            double solarMinutes = hourOfDay * 60 + equation + 4 * s.longitude - 60 * s.utcOffsetHours;
            double ha = solarMinutes / 4 - 180;
            ha -= 360 * Math.Floor((ha + 180) / 360);   // keep in [-180, 180)
            double h = ha * Math.PI / 180, phi = s.latitude * Math.PI / 180;
            double sinElevation = Math.Sin(phi) * Math.Sin(declination) + Math.Cos(phi) * Math.Cos(declination) * Math.Cos(h);
            elevation = (float)(Math.Asin(sinElevation) * 180 / Math.PI);
            double az = Math.Atan2(Math.Sin(h), Math.Cos(h) * Math.Sin(phi) - Math.Tan(declination) * Math.Cos(phi)) * 180 / Math.PI + 180;
            azimuth = (float)(az - 360 * Math.Floor(az / 360));
            hourAngle = (float)ha;
        }

        /// <summary>
        /// Rotation of the directional key light. It follows the sun's bearing all day and night (the bearing
        /// is continuous), and its elevation never drops below <paramref name="minimumElevation"/> so shadows
        /// stay short enough to read from the top-down camera. Above minimum + 8° it follows the true sun.
        /// </summary>
        public static Quaternion KeyRotation(in SolarSettings s, float sunElevation, float sunAzimuth, float minimumElevation)
        {
            float x = sunElevation - (minimumElevation - 8);
            float elevation = x <= 0 ? minimumElevation : x >= 16 ? sunElevation : minimumElevation + x * x / 32;
            float worldAzimuth = sunAzimuth + s.northYawDegrees;
            return Quaternion.Euler(elevation, worldAzimuth - 180, 0);
        }
    }
}
