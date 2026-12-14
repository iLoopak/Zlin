using System.Collections.Generic;

namespace Zlin.Story
{
    // One authorized inventory handover. Never timed out, no weapon or real machinery controls.
    internal sealed class Kotelna
    {
        public enum Beat { Off, Insert, Intake, Bench, Pick, Carry, Exit }
        public enum Cargo { None, House, Several }
        public enum Lift { Invalid, Miss, Taken }
        public const float InsertLength = 3.65f, Lap = 6.4f, OpenAt = 2.1f, ShutAt = 4.12f;
        public readonly struct Page
        {
            public readonly string who, text;
            public Page(string who, string text) { this.who = who; this.text = text; }
        }

        readonly Queue<Page> pages = new();
        Nocni.Receipt receipt;
        public Beat Stage { get; private set; }
        public Cargo Load { get; private set; }
        public Cargo LastLoad { get; private set; }
        internal void RestoreChoice(Cargo choice) => LastLoad = choice;
        public float InsertTime { get; private set; }
        public float Rail { get; private set; }
        public int Misses { get; private set; }
        public bool Assisted { get; private set; }
        public bool Active => Stage != Beat.Off;
        public bool Intro => Stage == Beat.Insert;
        public bool Talking => pages.Count != 0;
        public Page Current => Talking ? pages.Peek() : default;
        public bool InReach => Rail >= OpenAt && Rail < ShutAt;
        public bool Closed => Stage >= Beat.Pick;
        public bool Holding => Stage is Beat.Bench or Beat.Carry;
        void Say(string who, string text) => pages.Enqueue(new Page(who, text));

        public bool Begin(Nocni.Receipt handover)
        {
            if (Active) return false;
            receipt = handover;
            Stage = Beat.Insert;
            Load = Cargo.None;
            InsertTime = Rail = Misses = 0;
            Assisted = false;
            return true;
        }

        public bool Reveal()
        {
            if (!Intro) return false;
            InsertTime = InsertLength;
            Stage = Beat.Intake;
            if (receipt == Nocni.Receipt.AtAtlas)
                Say("IVA", "To potvrzení od vrátné mám. Klíče a kartu už tady nikdo nebude chtít.");
            else if (receipt == Nocni.Receipt.ThroughIva)
                Say("IVA", "Jak jsme se po noční domluvili: kartu a klíče jsem sepsala a vrátila. Kopii ti nechám v Ranní.");
            else
                Say("IVA", "Po noční s Jindrou máme kopii. Dneska nás pustili na výdejní dvůr pro originály.");
            Say("IVA", "Bílou přepravku vyzvedni, až bude u světla. Já mezitím srovnám evidenci. Za ten pás nemusíš.");
            return true;
        }

        public void Tick(float dt)
        {
            if (dt <= 0) return;
            if (Intro) { InsertTime += dt; if (InsertTime >= InsertLength) Reveal(); }
            else if (Stage == Beat.Intake && !Talking && !Assisted) Rail = (Rail + dt) % Lap;
        }

        public bool HoldTray()
        {
            if (Stage != Beat.Intake || Talking) return false;
            Assisted = true;
            Rail = (OpenAt + ShutAt) * .5f;
            return true;
        }

        public Lift Catch()
        {
            if (Stage != Beat.Intake || Talking) return Lift.Invalid;
            if (!InReach) { Misses++; return Lift.Miss; }
            Stage = Beat.Bench;
            return Lift.Taken;
        }

        public bool HandTray()
        {
            if (Stage != Beat.Bench || Talking) return false;
            Stage = Beat.Pick;
            Say("IVA", "Tyhle originály beru já. Spodní průchod nám právě zavřeli kvůli vodě. Zbývá úzká lávka a široký ochoz kolem.");
            Say("IVA", "Vem ještě jednu bednu. Žlutá je celý jeden dům, zelená má přehledy z více adres. Obě neuneseme.");
            return true;
        }

        public bool Pick(Cargo which)
        {
            if (Stage != Beat.Pick || Talking || which == Cargo.None) return false;
            Load = which;
            Stage = Beat.Carry;
            return true;
        }

        public bool PutBack()
        {
            if (Stage != Beat.Carry || Talking) return false;
            Stage = Beat.Pick;
            Load = Cargo.None;
            return true;
        }

        public bool Deliver()
        {
            if (Stage != Beat.Carry || Talking || Load == Cargo.None) return false;
            Stage = Beat.Exit;
            Say("IVA", Load == Cargo.House ?
                "Máme celý jeden dům. Od první stránky do poslední. Těm lidem můžu odpovědět už dneska." :
                "Tři přehledy, tři adresy, jedno datum. Dám je vedle sebe. Už to nikdo nesvede na jeden špatně založený list.");
            Say("ŽANKA   /   SMS", "V Ranní jsem uvolnila stůl u okna. Přines i moje kafe. K těm papírům si sednu s váma.");
            return true;
        }

        public void Next() { if (Talking) pages.Dequeue(); }
        public void Skip() => pages.Clear();
        public bool Finish()
        {
            if (Stage != Beat.Exit || Talking) return false;
            LastLoad = Load;
            Cancel();
            return true;
        }
        public void Cancel() { Stage = Beat.Off; Load = Cargo.None; pages.Clear(); }
    }
}
