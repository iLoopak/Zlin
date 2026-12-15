using System.Collections.Generic;
using UnityEngine;

namespace Zlin.Atmosphere
{
    /// <summary>
    /// Owns the 24-hour clock and the weather, and applies them to the District look every frame.
    ///
    /// Bindings are module-owned and found at runtime: the directional light in RenderSettings.sun (rotation
    /// and shadow strength), the main camera (clear colour), the café roof renderer (by name) and the global
    /// shader hooks read by District/Dusk, Pools and Cutaway. The active scene can supply a visual
    /// surface elevation for rain without giving the director control over movement or physics.
    /// Disabling the director restores the original light, camera colour and shader
    /// constants, so the game looks exactly as before.
    ///
    /// One live director per loaded scenes; extra copies switch themselves off. Everything it creates is a
    /// child object or a DontSave asset destroyed with it, so reloading a scene cannot accumulate clocks,
    /// rain fields or subscriptions.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(500)]
    [AddComponentMenu("Zlín/Atmosphere Director")]
    public sealed partial class AtmosphereDirector : MonoBehaviour
    {
        [Header("Clock")]
        [Tooltip("Hour of day at scene start. 20.095144202 (20:05:43) reproduces the original blue hour exactly.")]
        public double startHour = AtmosphereDefaults.StartHour;
        [Tooltip("Game seconds per real second. 30 = one game day in 48 minutes; 0 holds the time")]
        [Min(0)] public float timeScale = 30;
        public bool paused;

        [Header("Weather")]
        public WeatherKind startWeather = WeatherKind.Dry;
        [Tooltip("Wetness at scene start. 1 = the original puddles, just after rain")]
        [Range(0, 1)] public float startWetness = 1;
        public WeatherSettings weather = new();
        [Tooltip("Seeded automatic showers. Manual weather (developer controls or SetWeather) overrides it")]
        public WeatherSchedule schedule = new();

        [Header("Look")]
        public SolarSettings solar = SolarSettings.Zlin;
        public DayCycleProfile profile = DayCycleProfile.CreateDefault();
        public RainSettings rain = new();
        [Tooltip("Covered rooms that rain never enters")]
        public List<Shelter> shelters = new() { Shelter.Cafe() };

        public enum DeveloperControls { Off, EditorAndDevelopmentBuilds, Always }
        [Header("Developer")]
        [Tooltip("T opens the panel: pause, scrub and speed up time, switch weather")]
        public DeveloperControls developerControls = DeveloperControls.EditorAndDevelopmentBuilds;

        /// <summary>The live director, or null.</summary>
        public static AtmosphereDirector Active { get; private set; }

        double totalHours, sceneStartHours;
        WeatherState weatherState;
        WeatherKind? manualWeather;
        float rainTime;
        AtmosphereLook look;
        RainField rainField;
        bool initialised;

        Light keyLight;
        Quaternion keyOriginalRotation;
        float keyOriginalShadow;
        Camera boundCamera;
        Color cameraOriginalBackground;

        // ---------------------------------------------------------------- read-only state

        public double TotalHours => totalHours;
        public float HourOfDay => (float)ClockHour;
        /// <summary>Hour of day in double precision; the solar model is fed this, never the rounded float.</summary>
        public double ClockHour => totalHours - System.Math.Floor(totalHours / 24) * 24;
        public int Day => (int)System.Math.Floor(totalHours / 24);
        public WeatherState Weather => weatherState;
        public WeatherKind TargetWeather => weatherState.target;
        public bool WeatherIsManual => manualWeather.HasValue;
        public AtmosphereLook Look => look;
        public float RainAnimationTime { get => rainTime; set => rainTime = value; }
        public RainField Rain => rainField;
        /// <summary>Visual ground/floor height under the gameplay camera; null retains the lab's fixed datum.</summary>
        public float? RainSurfaceHeight { get; set; }
        public AtmosphereState State => new(totalHours, look.sunElevation, look.daylight, look.rain, look.wetness, look.cloud,
            weatherState.target, look.lamps, paused ? 0 : timeScale, isActiveAndEnabled && Active == this);

        // ---------------------------------------------------------------- control API

        /// <summary>Jump to an hour of the current game day. Weather and wetness are left as they are.</summary>
        public void SetTime(double hourOfDay)
        {
            totalHours = System.Math.Floor(totalHours / 24) * 24 + Mod24(hourOfDay);
            Refresh();
        }

        /// <summary>Move the clock by a signed number of hours, crossing midnight either way.</summary>
        public void Scrub(double hours)
        {
            totalHours = System.Math.Max(0, totalHours + hours);
            Refresh();
        }

        /// <summary>Request a weather state; the change eases in with the game clock unless immediate.</summary>
        public void SetWeather(WeatherKind kind, bool immediate = false)
        {
            manualWeather = kind;
            weatherState.target = kind;
            if (immediate) weatherState = WeatherState.Settled(kind, kind == WeatherKind.Rain ? 1 : weatherState.wetness);
            Refresh();
        }

        /// <summary>Hand weather back to the seeded schedule.</summary>
        public void ResumeSchedule() => manualWeather = null;

