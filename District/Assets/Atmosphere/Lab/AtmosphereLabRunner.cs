using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Zlin.Atmosphere.Lab
{
    /// <summary>
    /// Automated checks and captures for the atmosphere module, run in the lab scene of a player build.
    /// Inactive unless started with <c>-atmoLab &lt;folder&gt;</c>. <c>-atmoSuite shots,day,rain,perf,reload</c>
    /// picks suites (default: all). The game itself only ever receives no input: the player stands at spawn.
    /// Walking, driving and the café are covered by District's own <c>-streetTest</c> route in the same scene.
    /// </summary>
    [DefaultExecutionOrder(400)]
    public sealed class AtmosphereLabRunner : MonoBehaviour
    {
        struct Pose
        {
            public Vector3 position;
            public Quaternion rotation;
            public float fov;

            // Same framing as the walking camera: 52° down, bearing 13°, 40 m boom, 38° field of view.
            public static Pose Over(Vector3 focus, float tilt = 52, float bearing = 13, float boom = 40, float fov = 38)
            {
                var rotation = Quaternion.Euler(tilt, bearing, 0);
                return new Pose { position = focus - rotation * Vector3.forward * boom, rotation = rotation, fov = fov };
            }
        }

        static readonly (string name, Pose? pose)[] Views =
        {
            ("plaza", null),                                         // the game camera at spawn, café and car park
            ("junction", Pose.Over(new Vector3(123, 1.2f, 1.5f), tilt: 61, bearing: 5, boom: 56)),   // Březnická, driving framing: signals, crossings, trolleybus wires
        };

        static AtmosphereLabRunner instance;
        static readonly int LiftId = Shader.PropertyToID("_Lift");
        string folder;
        Pose? pose;
        readonly StringBuilder report = new();

        void Awake()
        {
            folder = AtmosphereArguments.Value("-atmoLab");
            if (string.IsNullOrEmpty(folder)) { enabled = false; return; }
            if (instance != null && instance != this) { Destroy(gameObject); return; }   // survived a reload
            instance = this;
            DontDestroyOnLoad(gameObject);
            Directory.CreateDirectory(folder);
            StartCoroutine(Run());
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (pose is not { } p || cam == null) return;
            cam.transform.SetPositionAndRotation(p.position, p.rotation);
            cam.fieldOfView = p.fov;
            Shader.SetGlobalFloat(LiftId, 0);
        }

        // ------------------------------------------------------------------ helpers

        void Log(string line)
        {
            Debug.Log("ATMO " + line);
            report.AppendLine(line);
        }

        static string F(double v, string format = "F3") => v.ToString(format, CultureInfo.InvariantCulture);

        static IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        static IEnumerator WaitForCity()
        {
            while (Camera.main == null || RenderSettings.sun == null || AtmosphereDirector.Active == null && FindDirector() == null)
                yield return null;
            yield return Frames(10);
        }

        static AtmosphereDirector FindDirector() =>
            AtmosphereDirector.Active != null ? AtmosphereDirector.Active
                : FindFirstObjectByType<AtmosphereDirector>(FindObjectsInactive.Include);

        static AtmosphereDirector Director => FindDirector();

        /// <summary>Set time and weather at once, with the world frozen, and render.</summary>
        static void Set(double hour, WeatherKind weather, float wetness, float rainTime = 3.7f)
        {
            var d = Director;
            d.enabled = true;
            d.paused = false;
            d.SetTime(hour);
            d.SetWeather(weather, true);
            d.SetWetness(wetness, weather == WeatherKind.Rain ? 0 : 60);
            d.RainAnimationTime = rainTime;
            d.Refresh();
        }

        Texture2D grab;

        IEnumerator Capture(string path, Action<float> luminance = null, int jpegQuality = 0)
        {
            yield return new WaitForEndOfFrame();
            if (grab != null) Destroy(grab);
            grab = ScreenCapture.CaptureScreenshotAsTexture();
            if (luminance != null) luminance(MeanLuminance(grab));
            if (path != null)
            {
                var bytes = jpegQuality > 0 ? grab.EncodeToJPG(jpegQuality) : grab.EncodeToPNG();
                File.WriteAllBytes(path, bytes);
            }
        }

        /// <summary>Mean Rec.709 luma of the frame (sRGB values, 0–1) on a 4 px grid.</summary>
        static float MeanLuminance(Texture2D t)
        {
            var px = t.GetPixels32();
            double sum = 0;
            int n = 0, w = t.width;
            for (int y = 0; y < t.height; y += 4)
            for (int x = 0; x < w; x += 4)
            {
                var c = px[y * w + x];
                sum += .2126 * c.r + .7152 * c.g + .0722 * c.b;
                n++;
            }
            return (float)(sum / n / 255);
        }

        // ------------------------------------------------------------------ main

        IEnumerator Run()
        {
            var suites = (AtmosphereArguments.Value("-atmoSuite") ?? "shots,day,rain,perf,reload")
                .Split(',').Select(s => s.Trim().ToLowerInvariant()).ToHashSet();
            yield return WaitForCity();
            // Let District's opening control hints time out (7 s of simulation) before freezing the world.
            yield return new WaitForSecondsRealtime(8.2f);
            Log($"lab {Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} unity {Application.unityVersion}");
            var d = Director;
            if (d != null) d.schedule.enabled = false;

            if (suites.Contains("shots")) yield return Shots();
            if (suites.Contains("day")) yield return DayCycle();
            if (suites.Contains("rain")) yield return RainSequence();
            if (suites.Contains("perf")) yield return Performance();
            if (suites.Contains("reload")) yield return Reloads();

            Time.timeScale = 1;
            Time.captureFramerate = 0;
            File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString());
            Log("LAB DONE");
            yield return Frames(2);
            Application.Quit();
        }

        // ------------------------------------------------------------------ matched shots

        IEnumerator Shots()
        {
            var dir = Path.Combine(folder, "shots");
            Directory.CreateDirectory(dir);
            Time.timeScale = 0;   // freeze traffic and people: every shot of a view shows the same moment
            var presets = new (string name, double hour, WeatherKind weather, float wet)[]
            {
                ("1-day", 13, WeatherKind.Dry, 0),
                ("2-dusk", AtmosphereDefaults.StartHour, WeatherKind.Dry, 1),
                ("3-night-rain", 23.5, WeatherKind.Rain, 1),
                ("4-dawn", 6.1, WeatherKind.Dry, .55f),
                ("5-day-rain", 13, WeatherKind.Rain, 1),
                ("6-night-dry", 23.5, WeatherKind.Dry, 0),
            };
            foreach (var view in Views)
            {
                pose = view.pose;
                Director.enabled = false;   // original look, for comparison
                yield return Frames(3);
                yield return Capture(Path.Combine(dir, $"{view.name}-0-original.png"));
                foreach (var p in presets)
                {
                    Set(p.hour, p.weather, p.wet);
                    yield return Frames(3);
                    yield return Capture(Path.Combine(dir, $"{view.name}-{p.name}.png"));
                    Log($"shot {view.name}-{p.name}: {Director.State}");
                }
            }
            pose = null;
            Time.timeScale = 1;
        }

        // ------------------------------------------------------------------ full day across midnight

        IEnumerator DayCycle()
        {
            var dir = Path.Combine(folder, "day");
            Directory.CreateDirectory(dir);
            pose = Views[1].pose;
            var d = Director;
            d.enabled = true;
            Set(18, WeatherKind.Dry, 0);
            d.timeScale = 3600;          // one game hour per second of capture
            Time.timeScale = 1;
            Time.captureFramerate = 30;  // fixed 1/30 s steps: deterministic, independent of render speed
            var csv = new StringBuilder("frame,total_hours,hour,sun_elevation,daylight,lamps,windows,vehicles,ambient_luma,key_luma,frame_luma\n");
            float previous = -1, worstStep = 0;
            double worstAt = 0;
            int lastHour = -1;
            yield return Frames(1);
            for (int frame = 0; frame <= 720; frame++)   // 2 game minutes per frame, 24 h
            {
                float luma = 0;
                yield return Capture(frame % 2 == 0 ? Path.Combine(dir, $"{frame / 2:0000}.jpg") : null, v => luma = v, 88);
                var look = d.Look;
                float ambient = .2126f * look.ambient.x + .7152f * look.ambient.y + .0722f * look.ambient.z;
                float key = .2126f * look.key.x + .7152f * look.key.y + .0722f * look.key.z;
                csv.AppendLine(string.Join(",", frame, F(d.TotalHours, "F4"), F(d.HourOfDay, "F4"), F(look.sunElevation), F(look.daylight),
                    F(look.lamps), F(look.windows), F(look.vehicles), F(ambient, "F4"), F(key, "F4"), F(luma, "F4")));
                if (previous >= 0 && Mathf.Abs(luma - previous) > worstStep) { worstStep = Mathf.Abs(luma - previous); worstAt = d.TotalHours; }
                previous = luma;
                int hour = (int)Math.Floor(d.TotalHours);
                if (hour != lastHour) { lastHour = hour; Log($"day {d.State}"); }
            }
            Time.captureFramerate = 0;
            d.timeScale = 30;
            File.WriteAllText(Path.Combine(dir, "day.csv"), csv.ToString());
            Log($"DAY covered {F(18)} h → {F(d.TotalHours, "F2")} h (day {d.Day}); largest frame-to-frame luma step {F(worstStep, "F4")} at {F(worstAt, "F2")} h");
            pose = null;
        }

        // ------------------------------------------------------------------ dry → rain → dry

        IEnumerator RainSequence()
        {
            var dir = Path.Combine(folder, "rain");
            Directory.CreateDirectory(dir);
            pose = Views[1].pose;
            var d = Director;
            d.enabled = true;
            Set(21.5, WeatherKind.Dry, 0);
            d.SetWetness(0, 600);
            d.timeScale = 300;           // 10 game seconds per captured frame
            Time.timeScale = 1;
            Time.captureFramerate = 30;
            var csv = new StringBuilder("frame,minutes,hour,target,cloud,rain,wetness,minutes_since_rain,frame_luma\n");
            double start = d.TotalHours;
            bool requestedRain = false, requestedDry = false;
            // Rain requested at 2 min: clouds build for 10 min, rain eases in from minute 7 and is full by 15.
            // Dry requested at 40 min: rain eases out by 46, surfaces hold for 20 min, then dry over the night.
            var marks = new SortedDictionary<int, string>
            {
                { 0, "0-dry" }, { 6, "1-clouds" }, { 11, "2-rain-starts" }, { 25, "3-full-rain" }, { 44, "4-rain-easing" },
                { 55, "5-wet-after-rain" }, { 120, "6-drying" }, { 180, "7-damp" }, { 236, "8-dry" },
            };
            float peakRain = 0, wetAtStop = 0, wetMin = 1;
            yield return Frames(1);
            for (int frame = 0; ; frame++)
            {
                double minutes = (d.TotalHours - start) * 60;
                if (!requestedRain && minutes >= 2) { d.SetWeather(WeatherKind.Rain); requestedRain = true; Log($"rain requested at {F(minutes, "F1")} min"); }
                if (!requestedDry && minutes >= 40) { d.SetWeather(WeatherKind.Dry); requestedDry = true; wetAtStop = d.Weather.wetness; Log($"dry requested at {F(minutes, "F1")} min, wetness {F(wetAtStop)}"); }
                string mark = null;
                foreach (var m in marks) if (minutes >= m.Key && minutes - m.Key < 10 / 60.0 + 1e-6) mark = m.Value;
                float luma = 0;
                string path = mark != null ? Path.Combine(dir, $"{mark}.png") : frame % 2 == 0 ? Path.Combine(dir, $"{frame / 2:0000}.jpg") : null;
                yield return Capture(path, v => luma = v, mark != null ? 0 : 88);
                if (mark != null) Log($"rain mark {mark} at {F(minutes, "F1")} min: {d.State}");
                var w = d.Weather;
                csv.AppendLine(string.Join(",", frame, F(minutes, "F2"), F(d.HourOfDay, "F4"), w.target, F(w.Cloud), F(w.Rain), F(w.wetness), F(w.minutesSinceRain, "F1"), F(luma, "F4")));
                peakRain = Mathf.Max(peakRain, w.Rain);
                if (requestedDry) wetMin = Mathf.Min(wetMin, w.wetness);
                if (minutes >= 240) break;
            }
            Time.captureFramerate = 0;
            d.timeScale = 30;
            File.WriteAllText(Path.Combine(dir, "rain.csv"), csv.ToString());
            Log($"RAIN peak {F(peakRain)} wetness at stop {F(wetAtStop)} wetness after 200 min {F(d.Weather.wetness)} (lowest {F(wetMin)})");
            pose = null;
        }

        // ------------------------------------------------------------------ frame times, weather on and off

        IEnumerator Performance()
        {
            var d = Director;
            int vsync = QualitySettings.vSyncCount, target = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0;   // runtime only; nothing is saved
            Application.targetFrameRate = -1;
            Time.timeScale = 0;
            var conditions = new (string name, Action apply)[]
            {
                ("original", () => { d.enabled = false; }),
                ("night-dry", () => Set(23.5, WeatherKind.Dry, 0)),
                ("night-rain", () => Set(23.5, WeatherKind.Rain, 1)),
            };
            foreach (var view in Views)
            {
                pose = view.pose;
                var samples = conditions.ToDictionary(c => c.name, _ => new List<float>());
                for (int round = 0; round < 4; round++)
                    foreach (var c in conditions)
                    {
                        c.apply();
                        yield return Frames(40);
                        for (int i = 0; i < 240; i++)
                        {
                            yield return null;
                            samples[c.name].Add(Time.unscaledDeltaTime * 1000);
                        }
                    }
                foreach (var c in conditions)
                {
                    var s = samples[c.name];
                    s.Sort();
                    Log($"PERF {view.name} {c.name}: frames {s.Count} median {F(s[s.Count / 2], "F2")} ms p95 {F(s[(int)(s.Count * .95f)], "F2")} ms mean {F(s.Average(), "F2")} ms");
                }
            }
            pose = null;
            d.enabled = true;
            QualitySettings.vSyncCount = vsync;
            Application.targetFrameRate = target;
            Time.timeScale = 1;
        }

        // ------------------------------------------------------------------ reloads

        string Census()
        {
            int directors = FindObjectsByType<AtmosphereDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int live = directors == 0 ? 0 : FindObjectsByType<AtmosphereDirector>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Count(x => x.isActiveAndEnabled);
            int fields = FindObjectsByType<RainField>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int meshes = Resources.FindObjectsOfTypeAll<Mesh>().Count(m => m.name == RainField.MeshName);
            int materials = Resources.FindObjectsOfTypeAll<Material>().Count(m => m.name == RainField.MaterialName);
            int cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None).Length;
            int lights = FindObjectsByType<Light>(FindObjectsSortMode.None).Length;
            int sources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length;
            int roots = SceneManager.GetActiveScene().rootCount;
            return $"directors {directors} live {live} rain-fields {fields} rain-meshes {meshes} rain-materials {materials} subscribers {Atmosphere.SubscriberCount} cameras {cameras} lights {lights} audio-sources {sources} scene-roots {roots}";
        }

        IEnumerator Reloads()
        {
            Time.timeScale = 1;
            pose = null;
            var scene = SceneManager.GetActiveScene().name;
            Set(23.5, WeatherKind.Rain, 1);
            yield return Frames(5);
            string first = Census();
            Log($"reload 0: {first}");
            bool same = true;
            for (int i = 1; i <= 3; i++)
            {
                SceneManager.LoadScene(scene, LoadSceneMode.Single);
                yield return null;
                yield return WaitForCity();
                Director.schedule.enabled = false;
                Set(23.5, WeatherKind.Rain, 1);
                yield return Frames(5);
                string census = Census();
                Log($"reload {i}: {census}");
                same &= census == first;
            }
            Log(same ? "RELOAD PASS: nothing accumulates" : "RELOAD FAIL: counts changed between reloads");
        }
    }
}
