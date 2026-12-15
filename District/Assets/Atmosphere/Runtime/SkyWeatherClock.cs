using System;

namespace Zlin.Atmosphere
{
    // Pure game-clock marks, with no mutable RNG, system time, or network.
    // One fictional pass in each four-day block, if the sky is clear at that
    // moment. Jumping the clock merely samples the same timeline elsewhere.
    public static class SkyWeatherClock
    {
        public const float Duration = 124;
        public const float FlightDuration = 64;
        public const float PassHours = Duration / 120f;

        public readonly struct Flight
        {
            public readonly float age, yaw, elevation, skew, seed;
            public readonly bool eastbound;
            public Flight(float seconds,float bearing,float height,float bank,float random,bool east)
            {
                age=seconds; yaw=bearing; elevation=height; skew=bank; seed=random; eastbound=east;
            }
        }

        static uint Mix(uint x)
        {
            unchecked { x ^= x >> 16; x *= 0x7feb352d; x ^= x >> 15; x *= 0x846ca68b; return x ^ (x >> 16); }
        }
        static float Unit(uint x) => (x >> 8) * (1f / 16777216);
        public static float Phase(double hours,float cyclesPerGameHour)
        {
            if(double.IsNaN(hours)||double.IsInfinity(hours))return 0;
            double v=hours*cyclesPerGameHour;
            return (float)(v-Math.Floor(v));
        }
        public static double FlightStart(int block)
        {
            uint a=Mix(unchecked((uint)block+0x52138acd));
            return block*96.0 + (a & 3)*24.0 + 9.0 + Unit(Mix(a^0x7780ac99))*9.5;
        }
        public static bool TryFlight(double hours,out Flight f)
        {
            f=default;
            if(!(hours>=0 && hours<96.0*int.MaxValue))return false;
            int block=(int)(hours/96);
            double age=(hours-FlightStart(block))*120;
            if(age<0||age>=Duration)return false;
            uint a=Mix(unchecked((uint)block+0x7925f3d9));
            f=new Flight((float)age,360*Unit(a),19+18*Unit(Mix(a)),
                .105f*(2*Unit(Mix(a^0xa7b6835a))-1),Unit(Mix(a^0x9e3779b9)),(a & 1)!=0);
            return true;
        }
    }
}
