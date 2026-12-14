using System;
using V = System.Numerics.Vector2;

namespace Zvuk
{
    // One bit per existing map texel, retained after the chart's temporary
    // RGBA buffer is released. Parking, road, roofs and uncharted paths
    // are not treated as surveyed public pavements.
    internal sealed class CivilianPavement
    {
        readonly int width, height;
        readonly uint[] bits;

        public CivilianPavement(byte[] rgba, int width, int height)
        {
            this.width = width;
            this.height = height;
            int n = checked(width * height);
            bits = new uint[(n + 31) / 32];
            for (int i = 0; i < n; i++)
                if (rgba[4 * i] == 54) bits[i >> 5] |= 1U << (i & 31);
        }

        public bool At(float x, float y)
        {
            if (!(x >= 0 && x < width && y >= 0 && y < height)) return false;
            int i = (int)y * width + (int)x;
            return (bits[i >> 5] & (1U << (i & 31))) != 0;
        }
    }

    internal readonly struct CivilianSweep
    {
        public readonly V From, To, Ahead, Side;
        public readonly float Speed, Distance, Reach, Width;
        CivilianSweep(V from, V to, V ahead, float speed, float distance, float reach, float width)
        {
            From = from;
            To = to;
            Ahead = ahead;
            Side = new V(ahead.Y, -ahead.X);
            Speed = speed;
            Distance = distance;
            Reach = reach;
            Width = width;
        }

        public static bool Try(V from, V to, V nose, float half, float width, float elapsed, out CivilianSweep sweep)
        {
            sweep = default;
            V move = to - from;
            float distance = move.Length();
            // The displacement is the *resolved* sweep, not the throttle or
            // velocity before a crash/teleport (actual step is 1/90 s).
            if (!(elapsed > 0) || !(distance >= 4.2f * elapsed) || distance > 2.4f) return false;
            V ahead = move / distance;
            float facing = Math.Abs(V.Dot(ahead, nose));
            float cross = Math.Abs(V.Dot(ahead, new V(nose.Y, -nose.X)));
            float length = half * facing + width * cross;
            float span = width * facing + half * cross;
            float speed = distance / elapsed;
            sweep = new CivilianSweep(from, to, ahead, speed, distance,
                length + Math.Min(3.2f, speed * .23f), Math.Min(2.1f, span + .83f));
            return true;
        }

        public bool Near(V walker, out float score, out V edge)
        {
            V relative = walker - To;
            score = relative.LengthSquared();
            float fore = V.Dot(relative, Ahead);
            float across = Math.Abs(V.Dot(relative, Side));
            edge = To + Ahead * Math.Clamp(fore, -Distance, Reach);
            return fore >= -Distance-.24f && fore <= Reach && across <= Width;
        }

        public bool Sharp(float score) => Speed >= 8.5f && score < 14.5f;
    }

    internal sealed class CivilianCallGate
    {
        const float QuietGap = .60f;
        const float GroupCooldown = 4.5f;
        public const float PersonCooldown = 16f;
        public const float RequiredPavedTravel = .48f;
        float lastThreat = -999, nextCall = -999, pavedTravel;
        bool calledHere;
        uint choice = 0x7d3129abu;
        int previous = -1;

        public bool Paved(float metres, bool onPavement)
        {
            pavedTravel = onPavement ? Math.Min(RequiredPavedTravel + .1f, pavedTravel + metres) : 0f;
            return pavedTravel >= RequiredPavedTravel;
        }

        public bool Ready(float now, bool threat)
        {
            if (now - lastThreat >= QuietGap) calledHere = false;
            if (!threat) return false;
            lastThreat = now;
            return !calledHere && now >= nextCall;
        }

        public void Spoken(float now)
        {
            calledHere = true;
            nextCall = now + GroupCooldown;
        }

        public void Suspend()
        {
            lastThreat = -999;
            calledHere = false;
            pavedTravel = 0;
        }

        // Separate from Unity's gameplay RNG. Choices span the same register
        // without repeating the last spoken line, even after camera cuts.
        public int Choose(int[] eligible)
        {
            if (eligible.Length == 0) return -1;
            choice ^= choice << 13;
            choice ^= choice >> 17;
            choice ^= choice << 5;
            int k = (int)(choice % (uint)eligible.Length);
            if (eligible.Length > 1 && eligible[k] == previous) k = (k + 1) % eligible.Length;
            return previous = eligible[k];
        }
    }
}
