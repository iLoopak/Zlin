using System;
using System.Collections.Generic;

namespace Zlin.Story
{
    internal sealed class Mycka
    {
        public enum Beat { Off, Door, Folder, Align, Proof, Decide, Recipient, Exit }
        public enum Recipient { None, Patrik, Jindra }
        public readonly struct Page
        {
            public readonly string speaker, text;
            public Page(string speaker, string text) { this.speaker = speaker; this.text = text; }
        }

        public const int PaperMask = (1 << 1) | (1 << 4);
        public static string Date(int i) => i switch { 0 => "25. 10. 2019", 1 => "29. 10. 2019", _ => "29. 10. 2021" };
        public static int Marks(int i) => i switch { 0 => (1 << 1) | (1 << 3), 1 => 1 | (1 << 3), _ => (1 << 2) | (1 << 4) };

        readonly Queue<Page> pages = new();
        public Beat Stage { get; private set; }
        public bool Active => Stage != Beat.Off;
        public bool Talking => pages.Count != 0;
        public Page Current => Talking ? pages.Peek() : default;
        public int Candidate { get; private set; }
        public int Offset { get; private set; }
        public int Attempts { get; private set; }
        public int Rubbing => Offset < 0 ? Marks(Candidate) >> -Offset : Marks(Candidate) << Offset;
        public Recipient SendTo { get; private set; }
        public Recipient LastRecipient { get; private set; }
        internal void RestoreChoice(Recipient choice) => LastRecipient = choice;
        public bool HasFolder { get; private set; }
        public bool HasProof { get; private set; }
        public bool Shutters => Stage >= Beat.Proof;
        public bool Comparing { get; private set; }
        public bool Help { get; private set; }

        void Say(string speaker, string text) => pages.Enqueue(new Page(speaker, text));

        public bool Begin(Barumka.Answer rally)
        {
            if (Active) return false;
            SendTo = Recipient.None;
            HasFolder = HasProof = Help = false;
            Comparing = false;
            Candidate = Offset = Attempts = 0;
            Stage = Beat.Door;
            Say("23. LISTOPADU   /   VEČER", "Ve skladu na Svitu čekají záznamy ze zavřené myčky REVA. Správkyně je nechala k nahlédnutí. Iva hlídá předávací protokol.");
            Say("IVA   /   TELEFON", "Ta kniha z první myčky je čistopis. Tady možná leží podklady, podle kterých ji někdo přepsal.");
            Say("IVA   /   TELEFON", "Odnes si ověřenou kopii. Originál zůstane ve složce. A hlavně neber první list, co má stejnej roh.");
            if (rally == Barumka.Answer.Call) Say("VOJTA", "Patrikovi sem minule zavolal. Člověk se víc dozví, když může odpovědět.");
            if (rally == Barumka.Answer.Text) Say("VOJTA", "Patrik mi poslal fotku. Písmo na rubu je stejně důležité jako to, co je na ní.");
            return true;
        }

        public bool Enter()
        {
            if (Stage != Beat.Door || Talking) return false;
            Stage = Beat.Folder;
            Say("IVA   /   TELEFON", "Čistopis je na levém regálu. Vem ho k zelené lampě. Na desce je otlak od listu, který už mezi stránkama není.");
            return true;
        }

        public bool TakeFolder()
        {
            if (Stage != Beat.Folder || Talking) return false;
            Stage = Beat.Align;
            HasFolder = true;
            Say("VOJTA", "Dvě vyražené tečky. Ne na listu, až pod ním. Tuhle přílohu při přepisu někdo vyndal.");
            return true;
        }

        public bool Compare()
        {
            if (Stage != Beat.Align || Talking || Comparing) return false;
            Comparing = true;
            return true;
        }

        public bool Inspect(int candidate)
        {
            if (!Comparing || candidate < 0 || candidate > 2 || Talking) return false;
            Candidate = candidate;
            Offset = 0;
            Help = false;
            return true;
        }

        public void Slide(int direction)
        {
            if (!Comparing || Talking) return;
            Offset = Math.Max(-1, Math.Min(1, Offset + Math.Sign(direction)));
            Help = false;
        }

        public void AskIva()
        {
            if (!Comparing || Talking) return;
            Candidate = 1;
            Offset = 1;
            Help = true;
        }

        public bool Check()
        {
            if (!Comparing || Stage != Beat.Align || Talking) return false;
            if (Rubbing != PaperMask)
            {
                Attempts++;
                return false;
            }
            Comparing = false;
            Stage = Beat.Proof;
            return true;
        }

        public void BackFromTable() => Comparing = false;

        public bool FindProof()
        {
            if (Stage != Beat.Proof || Talking) return false;
            HasProof = true;
            Stage = Beat.Decide;
            Say("DÁRKY   /   PŘÍLOHA", "Zapletal J.   29. 10.   40 000. Stejná řádka osm let za sebou.");
            Say("OPIS PRO P.   /   POZNÁMKA", "Dle D. Pouze Svahy a ZM. Podklad DÁRKY se do čistopisu nepřikládá.");
            Say("VOJTA", "Dvacátého devátého má táta narozeniny. A tu poslední obálku sem mu nesl já.");
            Say("IVA   /   TELEFON", "Tak proto někdo potřeboval, abychom si odvezli čistopis. Ty si nech kopii a řekni to někomu, koho se to týká.");
            return true;
        }

        public bool Choose(Recipient person)
        {
            if (Stage != Beat.Decide || Talking || person == Recipient.None || !HasProof) return false;
            SendTo = person;
            Stage = Beat.Recipient;
            return true;
        }

        public bool Send()
        {
            if (Stage != Beat.Recipient || Talking) return false;
            Stage = Beat.Exit;
            if (SendTo == Recipient.Patrik)
            {
                Say("PATRIK", "To P. na kopii sem já? Ona mi sama řekla, že kniha je celá. A já tomu věřil.");
                Say("VOJTA", "Tady máš kopii se stejným rohem. Před tátou to nebudu číst z telefonu.");
                Say("PATRIK", "Ty běž za ním. Já pojedu za mámou.");
            }
            else
            {
                Say("JINDRA   /   TELEFON", "Ano. Čtyřicet. Kolik jich tam je?");
                Say("VOJTA", "Osm. Jak dlouho sis myslel, že se na ten papír nikdo nepodívá?");
                Say("JINDRA   /   TELEFON", "Ne do telefonu, Vojto. Zastávka u Jednadvacítky, v noci. Šestka. Přivez tu složku.");
            }
            Say("IVA   /   ZÁZNAM", "Originál v inventuře, kopie potvrzená. Dům se nezavírá kvůli tobě. U východu list převezme správkyně.");
            return true;
        }

        public bool Finish()
        {
            if (Stage != Beat.Exit || Talking || SendTo == Recipient.None) return false;
            LastRecipient = SendTo;
            Cancel();
            return true;
        }
        public void Next() { if (Talking) pages.Dequeue(); }
        public void Skip() => pages.Clear();
        public void Cancel() { Stage = Beat.Off; Comparing = false; pages.Clear(); }
    }
}
