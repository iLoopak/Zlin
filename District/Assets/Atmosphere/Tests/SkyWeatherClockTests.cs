using NUnit.Framework;
using Zlin.Atmosphere;

namespace Zlin.Atmosphere.Tests
{
    public sealed class SkyWeatherClockTests
    {
        [Test]
        public void FlightWindowIsRareBoundedAndDeterministic()
        {
            for(int i=0;i<512;i++)
            {
                double hour=SkyWeatherClock.FlightStart(i);
                Assert.That(hour,Is.InRange(i*96.0+9,i*96.0+90.5));
                Assert.That(hour%24,Is.InRange(9.0,18.5));
                Assert.IsFalse(SkyWeatherClock.TryFlight(hour-.00001,out _));
                Assert.IsTrue(SkyWeatherClock.TryFlight(hour,out var first));
                Assert.That(first.age,Is.EqualTo(0f));
                Assert.IsTrue(SkyWeatherClock.TryFlight(hour+.4,out var middle));
                Assert.IsTrue(SkyWeatherClock.TryFlight(hour+.4,out var repeat));
                Assert.That(middle.age,Is.EqualTo(48f).Within(.0001f));
                Assert.That(middle.yaw,Is.EqualTo(first.yaw));
                Assert.That(middle.elevation,Is.EqualTo(first.elevation));
                Assert.That(middle.seed,Is.EqualTo(repeat.seed));
                Assert.That(middle.eastbound,Is.EqualTo(repeat.eastbound));
                Assert.IsFalse(SkyWeatherClock.TryFlight(hour+SkyWeatherClock.Duration/120.0+.00001,out _));
                Assert.IsFalse(SkyWeatherClock.TryFlight(i*96.0+95,out _));
            }
        }

        [Test]
        public void DriftIsWrappedInBothDirectionsAndStableAtHeldTime()
        {
            Assert.That(SkyWeatherClock.Phase(18942.125,.091f),Is.InRange(0f,1f));
            Assert.That(SkyWeatherClock.Phase(1,-.125f),Is.EqualTo(.875f));
            Assert.That(SkyWeatherClock.Phase(123432.875,.125f),Is.EqualTo(SkyWeatherClock.Phase(123440.875,.125f)));
            Assert.That(SkyWeatherClock.Phase(double.PositiveInfinity,.91f),Is.EqualTo(0f));
            Assert.IsFalse(SkyWeatherClock.TryFlight(double.NaN,out _));
        }
    }
}
