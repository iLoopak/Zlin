using System;
using System.Collections.Generic;

namespace Zlin.Story
{
    // Ranní, 1.1 • a short playable cut of Narrative/05-Script-Ranni.md.
    // No Unity references. Stops and the counter are owned by District, not a second map.
    internal sealed class Ranni
    {
        internal enum Leg { Free, Coffee, Pickup, Site, Home, Closing }
        internal enum Handoff { Pending, FirstStop, NextStop, Missed }
        internal readonly struct Page
        {
            public readonly string speaker, text;
            public readonly bool offer;
            public Page(string speaker, string text, bool offer = false)
            {
                this.speaker = speaker;
                this.text = text;
                this.offer = offer;
            }
        }

        readonly Queue<Page> pages = new();
        public Leg Goal { get; private set; }
        public Handoff Coffee { get; private set; }
        public bool Active => Goal != Leg.Free;
        public bool Completed { get; private set; }
        public bool Talking => pages.Count != 0;
        public bool FinalCard => Goal == Leg.Closing && pages.Count == 1;
        public Page Current => pages.Peek();
        public bool Choosing => Talking && Current.offer;
        public bool ReadRecipe { get; private set; }
        public bool ReadBoard { get; private set; }
        public bool? TookEnvelope { get; private set; }
        public bool SecondStop { get; private set; }
        public bool DoorsOpen { get; private set; }
        public float Waiting { get; private set; }
        public float CoffeeLeft { get; private set; }
        public int Tip => CoffeeLeft < 50 ? 180 : 360;

        void Say(string speaker, string line) => pages.Enqueue(new Page(speaker, line));

        public void Start(bool alreadyPastFirstStop = false)
        {
            if (Active) return;
            Completed = false;
            Goal = Leg.Coffee;
            Coffee = Handoff.Pending;
            ReadRecipe = ReadBoard = DoorsOpen = false;
            SecondStop = alreadyPastFirstStop;
            Waiting = 0;
            CoffeeLeft = 100;
            TookEnvelope = null;
            Say("PATRIK   /   HLASOVKA", "Těch šest stovek za odvoz ti dneska vrátím. Fakt. A promiň.");
            Say("ŽANKA", "A Patrik? Zaplatil?");
            Say("VOJTA", "Omluvou.");
            Say("ŽANKA", "To je jeho měna. Já ji brala šest let.");
            Say("ŽANKA", "Napřed táta. Šestka u Jednadvacítky. Kafe s mlékem, dva cukry a povidlový.");
            Say("VOJTA", "Cukr mu doktor zakázal.");
            Say("ŽANKA", "Doktor nejezdí v noci dvanáct hodin po Zlíně. Dva.");
        }

        // The dispatch journal only restores completed choices, never an unfinished scene.
        internal void RestoreCheckpoint(bool completed, bool? envelope, bool recipe, bool board)
        {
            Cancel();
            Completed = completed;
            TookEnvelope = completed ? envelope : null;
            ReadRecipe = completed && recipe;
            ReadBoard = completed && board;
        }

        public void Cancel()
        {
            pages.Clear();
            DoorsOpen = false;
            Goal = Leg.Free;
        }

        public void Next()
        {
            if (!Talking || Choosing) return; // A buffered E can never accept money.
            pages.Dequeue();
            if (!Talking && Goal == Leg.Closing) { Completed = true; Goal = Leg.Free; }
        }

        public void Skip()
        {
            while (Talking && !Choosing) Next();
        }

        // The real line 6 can be held up by traffic. Do not reset the bus, warp the hero
        // or strand the player: he gets the missed-call version if it never arrives.
        public void WatchBus(float seconds, bool doorsOpen)
        {
            if (Talking || Goal != Leg.Coffee) return;
            Waiting += seconds;
            if (DoorsOpen && !doorsOpen)
            {
                if (SecondStop) MissBus();
                else { SecondStop = true; Waiting = 0; }
            }
            else if (!doorsOpen && Waiting >= 55) MissBus();
            DoorsOpen = doorsOpen;
        }

        public void MissBus()
        {
            if (Talking || Goal != Leg.Coffee) return;
            Coffee = Handoff.Missed;
            Goal = Leg.Pickup;
            DoorsOpen = false;
            // Play the message at the counter; never interrupt someone at the wheel.
        }

        public void HandOver()
        {
            if (Talking || Goal != Leg.Coffee || !DoorsOpen) return;
            Goal = Leg.Pickup;
            Coffee = SecondStop ? Handoff.NextStop : Handoff.FirstStop;
            DoorsOpen = false;
            if (SecondStop)
                Say("JINDRA", "Ty mě honíš? Mě? Já mám osmnáct metrů a kloub.");
            else
            {
                Say("JINDRA", "Dobré ráno, jízdenky si připravte. Máš zpoždění.");
                Say("VOJTA", "Ty máš zpoždění. Já jsem tu na čas.");
                Say("JINDRA", "Já mám jízdní řád. Ty máš jenom hodinky.");
                Say("JINDRA", "Dva cukry.");
                Say("VOJTA", "Ani jeden.");
            }
            Say("JINDRA", "Splátka?");
            Say("VOJTA", "Dneska. Teda dneska večer.");
            Say("JINDRA", "Ve čtvrtek mám narozeniny. Kmotra volala, že něco pošle. Tak ať… nic. Ať nic.");
            Say("CESTUJÍCÍ", "Pane řidič, my tady nejsme na rodinné sešlosti!");
            Say("JINDRA   /   ROZHLAS", "Vážení cestující, rodinná sešlost končí. Příští zastávka: pracovní pondělí.");
        }

