using System.Numerics;
using System.Text;
using Zvuk;

static void Require(bool ok, string detail)
{
    if (!ok) throw new InvalidDataException(detail);
    Console.WriteLine("OK " + detail);
}

const float tick = 1f / 90;
Require(CivilianSweep.Try(new Vector2(2, 1), new Vector2(2, 1.1f), Vector2.UnitY, 2.1f, 1f, tick, out var pass) &&
    pass.Near(new Vector2(2.92f, 4), out float near, out var edge) &&
    Math.Abs(edge.X - 2) < .001f && pass.Sharp(near), "a fast, actual sweep sees a nearby walker to the side");
Require(!pass.Near(new Vector2(2, 8), out _, out _) &&
    !pass.Near(new Vector2(5, 2), out _, out _) &&
    !pass.Near(new Vector2(2, 0), out _, out _), "far, parallel but widely separated, and already behind are quiet");
Require(!CivilianSweep.Try(Vector2.Zero, new Vector2(.024f, 0), Vector2.UnitX, 2.1f, 1f, tick, out _) &&
    !CivilianSweep.Try(Vector2.Zero, Vector2.Zero, Vector2.UnitX, 2.1f, 1f, tick, out _) &&
    !CivilianSweep.Try(Vector2.Zero, new Vector2(31, 1), Vector2.UnitX, 2.1f, 1f, tick, out _),
    "crawl, motionless throttle and test/reload warp are not passes");
Require(CivilianSweep.Try(Vector2.Zero, new Vector2(0, -.065f), Vector2.UnitY, 2.1f, 1f, tick, out var reverse) &&
    reverse.Near(new Vector2(1.05f, -2.2f), out float score, out _) && !reverse.Sharp(score),
    "the measured reverse direction works without magic forward cast");

var rgba = new byte[4 * 39 * 6];
int[] marks = { 137, 54, 54, 56, 80, 16 };
for (int y = 0; y < 6; y++)
    for (int x = 0; x < 39; x++) rgba[4 * (39 * y + x)] = (byte)marks[y];
var map = new CivilianPavement(rgba, 39, 6);
rgba.AsSpan().Clear();
Require(map.At(38.9f, 1.1f) && map.At(0, 2) && map.At(32.4f, 2.1f) &&
    !map.At(2, 0) && !map.At(11, 3) && !map.At(28, 4) && !map.At(20, 5) &&
    !map.At(-.09f, 2) && !map.At(39, 2) && !map.At(float.NaN, 2),
    "owns only public pavement across word boundaries; road, parking and unknown never qualify");

var gate = new CivilianCallGate();
Require(!gate.Paved(.21f, true) && !gate.Paved(.19f, true) && gate.Paved(.09f, true),
    "arm after just under half a metre of contiguous centre-line travel");
Require(!gate.Paved(.02f, false) && !gate.Paved(.30f, true), "going back onto the road disarms even if a tyre overlaps the kerb");
Require(gate.Ready(1, true), "first valid approach");
gate.Spoken(1);
Require(!gate.Ready(1.1f, true) && !gate.Ready(1.4f, true), "shared cooldown spans repeated contacts");
bool repeat = false;
for (int i = 0; i < 80; i++) repeat |= gate.Ready(1.5f + .1f * i, true);
Require(!repeat, "one voice per continuous close episode even after the global timer");
Require(!gate.Ready(10, false) && gate.Ready(10.1f, true), "a separated new encounter re-arms");
gate.Spoken(10.1f);
gate.Suspend();
Require(!gate.Ready(10.2f, true) && !gate.Paved(.31f, true), "a cut or menu drops the live pass but does not bypass voice cooldown");

int[] nearLines = { 0, 1, 2, 3, 4, 5 };
int[] sharpLines = { 6, 7, 8, 9 };
var replay = new CivilianCallGate();
gate = new CivilianCallGate();
var heard = new HashSet<int>();
int last = -1;
bool varied = true;
for (int i = 0; i < 240; i++)
{
    int[] pool = i % 11 < 3 ? sharpLines : nearLines;
    int a = gate.Choose(pool);
    varied &= pool.Contains(a) && last != a && a == replay.Choose(pool);
    heard.Add(a); last = a;
}
Require(varied && heard.Count == 10, "all indexed lines reachable, deterministic and no immediate repetition");

string bank = args.Length > 0 ? args[0] : "District/Assets/Resources/CivilianVoice";
var records = File.ReadLines(Path.Combine(bank, "Lines.txt"), Encoding.UTF8)
    .Where(row => row.Length > 0 && !row.StartsWith('#')).Select(r => r.Split('\t')).ToArray();
Require(records.Length == 10 && records.All(r => r.Length == 3 && r[2].Length > 3) &&
    records.Select(r => r[0]).Distinct().Count() == 10 && records.Count(r => r[1] == "near") == 6 &&
    records.Count(r => r[1] == "close") == 4, "cue sheet stable IDs and two energy registers");
long total = 0;
foreach (var entry in records)
{
    string path = Path.Combine(bank, entry[0] + ".wav");
    using var file = new BinaryReader(File.OpenRead(path));
    bool wav = Encoding.ASCII.GetString(file.ReadBytes(4)) == "RIFF";
    var riffSize = file.ReadUInt32();
    wav &= Encoding.ASCII.GetString(file.ReadBytes(8)) == "WAVEfmt " &&
        file.ReadUInt32() == 16 && file.ReadUInt16() == 1 && file.ReadUInt16() == 1 &&
        file.ReadUInt32() == 22050 && file.ReadUInt32() == 44100 &&
        file.ReadUInt16() == 2 && file.ReadUInt16() == 16 &&
        Encoding.ASCII.GetString(file.ReadBytes(4)) == "data";
    var bytes = file.ReadUInt32();
    Require(wav && bytes >= 36000 && bytes < 120000 && riffSize + 8 == file.BaseStream.Length &&
        44 + bytes == file.BaseStream.Length, entry[0] + " short mono PCM, correct format");
    short first = file.ReadInt16(), tail = first;
    int peak = Math.Abs((int)first);
    double energy = first * (double)first;
    while (file.BaseStream.Position < file.BaseStream.Length)
    {
        tail = file.ReadInt16();
        peak = Math.Max(peak, Math.Abs((int)tail));
        energy += (double)tail * tail;
    }
    Require(first == 0 && tail == 0 && peak >= 1000 && peak <= 9900 &&
        energy / (bytes / 2) > 160000, entry[0] + " audible, uncut ends, headroom over 10 dB");
    total += bytes;
}
Require(total < 850000, $"ten uncompressed short phrases total {total} B");
Console.WriteLine("VOICE LAB PASS");
