using UnityEngine;
using UnityEngine.InputSystem;

namespace Zlin.Atmosphere
{
    // Developer controls: pause, scrub and accelerate time, switch weather.
    // T shows the panel. While it is open: P pause, [ and ] scrub 10 min (Shift: 1 h),
    // - and = change speed, N toggles rain, M returns weather to the schedule.
    // None of these keys is used by the game (WASD, Shift, E, R, H, Space, Esc, arrows, mouse).
    public sealed partial class AtmosphereDirector
    {
        static readonly float[] Speeds = { 1, 10, 30, 60, 120, 300, 600, 1800, 3600 };
        bool panelOpen;
        Rect panelRect;
        GUIStyle label, small, title;

        public bool DeveloperControlsAvailable => developerControls switch
        {
            DeveloperControls.Always => true,
            DeveloperControls.EditorAndDevelopmentBuilds => Application.isEditor || Debug.isDebugBuild,
            _ => false,
        };

        public bool PanelOpen { get => panelOpen; set => panelOpen = value && DeveloperControlsAvailable; }

        public void ChangeSpeed(int direction)
        {
            int i = 0;
            while (i < Speeds.Length - 1 && Speeds[i] < timeScale - .01f) i++;
            if (direction > 0 && Speeds[i] <= timeScale + .01f) i++;
            if (direction < 0) i--;
            timeScale = Speeds[Mathf.Clamp(i, 0, Speeds.Length - 1)];
        }

        public void ToggleRain() => SetWeather(weatherState.target == WeatherKind.Rain ? WeatherKind.Dry : WeatherKind.Rain);

        void UpdateDeveloperControls()
        {
            if (Active != this || !DeveloperControlsAvailable) return;
            var k = Keyboard.current;
            if (k == null) return;
            if (k.tKey.wasPressedThisFrame) panelOpen = !panelOpen;
            if (!panelOpen) return;
            bool shift = k.shiftKey.isPressed;
            if (k.pKey.wasPressedThisFrame) paused = !paused;
            if (k.leftBracketKey.wasPressedThisFrame) Scrub(shift ? -1 : -1 / 6.0);
            if (k.rightBracketKey.wasPressedThisFrame) Scrub(shift ? 1 : 1 / 6.0);
            if (k.minusKey.wasPressedThisFrame) ChangeSpeed(-1);
            if (k.equalsKey.wasPressedThisFrame) ChangeSpeed(1);
            if (k.nKey.wasPressedThisFrame) ToggleRain();
            if (k.mKey.wasPressedThisFrame) ResumeSchedule();
        }

        void OnGUI()
        {
            if (!panelOpen || Active != this || !DeveloperControlsAvailable) return;
            label ??= new GUIStyle(GUI.skin.label) { fontSize = 13, normal = { textColor = new Color(1, .96f, .86f) } };
            small ??= new GUIStyle(label) { fontSize = 11, wordWrap = true, normal = { textColor = new Color(1, .74f, .38f) } };
            title ??= new GUIStyle(label) { fontSize = 14, fontStyle = FontStyle.Bold };
            GUI.depth = -10;
            const float w = 292, h = 262;
            panelRect = new Rect(Screen.width - w - 18, Mathf.Max(120, Screen.height * .5f - h * .5f), w, h);
            GUI.color = new Color(.05f, .1f, .15f, .88f);
            GUI.DrawTexture(panelRect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(panelRect.x + 12, panelRect.y + 8, w - 24, h - 14));

            GUILayout.Label("Atmosféra  ·  T zavře", title);
            GUILayout.Label($"{AtmosphereState.Clock(HourOfDay)}   den {Day}   slunce {look.sunElevation:F1}°   {(paused ? "pauza" : timeScale + "×")}", label);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(paused ? "▶ Pustit" : "❚❚ Pauza", GUILayout.Width(86))) paused = !paused;
            if (GUILayout.Button("−", GUILayout.Width(30))) ChangeSpeed(-1);
            GUILayout.Label($"{timeScale:0}×", label, GUILayout.Width(52));
            if (GUILayout.Button("+", GUILayout.Width(30))) ChangeSpeed(1);
            GUILayout.EndHorizontal();

            GUI.changed = false;
            float scrubbed = GUILayout.HorizontalSlider(HourOfDay, 0, 24);
            if (GUI.changed) SetTime(Mathf.Min(scrubbed, 23.999f));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("−1 h")) Scrub(-1);
            if (GUILayout.Button("−10 min")) Scrub(-1 / 6.0);
            if (GUILayout.Button("+10 min")) Scrub(1 / 6.0);
            if (GUILayout.Button("+1 h")) Scrub(1);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Počasí", label, GUILayout.Width(52));
            if (GUILayout.Toggle(manualWeather == WeatherKind.Dry, "Sucho", GUI.skin.button) && manualWeather != WeatherKind.Dry) SetWeather(WeatherKind.Dry);
            if (GUILayout.Toggle(manualWeather == WeatherKind.Rain, "Déšť", GUI.skin.button) && manualWeather != WeatherKind.Rain) SetWeather(WeatherKind.Rain);
            if (GUILayout.Toggle(manualWeather == null, "Plán", GUI.skin.button) && manualWeather != null) ResumeSchedule();
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Okamžitě ustálit")) SetWeather(weatherState.target, true);

            GUILayout.Label($"déšť {look.rain:F2}   mraky {look.cloud:F2}   vlhkost {look.wetness:F2}   lampy {look.lamps:F2}", label);
            GUILayout.Label("P pauza · [ ] ±10 min (Shift ±1 h) · − = rychlost · N déšť · M plán", small);
            GUILayout.EndArea();
        }
    }
}
