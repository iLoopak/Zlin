using System;
using System.Collections.Generic;

namespace Zlin.Story
{
    // A replayable memory. All contacts and spatial gates belong to the live plaza.
    internal sealed class Barumka
    {
        public enum Beat { Off, PickUp, Carry, Fence, Run, Listen, Response, Return }
        public enum Route { None, Crowd, Quiet }
        public enum Answer { None, Call, Text }
        public readonly struct Page
        {
            public readonly string speaker, line;
            public Page(string speaker, string line) { this.speaker = speaker; this.line = line; }
        }

        public const float PassLength = 2.7f, FirstPass = .67f, SecondPass = 4.12f, RunLength = 7.3f;
        readonly Queue<Page> pages = new();
        public Beat Stage { get; private set; }
        public Route Approach { get; private set; }
        public Answer Reply { get; private set; }
        public Answer LastReply { get; private set; }
        internal void RestoreChoice(Answer choice) => LastReply = choice;
        public bool Active => Stage != Beat.Off;
        public bool Talking => pages.Count > 0;
        public Page Current => Talking ? pages.Peek() : default;
        public bool HeldMic => Stage == Beat.Carry;
        public bool HeardPublic { get; private set; }
        public bool HeardPrivate { get; private set; }
        public bool Monitor { get; private set; }
        public bool Danced { get; private set; }
        public float Elapsed { get; private set; }
        public float ReadLength { get; private set; }
        public int Pass => Stage != Beat.Run ? -1 :
            Elapsed >= SecondPass && Elapsed < SecondPass + PassLength ? 1 :
            Elapsed >= FirstPass && Elapsed < FirstPass + PassLength ? 0 : -1;
        public float PassTime => Pass < 0 ? 0 : Elapsed - (Pass == 0 ? FirstPass : SecondPass);
        void Say(string speaker, string line) => pages.Enqueue(new Page(speaker, line));

        public bool Begin(bool programme)
        {
            if (Active) return false;
            Approach = Route.None;
            Reply = Answer.None;
            Danced = Monitor = HeardPublic = HeardPrivate = false;
            Elapsed = ReadLength = 0;
            Stage = Beat.PickUp;
            Say("PROGRAM   /   14. SRPNA", "Náměstí Míru. Poslední ukázkové jízdy mezi podpisovkou a večerní zkouškou.");
            if (programme) Say("VOJTA", "Nahlas až po mostě. Tady to tenkrát začalo.");
            Say("ŽANKA", "Vojto, zbyl po tobě mikrofon. Kluk od rádia čeká na druhé straně stánků.");
            Say("VOJTA", "Já dneska nic do rádia říkat nebudu.");
            Say("ŽANKA", "Dobrý. Tak ho stačí odnést.");
            return true;
        }

        public bool TakeMic()
        {
            if (Stage != Beat.PickUp || Talking) return false;
            Stage = Beat.Carry;
            return true;
        }

        public bool Dance()
        {
            if (Stage != Beat.Carry || Talking || Danced) return false;
            Danced = true;
            Say("ŽANKA", "Půjdeš na jeden refrén? Já vedu.");
            Say("VOJTA", "Jeden. Než se sem donesou motory.");
            Say("ŽANKA", "Když přehluší hudbu, dám ti rytmus do dlaně.");
            ReadLength = 2.25f; // uninterrupted local gesture, not a scored dance
            return true;
        }

        public bool Deliver(Route route)
        {
            if (Stage != Beat.Carry || Talking || ReadLength > 0 || route == Route.None) return false;
            Approach = route;
            Stage = Beat.Fence;
            if (route == Route.Crowd)
            {
                Say("RÁDIO DŘEVNICE", "Dík! Při průjezdu tenhle mikrofon schválně stáhnu. Vítr do něj dneska řeže.");
                Say("VOJTA", "A pak se všichni diví, že v rádiu slyší jen motory.");
            }
            else
            {
                Say("ZVUKAŘKA", "Tudy se dá slyšet i druhá stopa. Tahle páčka je odposlech, ne vysílání.");
                Say("VOJTA", "Takže to, co slyším já, ven vůbec nejde.");
            }
            Say("PATRIK", "Až to uvidíš jet, zkus si vzpomenout, kdy sme spolu jeli naposled.");
            return true;
        }

        public bool Watch()
        {
            if (Stage != Beat.Fence || Talking) return false;
            Elapsed = 0;
            Stage = Beat.Run;
            return true;
        }

        public void Step(float dt)
        {
            if (Talking || !(dt > 0)) return;
            ReadLength = Math.Max(0, ReadLength - dt);
            if (Stage != Beat.Run) return;
            Elapsed += dt;
            if (Elapsed < RunLength) return;
            Elapsed = RunLength;
            Stage = Beat.Listen;
            Monitor = Approach == Route.Quiet;
            Say("RÁDIO DŘEVNICE", "Vítr zvedl plachtu. Do vysílání se Patrik nevešel. Jestli chceš, přepni si stopy tady na pultu.");
        }

        public bool Listen(bool near)
        {
            if (Stage != Beat.Listen || Talking) return false;
            Monitor = near;
            if (near)
            {
                HeardPrivate = true;
                Say("PATRIK   /   ODPOSLECH", "V tom Kudlově sem ti přečetl ten řádek pod tím. Já sem pak na tiskovce seděl vedle tebe.");
                Say("PATRIK   /   ODPOSLECH", "A tys řekl, žes to přehnal. Eště sem ti přikývl. To mě sere nejvíc.");
                Say("PATRIK   /   ODPOSLECH", "Tohle je pro tebe. Ne do rádia.");
            }
            else
            {
                HeardPublic = true;
                Say("VEŘEJNÝ PŘENOS", "„Vojto…“ [Nárazy větru, průjezd auta, potlesk. Zbytek věty ve vysílání chybí.]");
            }
            return true;
        }

        public bool Compare()
        {
            if (Stage != Beat.Listen || Talking || !HeardPublic || !HeardPrivate) return false;
            Monitor = false;
            Stage = Beat.Response;
            return true;
        }

        public bool Respond(Answer reply)
        {
            if (Stage != Beat.Response || Talking || reply == Answer.None) return false;
            Reply = reply;
            Stage = Beat.Return;
            if (reply == Answer.Call)
            {
                Say("VOJTA   /   TELEFON", "Nech to tak, jak jsi to řekl.");
                Say("PATRIK   /   TELEFON", "Bál sem se, že ti z toho zůstane jen ten motor.");
                Say("VOJTA   /   TELEFON", "Slyšel sem tě. Celýho.");
            }
            else
            {
                Say("VOJTA   /   SMS", "Slyšel sem. Zítra tě vyzvednu.");
                Say("PATRIK   /   SMS", "[Fotka dvou kluků v příliš velkých kombinézách. Na rubu: Patrikovi. Ať se mu konečně někdo podepíše.]");
            }
            return true;
        }

        public void Next() { if (Talking) pages.Dequeue(); }
        public void Skip() => pages.Clear();
        public bool Finish()
        {
            if (Stage != Beat.Return || Talking) return false;
            LastReply = Reply;
            Close();
            return true;
        }
        public void Close()
        {
            pages.Clear();
            Stage = Beat.Off;
            Monitor = false;
            ReadLength = 0;
        }
    }
}
