using System;
using System.Collections.Generic;

namespace Zlin.Story
{
    internal sealed class Nocni
    {
        public enum Beat { Off, Stop, Rear, Cab, Ask, Coast, Test, Out, Door, Handoff, Final }
        public enum Memory { None, Height, Picture }
        public enum Receipt { None, AtAtlas, ThroughIva }
        public enum Tap { Ignored, Early, Read }
        public readonly struct Page
        {
            public readonly string who, text;
            public Page(string who, string text) { this.who = who; this.text = text; }
        }

        readonly Queue<Page> pages = new();
        public Beat Stage { get; private set; }
        public bool Active => Stage != Beat.Off;
        public bool Aboard => Stage >= Beat.Rear && Stage <= Beat.Door;
        public bool Speaking => pages.Count > 0;
        public Page Current => Speaking ? pages.Peek() : default;
        public bool Deciding => Stage == Beat.Ask || Stage == Beat.Handoff;
        public bool HasCopy { get; private set; }
        public Memory Approach { get; private set; }
        public Receipt Handover { get; private set; }
        public Receipt LastHandover { get; private set; }
        internal void RestoreChoice(Receipt choice) => LastHandover = choice;
        public int Pulses { get; private set; }
        public int Misses { get; private set; }
        public bool Helped { get; private set; }
        public float Timer { get; private set; }
        public float Needle => Timer % 1.65f / 1.65f;
        public float Left => Pulses == 0 ? .25f : .45f;
        public float Right => Left + .24f;

        void Say(string who, string text) => pages.Enqueue(new Page(who, text));

        public bool Begin(Barumka.Answer rally, Mycka.Recipient firstReader = Mycka.Recipient.None)
        {
            if (Active) return false;
            Approach = Memory.None;
            Handover = Receipt.None;
            HasCopy = Helped = false;
            Pulses = Misses = 0;
            Timer = 0;
            Stage = Beat.Stop;
            Say("24. LISTOPADU   /   01:38", firstReader==Mycka.Recipient.None
                ? "O pár týdnů později. Po noční cestě z myčky čeká Vojta na Jindrův prázdný trolejbus."
                : "Předávací box je zavřený. Potvrzenou kopii veze Vojta Jindrovi.");
            if(firstReader==Mycka.Recipient.Patrik)
                Say("VOJTA", "Patrikovi sem ty desky ukázal jako první. Seděl nad nima a dlouho ani nedýchal.");
            else if(firstReader==Mycka.Recipient.Jindra)
                Say("JINDRA", "Jak jsi říkal do telefonu, že jich je osm… já bych byl radši, kdybys tam našel jenom jednu.");
            Say("VOJTA", "Patrik jel za matkou. U Atlasu mám auto od MODULu. Já potřebuju mluvit s tebou, tati.");
            if (rally == Barumka.Answer.Call) Say("VOJTA", "Patrik mi v tom létě konečně řekl pravdu. I ty mi ji můžeš říct.");
            if (rally == Barumka.Answer.Text) Say("VOJTA", "Patrik mi poslal jednu starou fotku. Začínám si myslet, že se na stejný věci díváme každý jinak.");
            Say("JINDRA", "Služební. Nevozím.");
            Say("VOJTA", "Já vím. Já taky ne.");
            return true;
        }

        public bool Board()
        {
            if (Stage != Beat.Stop || Speaking) return false;
            Stage = Beat.Rear;
            Say("JINDRA", "Tvoje desky zůstaly vzadu. Vezmi je, než přijedeme k výluce.");
            return true;
        }

        public bool PickUp()
        {
            if (Stage != Beat.Rear || Speaking) return false;
            HasCopy = true;
            Stage = Beat.Cab;
            Say("DÁRKY   /   KOPIE Z MYČKY", "Zapletal J.   29. 10.   40 000. Stejná řádka osm let za sebou.");
            return true;
        }

        public bool AtCab()
        {
            if (Stage != Beat.Cab || Speaking || !HasCopy) return false;
            Stage = Beat.Ask;
            Say("JINDRA", "To je od Šťastného. Ten malý plešatý. Dal mi to podepsat. Peníze byly jako omluva.");
            return true;
        }

