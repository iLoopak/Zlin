using UnityEngine;

namespace Zlin.Atmosphere.Lab
{
    /// <summary>
    /// Reference subscriber for other branches (audio, missions). It only reads; it never changes the
    /// simulation. Subscribe in OnEnable and unsubscribe in OnDisable so reloading a scene leaves exactly one
    /// subscription; the lab's reload check counts them. Polling <see cref="Atmosphere.State"/> from your own
    /// Update works just as well and needs no unsubscribe.
    /// </summary>
    [AddComponentMenu("Zlín/Atmosphere Listener (example)")]
    public sealed class AtmosphereListenerExample : MonoBehaviour
    {
        [Tooltip("Log rain starting and stopping, and every game hour")] public bool log = true;
        bool raining;
        int hour = -1;

        public float RainIntensity { get; private set; }
        public float Wetness { get; private set; }

        void OnEnable() => Atmosphere.Updated += OnAtmosphere;
        void OnDisable() => Atmosphere.Updated -= OnAtmosphere;

        void OnAtmosphere(AtmosphereState s)
        {
            RainIntensity = s.RainIntensity;
            Wetness = s.Wetness;
            if (!log || !s.IsLive) return;
            bool nowRaining = s.RainIntensity > .05f;
            if (nowRaining != raining) Debug.Log($"ATMO listener: rain {(nowRaining ? "started" : "stopped")} at {AtmosphereState.Clock(s.HourOfDay)}");
            raining = nowRaining;
            int h = (int)s.TotalHours;
            if (h != hour && s.TimeScale > 0 && s.TimeScale <= 120) Debug.Log($"ATMO listener: {s}");
            hour = h;
        }
    }
}
