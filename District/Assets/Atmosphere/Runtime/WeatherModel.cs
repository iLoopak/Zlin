using System;
using System.Collections.Generic;
using UnityEngine;

namespace Zlin.Atmosphere
{
    /// <summary>Durations in game minutes. Weather advances with the game clock, so accelerating time accelerates it.</summary>
    [Serializable]
    public class WeatherSettings
    {
        [Tooltip("Clouds build up before rain starts")] public float cloudInMinutes = 10;
        [Tooltip("Rain eases in once clouds are half built")] public float rainInMinutes = 8;
        [Tooltip("Rain eases out after the weather turns dry")] public float rainOutMinutes = 6;
        [Tooltip("Clouds clear once the rain is mostly gone")] public float cloudOutMinutes = 25;
        [Tooltip("Full rain soaks dry ground to puddles in this time")] public float wetUpMinutes = 14;
        [Tooltip("Surfaces stay fully wet this long after the rain stops")] public float dryDelayMinutes = 20;
        [Tooltip("Drying time from puddles to dry at night or under cloud")] public float dryMinutesNight = 160;
        [Tooltip("Drying time from puddles to dry in full sun")] public float dryMinutesSun = 70;
    }

    /// <summary>Weather state. Ramps are linear progress; the public intensities are eased from them.</summary>
    [Serializable]
    public struct WeatherState
    {
        public WeatherKind target;
        [Range(0, 1)] public float cloudRamp;
        [Range(0, 1)] public float rainRamp;
        [Range(0, 1)] public float wetness;
        public float minutesSinceRain;

        public float Cloud => Ease(cloudRamp);
        public float Rain => Ease(rainRamp);
        static float Ease(float t) => t * t * (3 - 2 * t);

        public static WeatherState Settled(WeatherKind kind, float wetness) => new()
        {
            target = kind,
            cloudRamp = kind == WeatherKind.Rain ? 1 : 0,
            rainRamp = kind == WeatherKind.Rain ? 1 : 0,
            wetness = kind == WeatherKind.Rain ? 1 : Mathf.Clamp01(wetness),
            minutesSinceRain = 0,
        };

        public override string ToString() => $"{target} cloud {Cloud:F3} rain {Rain:F3} wet {wetness:F3} dry-timer {minutesSinceRain:F1} min";
    }

    /// <summary>Deterministic weather integration. Identical inputs and step sizes give identical states.</summary>
    public static class WeatherModel
    {
        const float MaxStepMinutes = .5f;

        /// <param name="daylight">0 night … 1 day; sun speeds drying.</param>
        public static void Step(ref WeatherState s, WeatherSettings w, float minutes, float daylight)
        {
            if (!(minutes > 0)) return;
            minutes = Mathf.Min(minutes, 48 * 60);   // two game days at most per call
            while (minutes > 0)
            {
                float m = Mathf.Min(minutes, MaxStepMinutes);
                StepOnce(ref s, w, m, daylight);
                minutes -= m;
            }
        }

        static void StepOnce(ref WeatherState s, WeatherSettings w, float m, float daylight)
        {
            bool wantRain = s.target == WeatherKind.Rain;
            float cloudGoal = wantRain || s.rainRamp > .3f ? 1 : 0;
            s.cloudRamp = Mathf.MoveTowards(s.cloudRamp, cloudGoal, m / Mathf.Max(.01f, cloudGoal > s.cloudRamp ? w.cloudInMinutes : w.cloudOutMinutes));
            float rainGoal = wantRain && s.cloudRamp >= .5f ? 1 : 0;
            s.rainRamp = Mathf.MoveTowards(s.rainRamp, rainGoal, m / Mathf.Max(.01f, rainGoal > s.rainRamp ? w.rainInMinutes : w.rainOutMinutes));

            float rain = s.Rain;
            if (rain > .02f)
            {
                s.wetness = Mathf.Min(1, s.wetness + rain * m / Mathf.Max(.01f, w.wetUpMinutes));
                s.minutesSinceRain = 0;
            }
            else
            {
                s.minutesSinceRain += m;
                if (s.minutesSinceRain > w.dryDelayMinutes)
                {
                    float sun = Mathf.Clamp01(daylight) * (1 - s.Cloud);
                    s.wetness = Mathf.Max(0, s.wetness - m / Mathf.Max(.01f, Mathf.Lerp(w.dryMinutesNight, w.dryMinutesSun, sun)));
                }
            }
        }
    }

    /// <summary>
    /// Optional automatic showers from a seed, without any live weather source. Each game day gets its own
    /// showers from a hash of (seed, day), so a given time always has the same weather.
    /// </summary>
    [Serializable]
    public class WeatherSchedule
    {
        public bool enabled = true;
        public int seed = 2106;
        [Tooltip("Showers per day: chance of a first and of a second one")] public Vector2 showerChance = new(.75f, .35f);
        [Tooltip("Shower length range in game minutes")] public Vector2 durationMinutes = new(25, 75);
        [Tooltip("No automatic shower this many game minutes after the scene starts, so the opening look holds")]
        public float quietMinutesAtStart = 90;

        public readonly struct Shower
        {
            public readonly double start, end;   // total game hours
            public Shower(double start, double end) { this.start = start; this.end = end; }
        }

        public void ShowersOn(int day, List<Shower> into)
        {
            into.Clear();
            ulong state = Mix((ulong)(uint)seed * 0x9E3779B97F4A7C15UL ^ (ulong)(day + 1) * 0xBF58476D1CE4E5B9UL);
            for (int i = 0; i < 2; i++)
            {
                double chance = Next(ref state), at = Next(ref state), length = Next(ref state);
                if (chance >= (i == 0 ? showerChance.x : showerChance.y)) continue;
                double start = day * 24.0 + 5 + at * 18.5;   // between 05:00 and 23:30
                double minutes = durationMinutes.x + (durationMinutes.y - durationMinutes.x) * length;
                into.Add(new Shower(start, start + minutes / 60));
            }
        }

        readonly List<Shower> scratch = new();

        public bool IsRaining(double totalHours, double sceneStartHours)
        {
            if (!enabled || totalHours < sceneStartHours + quietMinutesAtStart / 60) return false;
            int day = (int)Math.Floor(totalHours / 24);
            for (int d = day - 1; d <= day; d++)
            {
                ShowersOn(d, scratch);
                foreach (var shower in scratch)
                    if (totalHours >= shower.start && totalHours < shower.end) return true;
            }
            return false;
        }

        static ulong Mix(ulong z)
        {
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        static double Next(ref ulong state)
        {
            state += 0x9E3779B97F4A7C15UL;
            return (Mix(state) >> 11) * (1.0 / (1UL << 53));
        }
    }
}
