using System;
using System.Collections.Generic;

// Procedural audio for Zlín. Every clip is synthesised from code at load time:
// no samples, no external services. See Audio.md in the repository root.
namespace Zvuk
{
    /// <summary>One rendered clip: interleaved float PCM in [-1, 1].</summary>
    public sealed class Pcm
    {
        public string Name;
        public int Rate;
        public int Channels;   // 1 or 2, interleaved
        public float[] Data;
        public bool Loop;
        public float RefRpm;   // engines: rpm the loop represents (pitch = rpm / RefRpm); 0 otherwise
    }

    public static partial class Forge
    {
        public const int Rate = 44100;

        static readonly ContactTone[] StreetMaterials = { ContactTone.Timber, ContactTone.Bin, ContactTone.Masonry };
        static readonly string[] Names = ListNames();

        /// <summary>Every clip name, in suggested load priority (ambience and steps first, music last).</summary>
        public static string[] All() { return (string[])Names.Clone(); }

        /// <summary>Render one clip. Deterministic and thread-safe; throws ArgumentException for unknown names.</summary>
        public static Pcm Make(string name)
        {
            if (name == null) throw new ArgumentException("Clip name is null.", nameof(name));
            Pcm p = Build(name);
            if (p == null) throw new ArgumentException("Unknown clip: " + name, nameof(name));
            return p;
        }

        static string[] ListNames()
        {
            var l = new List<string> { "amb.street", "amb.cafe" };
            for (int i = 0; i < 6; i++) l.Add("step.wet." + i);
            for (int i = 0; i < 6; i++) l.Add("step.tile." + i);
            l.Add("amb.drips");
            l.Add("engine.compact.idle"); l.Add("engine.compact.load");
            l.Add("engine.estate.idle"); l.Add("engine.estate.load");
            l.Add("tires.wet"); l.Add("tires.slide"); l.Add("traffic.engine");
            l.Add("door.open"); l.Add("door.close.light"); l.Add("door.close.heavy");
            l.Add("engine.start.compact"); l.Add("engine.start.estate"); l.Add("engine.fail");
            for (int i = 0; i < 4; i++) l.Add("impact.minor." + i);
            for (int i = 0; i < 4; i++) l.Add("impact.heavy." + i);
            foreach (var material in StreetMaterials)
                for (int i = 0; i < StreetFoleyMix.ImpactVariants; i++)
                {
                    l.Add(StreetFoleyMix.Family(material, false) + "." + i);
                    l.Add(StreetFoleyMix.Family(material, true) + "." + i);
                }
            for (int i = 0; i < StreetFoleyMix.RubVariants; i++) l.Add(StreetFoleyMix.RubName + "." + i);
            l.Add(StreetFoleyMix.DoorOpen); l.Add(StreetFoleyMix.DoorClose);
            l.Add("handbrake");
            l.Add("seat.rail"); l.Add("seat.motor"); l.Add("seat.spring");
            l.Add("trolley.whine"); l.Add("trolley.chime"); l.Add("trolley.doors");
            l.Add("cafe.espresso");
            for (int i = 0; i < 4; i++) l.Add("cafe.clink." + i);
            l.Add("parcel.pickup"); l.Add("parcel.handoff");
            l.Add("passport.stamp");
            l.Add("ui.tick"); l.Add("ui.confirm");
            l.Add("cue.attention"); l.Add("patrol.chirp"); l.Add("radio.static");
            l.Add("cue.start"); l.Add("cue.done");
            l.Add("radio.night");
            l.Add("rally.pa"); l.Add("rally.tap"); l.Add("rally.palm"); l.Add("rally.memory");
            l.Add("rally.stage"); l.Add("rally.crowd");
            l.Add("rally.pass.0"); l.Add("rally.pass.1");
            l.Add("night.traction"); l.Add("night.glass"); l.Add("night.answer");
            return l.ToArray();
        }

