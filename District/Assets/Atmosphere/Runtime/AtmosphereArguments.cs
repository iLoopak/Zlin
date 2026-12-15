using System;
using System.Globalization;
using UnityEngine;

namespace Zlin.Atmosphere
{
    /// <summary>
    /// Command-line switches for checks and captures, read once when a director wakes up:
    /// <c>-legacyCityLight</c> legacy city palette, <c>-atmoOff</c> original look, <c>-atmoTime 23:30</c>, <c>-atmoSpeed 0</c>, <c>-atmoPause</c>,
    /// <c>-atmoWeather rain|dry</c> (settled at once), <c>-atmoWet 0.4</c>, <c>-atmoSchedule off</c>, <c>-atmoDev</c>.
    /// </summary>
    public static class AtmosphereArguments
    {
        public static string Value(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return i + 1 < args.Length && !args[i + 1].StartsWith("-", StringComparison.Ordinal) ? args[i + 1] : "";
            return null;
        }

        public static bool Has(string name) => Value(name) != null;

        public static bool TryHour(string text, out double hour)
        {
            hour = 0;
            if (string.IsNullOrEmpty(text)) return false;
            int colon = text.IndexOf(':');
            if (colon > 0 && int.TryParse(text[..colon], NumberStyles.Integer, CultureInfo.InvariantCulture, out int h)
                && double.TryParse(text[(colon + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out double m))
            {
                hour = h + m / 60;
                return true;
            }
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out hour);
        }

        static bool TryFloat(string text, out float value) =>
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        internal static void ApplyTo(AtmosphereDirector d)
        {
            // The default city daylight starts in the afternoon. An explicit time, a loaded save
            // and mission-controlled dawn/dusk still win. Never force weather or road grip.
            if (!Has("-legacyCityLight") && !Has("-atmoOff"))
            {
                d.profile.vibrantCity = true;
                d.startHour = 14.5;
                Debug.Log("ATMOSPHERE vibrant city (default)");
            }
            if (Has("-atmoDev")) d.developerControls = AtmosphereDirector.DeveloperControls.Always;
            if (TryHour(Value("-atmoTime"), out double hour)) d.startHour = hour;
            if (TryFloat(Value("-atmoSpeed"), out float speed)) d.timeScale = Mathf.Max(0, speed);
            if (Has("-atmoPause")) d.paused = true;
            if (TryFloat(Value("-atmoWet"), out float wet)) d.startWetness = Mathf.Clamp01(wet);
            var weather = Value("-atmoWeather");
            if (!string.IsNullOrEmpty(weather))
            {
                d.startWeather = weather.Equals("rain", StringComparison.OrdinalIgnoreCase) ? WeatherKind.Rain : WeatherKind.Dry;
                d.schedule.enabled = false;
            }
            var schedule = Value("-atmoSchedule");
            if (schedule != null) d.schedule.enabled = !schedule.Equals("off", StringComparison.OrdinalIgnoreCase);
            if (Has("-atmoOff"))
            {
                d.enabled = false;
                Debug.Log("ATMOSPHERE off (-atmoOff): original look");
            }
        }
    }
}
