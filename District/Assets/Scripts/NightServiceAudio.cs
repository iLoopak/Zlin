using UnityEngine;
using V = UnityEngine.Vector2;

public partial class District
{
    // Pure state from the optional scene bridge; no route, gameplay or save dependencies.
    struct NightAudioFrame
    {
        public bool Active, Ready, Aboard, Blackout, Reveal;
        public float Speed;
        public V Centre, Player;
    }

    NightAudioFrame nightAudioFrame;
    Zvuk.NightServiceLevels nightAudioLevels;
    Voice nightDrive, nightGlass, nightAnswer;
    AudioLowPassFilter nightMotorFilter;
    bool nightAudioPaused, nightAudioReset;

    bool NightBedsReady => Clip("night.traction") && Clip("night.glass");

    partial void NightServiceMixState(bool active,bool aboard,bool blackout,bool reveal,float speed,V centre,V player,ref bool handled) =>
        handled=SetNightServiceMix(active,aboard,blackout,reveal,speed,centre,player);

    bool SetNightServiceMix(bool active, bool aboard, bool blackout, bool reveal, float speed, V centre, V player)
    {
        if (nightAudioFrame.Active && !active) nightAudioReset = true;
        bool ready = active && soundOn && NightBedsReady;
        if (active) nightAudioFrame = new NightAudioFrame
        {
            Active = true, Ready = ready, Aboard = aboard, Blackout = blackout, Reveal = reveal,
            Speed = speed, Centre = centre, Player = player
        };
        else nightAudioFrame.Active = false;  // leave the last emitter position for the release
        return ready;
    }

    static void NightStop(Voice voice)
    {
        if (voice == null || !voice.s.clip) return;
        voice.s.Stop();
        voice.s.clip = null;
        voice.gain = 0;
    }

    void MixNightService(float dt)
    {
        if (nightAudioReset)
        {
            nightAudioLevels.ResetStory();
            NightStop(nightAnswer);
            nightAudioReset = false;
        }

        var frame = nightAudioFrame;
        bool enabled = frame.Active && frame.Ready;
        if (!enabled && nightAudioLevels.AtRest && !nightAudioPaused) return;
        if (nightDrive == null)
        {
            if (paused) return;
            var host = new GameObject("Noční služební • podvozek");
            nightDrive = Source(host, 2, true, .89f, 2.6f, 39, true);
            nightMotorFilter = host.AddComponent<AudioLowPassFilter>();
            nightGlass = Source(new GameObject("Noční služební • skla"), 3, true, 0, 1, 2);
            nightAnswer = Source(new GameObject("Noční služební • osm obálek"), 1, false, 0, 1, 2);
        }

        if (nightAudioPaused != paused)
        {
            nightAudioPaused = paused;
            Hold(nightDrive); Hold(nightGlass); Hold(nightAnswer);
            void Hold(Voice v)
            {
                if (!v.s.clip) return;
                if (paused) v.s.Pause(); else v.s.UnPause();
            }
        }
        if (paused) return;

        if (enabled)
        {
            var weather = global::Zlin.Atmosphere.Atmosphere.State;
            float proximity = 1 - Mathf.Clamp01((V.Distance(frame.Player, frame.Centre) - 1.8f) / 8.7f);
            if (nightAudioLevels.Step(dt, true, frame.Aboard, frame.Blackout, frame.Reveal,
                frame.Speed, weather.RainIntensity, proximity))
            {
                var clip = Clip("night.answer");
                if (clip)
                {
                    nightAnswer.s.clip = clip;
                    nightAnswer.gain = Zvuk.NightServiceLevels.AnswerGain * duck;
                    nightAnswer.s.Play();
                    Note("AUDIO NOCNI answer after power recovery");
                }
            }

            nightDrive.s.transform.position = Ground(frame.Centre, .83f);
            Bed(nightDrive, "night.traction");
            if (nightAudioLevels.Glass > 0) Bed(nightGlass, "night.glass");
        }
        else nightAudioLevels.Step(dt, false, false, false, false, 0, 0, 0);

        nightDrive.s.pitch = nightAudioLevels.Pitch;
        nightDrive.s.spatialBlend = nightAudioLevels.Spatial;
        nightMotorFilter.cutoffFrequency = nightAudioLevels.MotorCutoff;
        nightDrive.gain = nightAudioLevels.Drive;
        nightGlass.gain = nightAudioLevels.Glass;
        if (nightAnswer.s.clip)
        {
            if (!nightAnswer.s.isPlaying) NightStop(nightAnswer);
            else nightAnswer.gain = Zvuk.NightServiceLevels.AnswerGain * duck;
        }

        if (!enabled && nightAudioLevels.Drive == 0) NightStop(nightDrive);
        if (nightAudioLevels.Glass == 0) NightStop(nightGlass);

        void Bed(Voice voice, string name)
        {
            // No Bind() here: late bakes must not restart a cancelled scene.
            if (voice.s.clip) return;
            var clip = Clip(name);
            if (!clip) return;
            voice.s.clip = clip;
            voice.s.Play();
        }
    }
}