        static Pcm Build(string n)
        {
            switch (n)
            {
                case "amb.street": return AmbStreet(n);
                case "amb.cafe": return AmbCafe(n);
                case "amb.drips": return AmbDrips(n);
                case "engine.compact.idle": return EngineLoop(n, Compact(false), 900f, 2.4);
                case "engine.compact.load": return EngineLoop(n, Compact(true), 3000f, 2.4);
                case "engine.estate.idle": return EngineLoop(n, Estate(false), 800f, 2.4);
                case "engine.estate.load": return EngineLoop(n, Estate(true), 2600f, 2.4);
                case "traffic.engine": return TrafficEngine(n);
                case "tires.wet": return TiresWet(n);
                case "tires.slide": return TiresSlide(n);
                case "door.open": return DoorOpen(n);
                case "door.close.light": return DoorClose(n, false);
                case "door.close.heavy": return DoorClose(n, true);
                case "engine.start.compact": return EngineStart(n, false);
                case "engine.start.estate": return EngineStart(n, true);
                case "engine.fail": return EngineFail(n);
                case "handbrake": return Handbrake(n);
                case "seat.rail": case "seat.motor": case "seat.spring": return Seat(n);
                case "trolley.whine": return TrolleyWhine(n);
                case "trolley.chime": return TrolleyChime(n);
                case "trolley.doors": return TrolleyDoors(n);
                case StreetFoleyMix.DoorOpen: return SlidingTrolley(n, false);
                case StreetFoleyMix.DoorClose: return SlidingTrolley(n, true);
                case "cafe.espresso": return CafeEspresso(n);
                case "parcel.pickup": return ParcelPickup(n);
                case "parcel.handoff": return ParcelHandoff(n);
                case "passport.stamp": return PassportStamp(n);
                case "ui.tick": return UiTick(n);
                case "ui.confirm": return UiConfirm(n);
                case "cue.attention": return CueAttention(n);
                case "patrol.chirp": return PatrolChirp(n);
                case "radio.static": return RadioStatic(n);
                case "cue.start": return CueStart(n);
                case "cue.done": return CueDone(n);
                case "radio.night": return RadioNight(n);
                case "rally.pa": return RallySwitch(n, true);
                case "rally.tap": return RallySwitch(n, false);
                case "rally.palm": return RallyPalm(n);
                case "rally.memory": return RallyMemory(n);
                case "rally.stage": return RallyStage(n);
                case "rally.crowd": return RallyCrowd(n);
                case "rally.pass.0": return RallyPass(n, false);
                case "rally.pass.1": return RallyPass(n, true);
                case "night.traction": return NightDrive(n);
                case "night.glass": return NightGlass(n);
                case "night.answer": return NightAnswer(n);
            }
            int v;
            if (Variant(n, "step.wet.", 6, out v)) return StepWet(n, v);
            if (Variant(n, "step.tile.", 6, out v)) return StepTile(n, v);
            if (Variant(n, "impact.minor.", 4, out v)) return ImpactMinor(n, v);
            if (Variant(n, "impact.heavy.", 4, out v)) return ImpactHeavy(n, v);
            foreach (var material in StreetMaterials)
            {
                if (Variant(n, StreetFoleyMix.Family(material, false) + ".", StreetFoleyMix.ImpactVariants, out v))
                    return StreetContact(n, material, false, v);
                if (Variant(n, StreetFoleyMix.Family(material, true) + ".", StreetFoleyMix.ImpactVariants, out v))
                    return StreetContact(n, material, true, v);
            }
            if (Variant(n, StreetFoleyMix.RubName + ".", StreetFoleyMix.RubVariants, out v)) return StreetRub(n, v);
            if (Variant(n, "cafe.clink.", 4, out v)) return CafeClink(n, v);
            return null;
        }

        static bool Variant(string n, string prefix, int count, out int v)
        {
            v = -1;
            if (n.Length != prefix.Length + 1 || !n.StartsWith(prefix, StringComparison.Ordinal)) return false;
            v = n[prefix.Length] - '0';
            return v >= 0 && v < count;
        }

        // ------------------------------------------------------------------ finishing

        const float ShotPeakDb = -3f;

        /// <summary>Mono one-shot: DC clean, short fades, peak to -3 dBFS (+ trimDb ≤ 0 for variant level spread).</summary>
        static Pcm Shot(string name, float[] x, float trimDb)
        {
            return Finish(name, new[] { x }, trimDb, 0.0015, 0.025);
        }

        static Pcm Shot2(string name, float[] l, float[] r, float trimDb)
        {
            return Finish(name, new[] { l, r }, trimDb, 0.0015, 0.05);
        }

        static Pcm Finish(string name, float[][] ch, float trimDb, double fadeIn, double fadeOut)
        {
            int n = ch[0].Length;
            foreach (var x in ch)
            {
                Dsp.CleanShot(x, 14f);
                Dsp.Fade(x, M.N(fadeIn), Math.Min(n / 3, M.N(fadeOut)));
            }
            float peak = 0f;
            foreach (var x in ch) peak = Math.Max(peak, Dsp.Peak(x));
            float g = peak > 1e-9f ? M.Db(ShotPeakDb + Math.Min(0f, trimDb)) / peak : 0f;
            foreach (var x in ch) Dsp.Scale(x, g);
            return Pack(name, ch, false, 0f);
        }

        /// <summary>
        /// Loop: circular DC clean, RMS to target, then circular look-ahead limiting to the peak ceiling.
        /// maxLimitDb caps how much limiting is allowed; sparse loops end up quieter than the RMS target instead.
        /// </summary>
        static Pcm LoopOut(string name, float[][] ch, float rmsDb, float peakDb, float maxLimitDb, float refRpm, float hpHz = 16f)
        {
            Prof.T(null);
            Dsp.CleanLoop(ch, hpHz);
            Prof.T("clean");
            float ceil = M.Db(peakDb);
            for (int pass = 0; pass < 2; pass++)
            {
                double ss = 0; long cnt = 0; float peak = 0f;
                foreach (var x in ch) { ss += Dsp.SumSq(x); cnt += x.Length; peak = Math.Max(peak, Dsp.Peak(x)); }
                float rms = (float)Math.Sqrt(ss / Math.Max(1, cnt));
                if (rms < 1e-12f) break;
                float g = M.Db(rmsDb) / rms;
                if (pass == 0) g = Math.Min(g, ceil * M.Db(maxLimitDb) / Math.Max(1e-9f, peak));
                else g = Math.Min(Math.Max(g, 1f), M.Db(0.6f));   // gentle make-up after limiting
                foreach (var x in ch) Dsp.Scale(x, g);
                Prof.T("lvl");
                Dsp.Limit(ch, ceil, true);
                Prof.T("limit");
            }
            var pp = Pack(name, ch, true, refRpm);
            Prof.T("pack");
            return pp;
        }

        static Pcm Pack(string name, float[][] ch, bool loop, float refRpm)
        {
            float[] data;
            if (ch.Length == 1) data = ch[0];
            else
            {
                int n = ch[0].Length;
                data = new float[n * 2];
                float[] l = ch[0], r = ch[1];
                for (int i = 0; i < n; i++) { data[2 * i] = l[i]; data[2 * i + 1] = r[i]; }
            }
            return new Pcm { Name = name, Rate = Rate, Channels = ch.Length, Data = data, Loop = loop, RefRpm = refRpm };
        }
    }
}
