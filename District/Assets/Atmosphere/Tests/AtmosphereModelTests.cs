using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Zlin.Atmosphere.Tests
{
    public class AtmosphereModelTests
    {
        static readonly SolarSettings Solar = SolarSettings.Zlin;

        static float Luma(Vector3 c) => .2126f * c.x + .7152f * c.y + .0722f * c.z;

        [Test]
        public void StartHourReproducesTheOriginalBlueHour()
        {
            var profile = DayCycleProfile.CreateDefault();
            var look = AtmosphereLook.Evaluate(Solar, profile, AtmosphereDefaults.StartHour, WeatherState.Settled(WeatherKind.Dry, 1), new RainSettings());
            Assert.That(Quaternion.Angle(look.keyRotation, AtmosphereDefaults.LegacyKeyRotation), Is.LessThan(.001f), "key light direction");
            Assert.AreEqual(new Vector3(.26f, .357f, .58f), look.ambient, "ambient");
            Assert.AreEqual(new Vector3(.53f, .357f, .26f), look.key, "key colour");
            Assert.AreEqual(new Vector3(.19f, .2f, .29f), look.haze, "haze");
            Assert.AreEqual(.57f, look.hazeAmount);
            Assert.AreEqual(41f, look.hazeStart);
            Assert.AreEqual(Vector3.one, look.skyTint);
            Assert.AreEqual(1f, look.skyScale);
            Assert.AreEqual((Color)AtmosphereDefaults.LegacyBackground, look.background);
            Assert.AreEqual(.91f, look.shadowStrength);
            Assert.AreEqual(new Vector4(1, 1, 1, 1), new Vector4(look.lamps, look.windows, look.vehicles, look.entrances), "lights fully on");
            Assert.AreEqual(0f, look.rain);
            Assert.AreEqual(1f, look.wetness);
        }

        [Test]
        public void SunPathIsPeriodicAndContinuousAcrossMidnight()
        {
            SolarPath.Evaluate(Solar, 0, out float e0, out float a0, out _);
            SolarPath.Evaluate(Solar, 24, out float e24, out float a24, out _);
            Assert.AreEqual(e0, e24, 1e-4f);
            Assert.AreEqual(a0, a24, 1e-3f);
            float maxStep = 0;
            SolarPath.Evaluate(Solar, 0, out float previous, out _, out _);
            for (int minute = 1; minute <= 1440; minute++)
            {
                SolarPath.Evaluate(Solar, minute / 60.0, out float e, out _, out _);
                maxStep = Mathf.Max(maxStep, Mathf.Abs(e - previous));
                previous = e;
            }
            Assert.That(maxStep, Is.LessThan(.25f), "sun moves less than a quarter degree per game minute");
        }

        [Test]
        public void DayHasDawnDayDuskAndNight()
        {
            var profile = DayCycleProfile.CreateDefault();
            var dry = WeatherState.Settled(WeatherKind.Dry, 0);
            AtmosphereLook At(double h) => AtmosphereLook.Evaluate(Solar, profile, h, dry, null);
            Assert.That(At(13).daylight, Is.EqualTo(1).Within(1e-4), "13:00 is day");
            Assert.That(At(13).lamps, Is.EqualTo(0), "lamps off by day");
            Assert.That(At(1).daylight, Is.EqualTo(0), "01:00 is night");
            Assert.That(At(1).lamps, Is.EqualTo(1), "lamps on at night");
            Assert.That(At(6.15).sunElevation, Is.InRange(-1f, 1f), "sunrise near 06:09");
            Assert.That(At(19.55).sunElevation, Is.InRange(-1f, 1f), "sunset near 19:33");
            Assert.That(Luma(At(13).ambient), Is.GreaterThan(Luma(At(AtmosphereDefaults.StartHour).ambient)), "day brighter than blue hour");
            Assert.That(Luma(At(1).ambient), Is.LessThan(Luma(At(AtmosphereDefaults.StartHour).ambient)), "night darker than blue hour");
        }

        [Test]
        public void VibrantCityOpensOnlyClearDaySightlinesAndKeepsWeatherAndNight()
        {
            var original = DayCycleProfile.CreateDefault();
            var city = DayCycleProfile.CreateDefault();
            Assert.IsFalse(original.vibrantCity, "neutral raw profile; the player selects its palette at launch");
            city.vibrantCity = true;
            var dry = WeatherState.Settled(WeatherKind.Dry, 0);
            var rain = WeatherState.Settled(WeatherKind.Rain, 1);
            AtmosphereLook At(DayCycleProfile p, double h, WeatherState w) =>
                AtmosphereLook.Evaluate(Solar, p, h, w, null);
            var a = At(original, 14.5, dry);
            var b = At(city, 14.5, dry);
            Assert.AreEqual(0, a.cityColour);
            Assert.AreEqual(1, b.cityColour);
            Assert.That(Luma(b.ambient), Is.GreaterThan(Luma(a.ambient)));
            Assert.That(b.background.b, Is.GreaterThan(b.background.r));
            Assert.That(b.key.x, Is.GreaterThan(b.key.z));
            Assert.AreEqual(a.keyRotation, b.keyRotation);
            Assert.AreEqual(a.shadowStrength, b.shadowStrength);
            Assert.That(b.hazeStart, Is.InRange(a.hazeStart + 1, a.hazeStart + 10));
            Assert.That(b.hazeAmount, Is.InRange(.25f, .29f));

            var rainy = At(city, 14.5, rain);
            var before = At(original, 14.5, rain);
            Assert.AreEqual(before.hazeStart, rainy.hazeStart);
            Assert.AreEqual(before.hazeAmount, rainy.hazeAmount);
            Assert.AreEqual(before.wetness, rainy.wetness);
            Assert.AreEqual(before.rain, rainy.rain);
            Assert.That(rainy.cityColour, Is.LessThan(b.cityColour));

            const double dawn = 5 + 46.0 / 60;
            var morning = At(city, dawn, dry);
            Assert.AreEqual(At(original, dawn, dry).lamps, morning.lamps);
            Assert.AreEqual(a.hazeStart, morning.hazeStart);
            Assert.AreEqual(a.hazeStart, At(city, AtmosphereDefaults.StartHour, dry).hazeStart);
            Assert.AreEqual(At(original, 1, rain), At(city, 1, rain), "no night lift");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LookChangesSmoothlyThroughAFullDay(bool vibrant)
        {
            var profile = DayCycleProfile.CreateDefault();
            profile.vibrantCity = vibrant;
            var dry = WeatherState.Settled(WeatherKind.Dry, 0);
            var previous = AtmosphereLook.Evaluate(Solar, profile, 0, dry, null);
            float ambient = 0, key = 0, lamps = 0, angle = 0, haze = 0, colour = 0;
            for (int s = 1; s <= 1440 * 2; s++)   // every 30 game seconds, 00:00 to 24:00
            {
                var l = AtmosphereLook.Evaluate(Solar, profile, s / 120.0, dry, null);
                ambient = Mathf.Max(ambient, Mathf.Abs(Luma(l.ambient) - Luma(previous.ambient)));
                key = Mathf.Max(key, Mathf.Abs(Luma(l.key) - Luma(previous.key)));
                lamps = Mathf.Max(lamps, Mathf.Abs(l.lamps - previous.lamps));
                angle = Mathf.Max(angle, Quaternion.Angle(l.keyRotation, previous.keyRotation));
                haze = Mathf.Max(haze, Mathf.Abs(l.hazeStart - previous.hazeStart));
                colour = Mathf.Max(colour, Mathf.Abs(l.cityColour - previous.cityColour));
                previous = l;
            }
            Assert.That(ambient, Is.LessThan(.006f), "ambient luminance step per 30 s");
            Assert.That(key, Is.LessThan(.012f), "key luminance step per 30 s");
            Assert.That(lamps, Is.LessThan(.06f), "lamps fade over minutes, not at once");
            Assert.That(angle, Is.LessThan(.3f), "key light turns less than 0.3° per 30 s");
            Assert.That(haze, Is.LessThan(.1f), "visibility fades continuously");
            Assert.That(colour, Is.LessThan(.01f), "no palette switch at dawn or dusk");
        }

        [Test]
        public void ClockCrossesMidnightIntoTheNextDay()
        {
            var go = new GameObject("director");
            try
            {
                var d = go.AddComponent<AtmosphereDirector>();
                d.startHour = 23.5;
                d.timeScale = 60;
                d.Simulate(0);
                for (int i = 0; i < 60; i++) d.Simulate(1);   // 60 s × 60 = one game hour
                Assert.AreEqual(1, d.Day);
                Assert.AreEqual(.5f, d.HourOfDay, 1e-4f);
                d.paused = true;
                d.Simulate(10);
                Assert.AreEqual(.5f, d.HourOfDay, 1e-4f, "paused clock holds");
                d.Scrub(-1);
                Assert.AreEqual(0, d.Day);
                Assert.AreEqual(23.5f, d.HourOfDay, 1e-4f, "scrubbing back crosses midnight");
            }
            finally { Object.DestroyImmediate(go); }
        }

        static List<WeatherState> RunSequence(float stepMinutes)
        {
            var w = new WeatherSettings();
            var s = WeatherState.Settled(WeatherKind.Dry, 0);
            var trace = new List<WeatherState>();
            for (float t = 0; t < 300; t += stepMinutes)
            {
                s.target = t >= 2 && t < 40 ? WeatherKind.Rain : WeatherKind.Dry;
                WeatherModel.Step(ref s, w, stepMinutes, 0);
                trace.Add(s);
            }
            return trace;
        }

        [Test]
        public void DryRainDrySequence()
        {
            var trace = RunSequence(1f / 6);   // 10 game seconds per step
            float StateAt(float minutes, System.Func<WeatherState, float> f) => f(trace[Mathf.RoundToInt(minutes * 6) - 1]);
            Assert.That(StateAt(6, s => s.Rain), Is.EqualTo(0), "clouds first, no rain yet");
            Assert.That(StateAt(6, s => s.Cloud), Is.GreaterThan(.2f));
            Assert.That(StateAt(20, s => s.Rain), Is.EqualTo(1), "full rain");
            Assert.That(StateAt(30, s => s.wetness), Is.EqualTo(1), "puddles");
            Assert.That(StateAt(50, s => s.Rain), Is.EqualTo(0), "rain gone after it stops");
            Assert.That(StateAt(60, s => s.wetness), Is.EqualTo(1), "surfaces hold wet after the rain");
            float a = StateAt(120, s => s.wetness), b = StateAt(180, s => s.wetness);
            Assert.That(a, Is.InRange(.4f, .9f), "drying gradually");
            Assert.That(b, Is.LessThan(a));
            Assert.That(StateAt(299, s => s.wetness), Is.EqualTo(0), "dry again");
            // Smoothstep easing is at most 1.5 times steeper than its linear ramp, so the shortest fade
            // (rain out, 6 game minutes) bounds every 10 s step at about 4.2 %. Anything above is a jump.
            var w = new WeatherSettings();
            float shortest = Mathf.Min(w.cloudInMinutes, w.rainInMinutes, w.rainOutMinutes, w.cloudOutMinutes);
            float bound = 1.5f * (1f / 6) / shortest + 1e-4f;
            float largest = 0;
            for (int i = 1; i < trace.Count; i++)
                largest = Mathf.Max(largest, Mathf.Abs(trace[i].Rain - trace[i - 1].Rain), Mathf.Abs(trace[i].Cloud - trace[i - 1].Cloud));
            Assert.That(largest, Is.LessThanOrEqualTo(bound), "no jumps in rain or cloud per 10 s step");
            Assert.That(bound, Is.LessThan(.05f), "no fade shorter than a few game minutes");
        }

        [Test]
        public void WeatherIsDeterministic()
        {
            var a = RunSequence(.25f);
            var b = RunSequence(.25f);
            for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].ToString(), b[i].ToString());
            var schedule = new WeatherSchedule { seed = 7 };
            var x = new List<WeatherSchedule.Shower>();
            var y = new List<WeatherSchedule.Shower>();
            for (int day = 0; day < 30; day++)
            {
                schedule.ShowersOn(day, x);
                schedule.ShowersOn(day, y);
                Assert.AreEqual(x.Count, y.Count);
                for (int i = 0; i < x.Count; i++) Assert.AreEqual(x[i].start, y[i].start);
            }
        }

        [Test]
        public void SheltersReachTheSkyWhileTheirRoofIsCutAway()
        {
            var cafe = Shelter.Cafe();
            cafe.roofObject = null;   // no scene: roof treated as present
            Assert.IsTrue(cafe.Contains(new Vector3(-12, 3, 44)), "inside the café");
            Assert.IsFalse(cafe.Contains(new Vector3(-12, 3, 38)), "the pavement outside the door");
            Assert.IsFalse(cafe.Contains(new Vector3(-12, 12, 44)), "above the roof while it is in place");
        }

        [Test]
        public void YawedShelterFollowsItsRoofRatherThanTheWorldAlignedEnvelope()
        {
            var center = new Vector3(128, 9.5f, -35);
            var shelter = new Shelter
            {
                min = center - new Vector3(5, 2.5f, 1),
                max = center + new Vector3(5, 2.5f, 1),
                yaw = -24
            };
            var rotation = Quaternion.Euler(0, shelter.yaw, 0);
            Assert.IsTrue(shelter.Contains(center + rotation * new Vector3(4.5f, 0, .9f)));
            Assert.IsFalse(shelter.Contains(center + rotation * new Vector3(0, 0, 1.1f)));
            Assert.IsFalse(shelter.Contains(center + rotation * new Vector3(2.4f, 2.6f, .8f)));
            Assert.IsTrue(shelter.Contains(center));
        }
    }
}