        public void SetWetness(float wetness, float minutesSinceRain = 0)
        {
            weatherState.wetness = Mathf.Clamp01(wetness);
            weatherState.minutesSinceRain = minutesSinceRain;
            Refresh();
        }

        /// <summary>
        /// Advance by real seconds: the clock by <c>seconds × timeScale</c> unless paused, the weather with the
        /// clock, the rain animation by real time. Deterministic for equal step sequences.
        /// </summary>
        public void Simulate(float seconds)
        {
            if (!initialised) Initialise();
            if (!(seconds > 0)) return;
            rainTime += seconds;
            double gameSeconds = paused ? 0 : (double)seconds * timeScale;
            if (gameSeconds <= 0) return;
            totalHours += gameSeconds / 3600;
            var target = manualWeather ?? (schedule != null && schedule.IsRaining(totalHours, sceneStartHours) ? WeatherKind.Rain : WeatherKind.Dry);
            weatherState.target = target;
            SolarPath.Evaluate(solar, ClockHour, out float elevation, out _, out _);
            float daylight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-6, 6, elevation));
            WeatherModel.Step(ref weatherState, weather, (float)(gameSeconds / 60), daylight);
        }

        // ---------------------------------------------------------------- lifecycle

        void Awake()
        {
            if (Active != null && Active != this)
            {
                Debug.LogWarning($"Atmosphere: a second director on '{name}' was switched off; '{Active.name}' stays in charge.", this);
                enabled = false;
                return;
            }
            AtmosphereArguments.ApplyTo(this);
            ConfigureWeatherSky();
            Initialise();
        }

        void Initialise()
        {
            if (initialised) return;
            initialised = true;
            totalHours = Mod24(startHour);
            sceneStartHours = totalHours;
            weatherState = WeatherState.Settled(startWeather, startWetness);
            if (startWeather == WeatherKind.Rain) manualWeather = WeatherKind.Rain;
        }

        void OnEnable()
        {
            if (Active != null && Active != this)
            {
                Debug.LogWarning($"Atmosphere: '{name}' not enabled, '{Active.name}' is already in charge.", this);
                enabled = false;
                return;
            }
            Active = this;
            if (!initialised) Initialise();
        }

        void OnDisable()
        {
            if (Active != this) return;
            Release();
            Active = null;
        }

        void OnDestroy()
        {
            if (Active == this) { Release(); Active = null; }
            DisposeWeatherSky();
        }

        void Release()
        {
            if (keyLight != null) { keyLight.transform.rotation = keyOriginalRotation; keyLight.shadowStrength = keyOriginalShadow; }
            if (boundCamera != null) boundCamera.backgroundColor = cameraOriginalBackground;
            keyLight = null;
            boundCamera = null;
            if (rainField != null && rainField.Renderer != null) rainField.Renderer.enabled = false;
            WithdrawWeatherSky();
            AtmosphereShader.Clear();
            Atmosphere.Withdraw();
        }

        void Update() => UpdateDeveloperControls();

        void LateUpdate()
        {
            if (Active != this) return;
            Simulate(Time.deltaTime);
            Refresh();
            DrawWeatherSky();
        }

        /// <summary>Evaluate and apply the look for the current clock and weather.</summary>
        public void Refresh()
        {
            if (!initialised) Initialise();
            look = AtmosphereLook.Evaluate(solar, profile, ClockHour, weatherState, rain);
            if (Active != this || !isActiveAndEnabled) return;
            if (StudioLightingActive())
            {
                // Catalogue and cast checks light their models with a neutral studio rig; stay out of the way.
                Release();
                return;
            }
            Bind();
            if (keyLight != null)
            {
                keyLight.transform.rotation = look.keyRotation;
                keyLight.shadowStrength = look.shadowStrength;
            }
            if (boundCamera != null) boundCamera.backgroundColor = look.background;
            AtmosphereShader.Push(look, rainTime, shelters, boundCamera);
            if (rainField == null && look.rain > 0) rainField = RainField.Create(transform);
            if (rainField != null) rainField.Apply(boundCamera, look, rain, rainTime, RainSurfaceHeight);
            Atmosphere.Publish(State);
        }

        static readonly int StudioId = Shader.PropertyToID("_Studio");
        static bool StudioLightingActive() => Shader.GetGlobalFloat(StudioId) > 0;

        void Bind()
        {
            var sun = RenderSettings.sun;
            if (keyLight != sun)
            {
                if (keyLight != null) { keyLight.transform.rotation = keyOriginalRotation; keyLight.shadowStrength = keyOriginalShadow; }
                keyLight = sun;
                if (keyLight != null) { keyOriginalRotation = keyLight.transform.rotation; keyOriginalShadow = keyLight.shadowStrength; }
            }
            var cam = Camera.main;
            if (boundCamera != cam)
            {
                if (boundCamera != null) boundCamera.backgroundColor = cameraOriginalBackground;
                boundCamera = cam;
                if (boundCamera != null) cameraOriginalBackground = boundCamera.backgroundColor;
            }
        }

        static double Mod24(double h) => h - System.Math.Floor(h / 24) * 24;

        // Domain reload may be disabled in the editor; never carry a destroyed director into the next session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetActive() => Active = null;
    }
}