        public void Examine()
        {
            if (Talking) return;
            if (Goal == Leg.Pickup)
            {
                ReadRecipe = true;
                Say("RECEPT ZA PULTEM", "Mariiny koláče. Tvaroh, povidla, posýpka. Nešetřit máslem. M.");
                Say("VOJTA", "Máma dělala na konci toho M vždycky kličku.");
            }
            else if (Goal == Leg.Site)
            {
                ReadBoard = true;
                Say("TABULE   /   DÍLNA", "1) R.     2) Domov     3) Svahy     4) ZM 17/12");
                Say("VOJTA", "Er. Domov. Svahy. Zní to jako rozpis.");
            }
        }

        public void PickUp()
        {
            if (Talking || Goal != Leg.Pickup) return;
            Goal = Leg.Site;
            if (Coffee == Handoff.Missed)
                Say("JINDRA   /   HLASOVKA", "Kafe sis vypil sám, co? Tak ať ti chutná.");
            Say("ŽANKA", "Čtrnáct kafí, dvacet koláčů. Kontrolní den na Dvacáté. Ať to kmotra dostane vcelku.");
            Say("ŽANKA", "Krabici dej na sedadlo spolujezdce a připoutej ji.");
            Say("VOJTA", "Koláče pásem?");
            Say("ŽANKA", "Jsou to Mariiny koláče. Mají větší práva než Patrik.");
        }

        public void Spill(float amount)
        {
            if (Goal == Leg.Site && !Talking && amount > 0) CoffeeLeft = Math.Max(0, CoffeeLeft - amount);
        }

        public void Deliver()
        {
            if (Talking || Goal != Leg.Site) return;
            Say("BAŘINA   /   DO TELEFONU", "Řekni Šťastnýmu, ať počká. Až po Dušičkách. Lidi si musí nejdřív zapálit svíčky.");
            Say("DAGMAR", CoffeeLeft < 50
                ? "Káva dorazila mokrá. Kristýnko, zapiš to."
                : "Vojtíšku. Postav to sem, na výkres. Ať ty haly vidí, že je někdo krmí.");
            Say("PATRIK   /   LOKTEM PŘEVRHNE KELÍMEK", "Ups. Do levé… levá dvě. Pardon.");
            Say("DAGMAR", "Kdo to byl?");
            Say("VOJTA", "To já. Postavil jsem to na kraj.");
            Say("VOJTA", "Čtrnáct kafí, dvacet koláčů. Tisíc šest set čtyřicet.");
            pages.Enqueue(new Page("DAGMAR   /   DRUHÁ OBÁLKA", "Zbytek pro Žanetu. A tohle na splátku.", true));
        }

        public void Answer(bool take)
        {
            if (!Choosing) return;
            pages.Dequeue();
            TookEnvelope = take;
            Goal = Leg.Home;
            Say("VOJTA", take ? "Děkuju." : "To nejde, kmotro.");
            Say("DAGMAR", take ? "Hodný." : "Hrdý jak tvůj táta. Dobře.");
            Say("VOJTA", "Ještě podpis, prosím.");
            Say("DAGMAR", "Kristýnko. Mám studené ruce.");
            Say("DODACÍ LIST", "Kristýna vezme propisku. Podepíše se za kmotru, ani se na ni nepodívá.");
            Say("DAGMAR", "Vojto. Já potřebuju řidiče. Někoho, kdo nikomu neřekne, kam jsem jela.");
            Say("VOJTA", "Já jezdím sám na sebe.");
            Say("DAGMAR", "Já vím. Proto tě chci.");
            Say("DAGMAR", "Na čtvrtek nechám u Kristýny něco pro Jindru. Ať to má od tebe. Od tebe si to vezme.");
            Say("PATRIK   /   OBÁLKA S LOGEM MODUL", "Šest stovek. Vrácený. Jak jsem slíbil.");
            Say("VOJTA", "Takže mi to platí tvoje máma.");
            Say("PATRIK", "Ve Zlíně ti všechno platí moje máma, Vojto. Akorát to nevíš.");
        }

        public void Settle()
        {
            if (Talking || Goal != Leg.Home) return;
            Goal = Leg.Closing;
            Say("ŽANKA", "Rozlil?");
            Say("VOJTA", "Patrik.");
            Say("ŽANKA", "A kdo to byl?");
            Say("VOJTA", "Já.");
            Say("ŽANKA", TookEnvelope == true
                ? "Samozřejmě. Tu malou obálku dej rovnou do sklenice."
                : "Samozřejmě. Byla tady paní Přikrylová. Máš to ve sklenici.");
            Say("BANKA   /   SMS", "Inkaso 8 400 Kč pro REVA neproběhlo. Nedostatek prostředků. Další pokus 2. 11.");
            Say("ŽANKA", "Kolik ti chybí?");
            Say("VOJTA", "Skoro všechno.");
            Say("ŽANKA", "Tak jezdi.");
            Say("BÍLÝ KŮŇ   /   RANNÍ", $"Spropitné {Tip} Kč. Stopy: {(ReadRecipe ? 1 : 0) + (ReadBoard ? 1 : 0)} / 2. Ranní směna končí.");
        }
    }
}
