using UnityEngine;
using V = UnityEngine.Vector2;

public partial class District
{
    // One writer and one reader, both on Unity's main thread (Draw -> Mix).
    // Only the clip name crosses to a Forge worker. No mission/Transform access
    // from an audio callback, no use of UnityEngine.Random, no new save state.
    struct SquareFrame
    {
        public bool Active, Monitor;
        public V Stage, Spectators, Car;
        public int Pass;
        public float Seconds;
    }

    SquareFrame squareFrame;
    Zvuk.RallyLevels squareLevels;
    Voice bandstand, onlookers, passingCar;
    bool squarePaused;
    float lastPassSeconds;

    partial void RallyMixState(bool active,bool monitor,V stage,V spectators,int pass,float passTime,V car) => SetRallyMix(active,monitor,stage,spectators,pass,passTime,car);

    void SetRallyMix(bool active, bool monitor, V stage, V spectators, int pass, float passTime, V car)
    {
        squareFrame = new SquareFrame
        {
            Active = active, Monitor = active && monitor,
            Stage = stage, Spectators = spectators, Car = car,
            Pass = active ? pass : -1, Seconds = passTime
        };
    }

    // Unlike the always-on city beds, a rally bed must NOT be queued via Bind:
    // a clip finishing its bake after a cancelled memory would wake a stale source.
    void SquareBed(Voice voice, string id, V anchor, float height)
    {
        voice.s.transform.position = Ground(anchor, height);
        if (voice.s.clip) return;
        var clip = Clip(id);
        if (!clip) return;
        voice.s.clip = clip;
        voice.s.Play();
    }

    static void StopSquare(Voice voice)
    {
        if (!voice.s.clip) return;
        voice.s.Stop();
        voice.s.clip = null;
    }

    void MixRally(float dt)
    {
        var frame = squareFrame;
        if (squareLevels.AtRest && !squarePaused && (!frame.Active || !(dt > 0))) return;
        if (bandstand == null)
        {
            // Fixed upper bound even after repeats. All three live in the scene,
            // so the normal single-scene save/load also unloads them.
            bandstand = Source(new GameObject("Barumka • pódium"), 1, true, .66f, 7, 74, true);
            onlookers = Source(new GameObject("Barumka • diváci"), 3, true, .42f, 7, 52, true);
            passingCar = Source(new GameObject("Barumka • průjezd"), 2, false, 1, 8, 63, true);
        }
        // Time.timeScale (desk) does not stop AudioSource playback. Hold these
        // voices locally; leave the game's UI, listener and radio alone.
        if (squarePaused != paused)
        {
            squarePaused = paused;
            void Hold(Voice v) { if (paused) v.s.Pause(); else v.s.UnPause(); }
            Hold(bandstand); Hold(onlookers); Hold(passingCar);
        }
        if (paused) return;

        if (frame.Active)
        {
            SquareBed(bandstand, "rally.stage", frame.Stage, 2.4f);
            SquareBed(onlookers, "rally.crowd", frame.Spectators, 1.65f);
        }
        bool passing = frame.Active && (uint)frame.Pass < 2 && frame.Seconds >= 0
            && frame.Seconds < Zvuk.RallyLevels.PassLength;
        var s = passingCar.s;
        if (passing)
        {
            var clip = Clip(frame.Pass == 0 ? "rally.pass.0" : "rally.pass.1");
            passing = clip != null;
            if (passing)
            {
                s.transform.position = Ground(frame.Car, .78f);
                if (clip != s.clip || frame.Seconds < lastPassSeconds)
                {
                    StopSquare(passingCar);
                    s.clip = clip;
                    // If the bake came in late, seek to the car, not back to the start.
                    s.timeSamples = Mathf.Min(clip.samples - 1, (int)(clip.frequency * frame.Seconds));
                    s.Play();
                }
                lastPassSeconds = frame.Seconds;
            }
        }

        // The departure cue is an ordinary pooled music shot. Keep room for it
        // only while that clip actually plays: no timer on skip, failure or mute.
        float returning = 0;
        if (!frame.Active && bus[1] > 0)
        {
            var answer = Clip("rally.memory");
            if (answer)
                foreach (var shot in shots)
                    if (shot.clip == answer && shot.isPlaying)
                        returning = Mathf.Max(returning, shot.volume / (.58f * .75f));
        }
        squareLevels.Step(dt, frame.Active, frame.Monitor, passing ? frame.Pass : -1, frame.Seconds, bus[2], returning);
        bandstand.gain = squareLevels.Band * duck;
        onlookers.gain = squareLevels.Crowd;
        float wet = global::Zlin.Atmosphere.Atmosphere.State.Wetness;
        passingCar.gain = squareLevels.Race * Mathf.Lerp(.91f, 1, wet);
        if (!passing && passingCar.gain == 0) StopSquare(passingCar);
        if (!frame.Active && bandstand.gain == 0 && onlookers.gain == 0)
        {
            StopSquare(bandstand);
            StopSquare(onlookers);
        }
    }
}
