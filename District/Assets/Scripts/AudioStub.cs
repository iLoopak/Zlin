// Temporary stand-in for the Zvuk synthesis library. Removed when Assets/Scripts/Audio lands.
namespace Zvuk {
    public sealed class Pcm {
        public string Name; public int Rate; public int Channels;
        public float[] Data; public bool Loop;
        public float RefRpm;
    }
    public static class Forge {
        public const int Rate=44100;
        public static string[] All()=>new string[0];
        public static Pcm Make(string name)=>throw new System.ArgumentException(name);
    }
}
