using System;

namespace Zvuk
{
    // One instance per listener. Driven by game time on the main thread, never
    // by the bake workers or the audio callback. AudioLab replays the same curve.
    internal struct RallyLevels
    {
        internal const float PassLength = 2.7f;
        // Two opposing eased paths. The viewing pocket is east of the midpoint.
        internal static float Closest(int pass) => pass == 0 ? 1.66f : 1.04f;

        float square, monitor, mask, motor, answer;
        public bool AtRest => square == 0 && monitor == 0 && mask == 0 && motor == 0 && answer == 0;
        public float Band => .8f * square * (1 - .86f * mask) * (1 - .985f * monitor);
        public float Crowd => .61f * square * (1 - .68f * mask) * (1 - .96f * monitor);
        public float Race => .93f * motor * (1 - .96f * monitor);
        public float Street => (1 - .54f * square) * (1 - .52f * mask) * (1 - .91f * monitor) * (1 - .76f * answer);
        public float Traffic => (1 - .35f * square) * (1 - .49f * mask) * (1 - .91f * monitor) * (1 - .76f * answer);

        public void Step(float dt, bool active, bool listening, int pass, float passTime, float effects, float returning = 0)
        {
            if (!(dt > 0)) return;
            answer = Towards(answer, M.Clamp01(returning), dt * (returning > 0 ? 9 : 1.4f));
            square = Towards(square, active ? 1 : 0, dt * (active ? 2.5f : 3.8f));
            monitor = Towards(monitor, active && listening ? 1 : 0, dt * (listening ? 8 : 1.65f));
            bool passing = (uint)pass < 2 && active && passTime >= 0 && passTime < PassLength;
            motor = Towards(motor, passing ? 1 : 0, dt * 13);
            // Do not duck the rest of the mix for a disabled or not-yet-loaded engine.
            float at = passTime - Closest(pass);
            float crest = passing ? M.Smooth((at + .69f) / .56f)
                * M.Smooth((.83f - at) / .62f) * M.Clamp01(effects / .9f) : 0;
            mask = Towards(mask, crest, dt * (mask < crest ? 6.5f : 1.8f));
        }

        static float Towards(float value, float target, float delta)
            => value < target ? Math.Min(target, value + delta) : Math.Max(target, value - delta);
    }
}
