namespace Zvuk
{
    // Unity-free mix envelopes. All inputs are snapshots from the game thread.
    // No score before the outage, and nothing carried into the next playthrough.
    internal struct NightServiceLevels
    {
        public const float AnswerLength = 3.12f, MaxSpeed = 5.2f, AnswerGain = .54f;
        const float QuietLength = 2.7f;

        float cabin, quiet, focus, speed;
        bool sawReveal, sawBlackout, answered;
        public float Drive { get; private set; }
        public float Glass { get; private set; }
        public float Street => 1 - .83f * cabin;
        public float Traffic => 1 - .91f * cabin;
        public float StreetCutoff => M.Lerp(22000, 1150, cabin);
        public float MotorCutoff => M.Lerp(750, 3490, speed) * M.Lerp(1, .66f, cabin);
        public float Pitch => M.Lerp(.65f, 1.12f, speed);
        public float Spatial => M.Lerp(.89f, .35f, cabin);
        public bool AtRest => cabin == 0 && focus == 0 && speed == 0 && Drive == 0 && Glass == 0;

        public void ResetStory()
        {
            quiet = 0;
            sawReveal = sawBlackout = answered = false;
        }

        // Returns a single consumable cue edge when power is restored. The
        // text hook may fall at blackout; seeing it remains a session property.
        public bool Step(float dt, bool active, bool aboard, bool blackout, bool reveal, float metersPerSecond,
            float rain, float near)
        {
            if (!(dt > 0)) return false;
            aboard &= active;
            if (!active) ResetStory();
            if (aboard && reveal && !sawReveal)
            {
                sawReveal = true;
                quiet = QuietLength;
            }

            blackout &= aboard;
            bool answer = aboard && !blackout && sawBlackout && sawReveal && !answered;
            if (answer)
            {
                answered = true;
                quiet = System.Math.Max(quiet, 1.18f);
            }
            sawBlackout = blackout;

            cabin = Toward(cabin, aboard ? 1 : 0, dt * (aboard ? 3.2f : 2.18f));
            focus = Toward(focus, aboard && quiet > 0 ? 1 : 0, dt * (quiet > 0 ? 3.8f : 1.7f));
            quiet = System.Math.Max(0, quiet - dt);
            speed = Toward(speed, active ? M.Clamp01(metersPerSecond / MaxSpeed) : 0, dt * 2.8f);

            float roll = M.Lerp(.15f, .68f, M.Smooth(speed)) * M.Lerp(.79f, 1, M.Clamp01(near));
            // Outside at the stop keep the vehicle audible but subordinate to the street.
            roll *= M.Lerp(.68f, 1, cabin) * M.Lerp(1, .37f, focus);
            Drive = Toward(Drive, active && !blackout ? roll : 0, dt * (blackout ? 4.1f : 1.85f));

            // Window layer is only an acoustic close-up of actual scene rain.
            float water = M.Smooth(M.Clamp01(rain));
            Glass = Toward(Glass, (aboard ? .71f : 0) * water * M.Lerp(.90f, 1, focus),
                dt * (aboard ? 1.94f : 2.45f));
            return answer;
        }

        static float Toward(float value, float to, float step)
        {
            float d = to - value;
            if (System.Math.Abs(d) <= step) return to;
            return d > 0 ? value + step : value - step;
        }
    }
}
