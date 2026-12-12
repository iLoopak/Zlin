using System;
using UnityEngine;

namespace Zlin.Atmosphere
{
    public enum WeatherKind { Dry = 0, Rain = 1 }

    /// <summary>
    /// Snapshot of time of day and weather, published once per frame by <see cref="AtmosphereDirector"/>.
    /// Plain values only: safe to copy, compare and log.
    /// </summary>
    public readonly struct AtmosphereState
    {
        /// <summary>Game hours since 00:00 of day 0. Never wraps, so it is monotonic while the clock runs.</summary>
        public readonly double TotalHours;
        /// <summary>Hour of day, 0 ≤ h &lt; 24.</summary>
        public readonly float HourOfDay;
        public readonly int Day;
        /// <summary>Sun elevation in degrees; negative below the horizon.</summary>
        public readonly float SunElevation;
        /// <summary>0 at night, 1 in full daylight; smooth through dawn and dusk.</summary>
        public readonly float Daylight;
        /// <summary>Falling rain, 0 dry … 1 full rain. Already eased; drive volumes from it directly.</summary>
        public readonly float RainIntensity;
        /// <summary>Shared surface wetness, 0 dry … 1 puddles. Lags the rain and dries slowly afterwards.</summary>
        public readonly float Wetness;
        /// <summary>Cloud cover, 0 clear … 1 overcast. Leads the rain on the way in, trails it on the way out.</summary>
        public readonly float Cloud;
        /// <summary>The weather being moved towards (the requested state, not the current blend).</summary>
        public readonly WeatherKind Weather;
        /// <summary>Street lamp level, 0 off … 1 on.</summary>
        public readonly float StreetLights;
        /// <summary>Game seconds per real second; 0 while paused.</summary>
        public readonly float TimeScale;
        /// <summary>False when no director is running; values then describe the original blue-hour look.</summary>
        public readonly bool IsLive;

        public AtmosphereState(double totalHours, float sunElevation, float daylight, float rainIntensity, float wetness,
            float cloud, WeatherKind weather, float streetLights, float timeScale, bool isLive)
        {
            TotalHours = totalHours;
            Day = (int)Math.Floor(totalHours / 24);
            HourOfDay = (float)(totalHours - Day * 24.0);
            SunElevation = sunElevation;
            Daylight = daylight;
            RainIntensity = rainIntensity;
            Wetness = wetness;
            Cloud = cloud;
            Weather = weather;
            StreetLights = streetLights;
            TimeScale = timeScale;
            IsLive = isLive;
        }

        /// <summary>The look the game had before this module: blue hour just after rain, lamps on, wet streets.</summary>
        public static AtmosphereState Legacy => new(AtmosphereDefaults.StartHour, AtmosphereDefaults.StartElevation, 0,
            0, 1, 0, WeatherKind.Dry, 1, 0, false);

        public override string ToString() =>
            $"day {Day} {Clock(HourOfDay)} sun {SunElevation:F1}° daylight {Daylight:F2} rain {RainIntensity:F2} wet {Wetness:F2} cloud {Cloud:F2} lamps {StreetLights:F2}";

        public static string Clock(float hour)
        {
            int minutes = (int)Math.Floor(hour * 60 + .0001) % 1440;
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }
    }

    /// <summary>
    /// Read-only access for other systems (audio, missions, UI). Nothing here changes the simulation.
    /// Poll <see cref="State"/> from Update, or subscribe to <see cref="Updated"/> in OnEnable and
    /// unsubscribe in OnDisable. Without a director <see cref="State"/> returns <see cref="AtmosphereState.Legacy"/>.
    /// </summary>
    public static class Atmosphere
    {
        public static AtmosphereState State { get; private set; } = AtmosphereState.Legacy;

        /// <summary>True while an <see cref="AtmosphereDirector"/> is driving the look.</summary>
        public static bool IsLive => State.IsLive;

        /// <summary>Raised once per frame after the director has applied the new state, before rendering.</summary>
        public static event Action<AtmosphereState> Updated;

        /// <summary>Number of current subscribers; used by the lab to check nothing accumulates across reloads.</summary>
        public static int SubscriberCount => Updated?.GetInvocationList().Length ?? 0;

        internal static void Publish(in AtmosphereState state)
        {
            State = state;
            Updated?.Invoke(state);
        }

        internal static void Withdraw()
        {
            State = AtmosphereState.Legacy;
            Updated?.Invoke(State);
        }

        // Domain reload may be disabled in the editor; start every play session clean.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            State = AtmosphereState.Legacy;
            Updated = null;
        }
    }
}