        public bool Ask(Memory memory)
        {
            if (Stage != Beat.Ask || Speaking || memory == Memory.None) return false;
            Approach = memory;
            if (memory == Memory.Height)
            {
                Say("VOJTA", "Šťastný měří dva metry. Má hřívu jak kůň. Trénoval mě na hokeji. Ty jsi mě tam vozil, tati.");
                Say("JINDRA", "…Tak jsem se spletl.");
                Say("VOJTA", "Ne. Tys ho vůbec neviděl.");
            }
            else
            {
                Say("VOJTA", "Podívej, tady u mantinelu. Šťastný. Já vedle něj skoro nedosáhnu na rameno.");
                Say("JINDRA", "Ty ses tehdy nechtěl nechat vyfotit. Musel jsem za ním přijít já.");
                Say("VOJTA", "Tak proč teď potřebuješ, aby to byl někdo jiný?");
            }
            Stage = Beat.Coast;
            Say("JINDRA", "Neotevřel jsem je. Ty obálky leží v krabici od bot. Od ní jsem chtěl něco jiného.");
            Say("JINDRA", "Dáša zaplatila mámě poslední rok. Za podpis pod papíry ke staré kotelně.");
            Say("VOJTA", "Mámin rok ve Vídni? Tys mi měl říct, za co jsem podepsal.");
            Say("JINDRA", "Podepsals, že se o ni postaráš. Oni mi tvrdili, že z tebe udělají spolupachatele.");
            Say("JINDRA", "A já tě znám. Kdybys to věděl, rozjel by ses rovnou za ní.");
            Say("VOJTA", "Tak teď nikam nejedeme, tati.");
            return true;
        }

        public bool Outage()
        {
            if (Stage != Beat.Coast || Speaking) return false;
            Stage = Beat.Test;
            Timer = 0;
            Say("JINDRA", "Něco nám vypadlo. Já zůstanu u sebe. Ty mi na kontrolním panelu potvrď, že vidíš obě světla.");
            return true;
        }

        public void Step(float dt)
        {
            if (Stage == Beat.Test && !Speaking && dt > 0) Timer += dt;
        }

        public Tap Signal()
        {
            if (Stage != Beat.Test || Speaking) return Tap.Ignored;
            if (Needle < Left || Needle > Right)
            {
                Misses++;
                return Tap.Early;
            }
            if (++Pulses == 2) Resume();
            else Timer = 0;
            return Tap.Read;
        }

        public bool Assist()
        {
            if (Stage != Beat.Test || Speaking) return false;
            Helped = true;
            Resume();
            return true;
        }

        void Resume()
        {
            Stage = Beat.Out;
            Say("JINDRA", Helped ? "To nic. Počkal jsem na druhou kontrolku. Jedem." : "Obě. Víc sem nepotřeboval.");
            Say("VOJTA", "Chcu, abys to řekl nahlas. Komu sám budeš věřit.");
            Say("JINDRA", "Ale řeknu to celé. I tu Vídeň. Ne jenom kousek, který se někomu hodí.");
            Say("VOJTA", "Celé.");
            Say("KMOTRA   /   SMS", "Pozdravuj tátu. Ať se nenachladí. D.");
            Say("JINDRA", "Ty desky si nech. U Atlasu máš i ty služební věci. Promysli, komu je předáš.");
        }

        public bool Arrive()
        {
            if (Stage != Beat.Out || Speaking) return false;
            Stage = Beat.Door;
            Say("JINDRA   /   HLÁŠENÍ", "Vážení cestující, příští zastávka Atlas. Výluka končí ve čtyři.");
            Say("VOJTA", "Obálky nech v té krabici. Jsou to důkazy.");
            Say("JINDRA", "Ve Zlíně je všecko v krabici od bot.");
            return true;
        }

        public bool Alight()
        {
            if (Stage != Beat.Door || Speaking) return false;
            Stage = Beat.Handoff;
            return true;
        }

        public bool Deliver(Receipt receipt)
        {
            if (Stage != Beat.Handoff || Speaking || receipt == Receipt.None || !HasCopy) return false;
            Handover = receipt;
            Stage = Beat.Final;
            if (receipt == Receipt.AtAtlas)
            {
                Say("VRÁTNÁ   /   PŘEVZETÍ", "Služební karta a klíče převzaty. Telefon i desky si nech. Tady máš kopii potvrzení.");
            }
            else
            {
                Say("IVA   /   SMS", "Polož všechno i s účtenkou na stůl, až přijdeš. Sepíšeme, co je tvoje a co musí zůstat jako doklad.");
            }
            Say("NOČNÍ SLUŽEBNÍ", "Jindra bude mluvit. Kopie stránky DÁRKY zůstává u Vojty.");
            return true;
        }

        public void Next() { if (Speaking) pages.Dequeue(); }
        public void Skip() => pages.Clear();
        public bool Finish()
        {
            if (Stage != Beat.Final || Speaking) return false;
            LastHandover = Handover;
            Cancel();
            return true;
        }
        public void Cancel() { Stage = Beat.Off; pages.Clear(); }
    }
}
