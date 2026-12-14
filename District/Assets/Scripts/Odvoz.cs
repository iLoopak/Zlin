using System;
using System.Collections.Generic;

namespace Zlin.Story
{
    // A playable short cut of 08-Script-Odvoz. No transforms, keys or frame clock here.
    // Trip advances only after handing over the keys. A wreck never replays a paid fare.
    internal sealed class Odvoz
    {
        internal enum Leg { Free, Meet, Board, Seat, Road, Keys, Exchange, Witness, Proof, Receipt, Wreck }
        internal enum Client { Vlasta, Barina, Patrik }
        internal readonly struct Page
        {
            public readonly string speaker, text;
            public readonly bool question;
            public Page(string speaker, string text, bool question = false)
            {
                this.speaker = speaker;
                this.text = text;
                this.question = question;
            }
        }

        readonly Queue<Page> pages = new();
        public Leg Goal { get; private set; }
        public Client Rider { get; private set; }
        public bool Active => Goal != Leg.Free;
        public bool Talking => pages.Count != 0;
        public Page Current => pages.Peek();
        public bool Choosing => Talking && Current.question;
        public bool FinalCard => Goal == Leg.Receipt && pages.Count == 1;
        public bool CanDrive => Goal == Leg.Road && !Talking;
        public bool NeedsRest { get; private set; }
        public bool StoppedForVlasta { get; private set; }
        public bool ReturnedSeat { get; private set; }
        public bool SawProgramme { get; private set; }
        public bool? Introduced { get; private set; }
        public bool? CoffeeTogether { get; private set; }
        public bool Invitation => Choosing && Rider == Client.Vlasta;
        public bool Settled { get; private set; }
        public int VlastaFare { get; private set; }
        public int BarinaFare { get; private set; }
        public int Paid => VlastaFare + BarinaFare;
        public float Comfort { get; private set; }
        public float Metres { get; private set; }
        public float Rest { get; private set; }
        public float Tail { get; private set; }
        public int Notch { get; private set; }
        bool rested;
        public bool WantsRest => CanDrive && Rider == Client.Vlasta && Metres >= 25 && Metres < 85 && !rested;
        public bool CanStop => CanDrive && !NeedsRest && Tail <= 0;
        public const int Driver = 2;
        public int Original => Rider == Client.Vlasta ? 0 : Rider == Client.Barina ? 3 : Driver;

        void Say(string speaker, string line) => pages.Enqueue(new Page(speaker, line));

        public void Start(bool? envelope = null, bool fromParking = false)
        {
            if (Active) return;
            StoppedForVlasta = ReturnedSeat = Settled = SawProgramme = false;
            VlastaFare = BarinaFare = 0;
            Introduced = CoffeeTogether = null;
            Dispatch(Client.Vlasta);
            string zanka = fromParking ? "ŽANKA   /   TELEFON" : "ŽANKA";
            if (envelope.HasValue)
                Say(zanka, envelope.Value ? "Tu obálku sem schovala. Něco bysme si taky mohli vydělat sami."
                    : "Kmotra se ptala, jestli sis to s tou obálkou nerozmyslel. Řekla sem, že máš práci.");
            Say(zanka, fromParking ? "Na parkovišti máš paní po křtinách. Volala třikrát." : "Venku máš paní. Po křtinách. Volala třikrát.");
            Say("VOJTA", "Je tak opilá?");
            Say(zanka, "Poprvé objednala odvoz. Podruhé si ověřila, jestli nemáš na gatích vzadu nýty.");
            Say("VOJTA", "A potřetí?");
            Say(zanka, "Že na ty nýty kdyžtak má deku.");
            pages.Enqueue(new Page(zanka, "Zítra mám volno. Nechceš na kafe? Někam, kde ho nevařím já.", true));
        }

        internal void RestoreCheckpoint(bool settled, bool programme)
        {
            Cancel();
            Settled = settled;
            SawProgramme = settled && programme;
        }

        void Dispatch(Client rider)
        {
            Rider = rider;
            Goal = Leg.Meet;
            Notch = Original;
            Metres = Rest = 0;
            Comfort = 100;
            Tail = rider == Client.Patrik ? 1 : 0;
            rested = NeedsRest = false;
        }

        public void Cancel()
        {
            pages.Clear();
            Goal = Leg.Free;
        }

        public void Next()
        {
            // Held E, skip and opening the map never decide a phone response.
            if (!Talking || Choosing) return;
            pages.Dequeue();
            if (!Talking && Goal == Leg.Receipt) Goal = Leg.Free;
        }

        public void Skip()
        {
            while (Talking && !Choosing && !FinalCard) Next();
        }

        public void Meet()
        {
            if (Talking || Goal != Leg.Meet) return;
            Goal = Leg.Board;
            switch (Rider)
            {
                case Client.Vlasta:
                    Say("VLASTA", "Vy jste od Zapletalů?");
                    Say("VOJTA", "Přímo.");
                    Say("VLASTA", "Tak mi nebudete vykládat, že je to veterán. V úterý s tím jezdím na nákup.");
                    Say("VOJTA", "Dneska je úterý.");
                    Say("VLASTA", "Tož nekřtíme každý týden.");
                    break;
                case Client.Barina:
                    Say("BAŘINA", "Já si jenom vytahoval sako.");
                    Say("VOJTA", "Máte ho na sobě.");
                    Say("BAŘINA", "No vidíte. To je jednička. Vy si dejte dvojku. Dvojka je můj řidič.");
                    Say("VOJTA", "A kde ho máte?");
                    Say("BAŘINA", "Volno má. Šak zítra je svátek.");
                    break;
                default:
                    Say("PATRIK   /   TELEFON", "Čau, nemáš jako náhodou cestu kolem?");
                    Say("VOJTA", "Mám.");
                    break;
            }
        }

        public bool ReadProgramme()
        {
            if (Talking || Rider != Client.Patrik || Goal != Leg.Meet || SawProgramme) return false;
            SawProgramme = true;
            Say("PROGRAM   /   14. SRPNA", "Barumka. Náměstí Míru. Na rubu je Patrikovým písmem: „Nahlas až po mostě.“");
            Say("VOJTA", "To sem tě neslyšel přes ty motory.");
            Say("PATRIK", "Ne. Já to tenkrát do toho mikrofonu fakt řekl.");
            return true;
        }

        public void Board()
        {
            if (Talking) return;
            if (Goal == Leg.Witness)
            {
                Goal = Leg.Proof;
                return;
            }
            if (Goal != Leg.Board) return;
            // Patrik has already put it exactly where Vojta likes it. No click, no prompt.
            Goal = Notch == Driver ? Leg.Road : Leg.Seat;
            if (Rider != Client.Patrik) return;
            Say("VOJTA", "Kdy sis to pro mě nachystal?");
            Say("PATRIK", "Co?");
            Say("VOJTA", "Sedačku.");
            Say("PATRIK", "Před zápasem. Ale fakt sem myslel, že vyhrajem.");
            Say("PATRIK", "Tys měl svatbu? Tady máš dort.");
            Say("VOJTA", "Křtiny.");
            Say("PATRIK", "Ty seš rychlej.");
            Say("PATRIK", "Vojto. To v zrcátku je REVA.");
            Say("VOJTA", "Kolik?");
            Say("PATRIK", "Teď na silnici jedno.");
            Say("VOJTA", "Já se neptám na auta.");
        }

        public void Adjust()
        {
            if (Talking || Goal != Leg.Seat) return;
            Notch = Rider == Client.Vlasta ? Notch + 1 : Driver;
            if (Notch == Driver) Goal = Leg.Road;
        }

        // Continuous driving, no modal pages while moving. A second hard turn can't
        // force another stop once a passenger has recovered. Don't reward wheelspin.
        public void Drive(float dt, float moved, bool stationary, float shock)
        {
            if (!CanDrive || dt <= 0) return;
            Metres += Math.Max(0, moved);
            Comfort = Math.Max(0, Comfort - Math.Max(0, shock));
            if (Rider == Client.Patrik)
            {
                // A short, abstract pursuit in the mirror. Opens up between bends;
                // impacts bring the headlights close again, but can't undo escape.
                if (Tail > 0 && Metres >= 12)
                    Tail = Math.Min(1, Math.Max(0, Tail + Math.Max(0, shock) * .006f - Math.Max(0, moved) / 58f));
                return;
            }
            if (rested) return;
            if (Comfort <= 50) NeedsRest = true;
            Rest = stationary && (WantsRest || NeedsRest) ? Rest + dt : 0;
            if (Rest < 1.5f) return;
            rested = true;
            StoppedForVlasta |= Rider == Client.Vlasta && !NeedsRest;
            NeedsRest = false;
        }

        public void Park()
        {
            if (!CanStop) return;
            Goal = Leg.Keys;
            switch (Rider)
            {
                case Client.Vlasta:
                    Say("VLASTA", "Tam, pod tou zářivkou, sem měla stůl.");
                    Say("VOJTA", "Máma tu dělala.");
                    Say("VLASTA", "Šak já vím, čí jste. Já sem vaší mamince psala výpověď.");
                    Say("VLASTA", "V dvaadevadesátém. Já měla stroj. Dáša měla seznam a musela jim to říct.");
                    Say("VOJTA", "Která Dáša?");
                    Say("VLASTA", "Dášenka tehdy četla jména a brečela. Pak už nikdy nebrečela.");
                    if (StoppedForVlasta)
                    {
                        Say("VLASTA", "Já sem jí pak chtěla pomoct. Že přečtu tu druhou půlku.");
                        Say("VOJTA", "A?");
                        Say("VLASTA", "Já už tu druhou půlku znala nazpaměť. Tak sem radši seděla.");
                    }
                    break;
                case Client.Barina:
                    Say("BAŘINA   /   TELEFON", "Jedu. Ne, jsem sám.");
                    Say("BAŘINA   /   TELEFON", "Jenom řidič.");
                    pages.Enqueue(new Page("BAŘINA   /   TELEFON", "Ne. Ty mi řekni jednu věc. Ten Zapletal… Umí držet hubu?", true));
                    break;
                default:
                    Say("PATRIK", "Já sem ti chtěl zavolat hned. Akorát sem nevěděl, jestli to eště zvedneš.");
                    Say("VOJTA", "To kdybych nechtěl, tak tam nejedu.");
                    Say("PATRIK", "Ty užs tam byl.");
                    Say("PATRIK", "Pusť mě za to. Posledních pár metrů si dám sám.");
                    Say("VOJTA", "Proč?");
                    Say("PATRIK", "Ať aspoň jednou vidí, že sem dojel sám.");
                    break;
            }
        }

        public void Reply(bool first)
        {
            if (!Choosing) return;
            bool invitation = Invitation;
            pages.Dequeue();
            if (invitation)
            {
                CoffeeTogether = first;
                Say("VOJTA", first ? "Jako rande?" : "Jako kamarádi, jo?");
                if (first)
                {
                    Say("ŽANKA", "No. Na rozvoz bych ti dala adresu.");
                    Say("VOJTA", "Já si celou dobu říkal, jestli se takhle díváš na každého.");
                    Say("ŽANKA", "Na každého ne. A teď už se můžeš dívat taky.");
                }
                else Say("ŽANKA", "Jo. A platíš každopádně ty.");
                return;
            }
            Introduced = first;
            if (first)
            {
                Say("VOJTA", "Zapletal. Těší mě.");
                Say("BAŘINA", "Já vím, pane Zapletal. Já si vás přece objednal.");
            }
            else Say("BAŘINA   /   TELEFON", "No já myslím, že umí.");
            Say("BAŘINA   /   TELEFON", "Až padne Šťastný, půjde to samo.");
        }

        public void Restore()
        {
            if (Goal != Leg.Keys || Talking || Rider == Client.Patrik) return;
            Notch = Original;
            if (Rider == Client.Vlasta) ReturnedSeat = true;
        }

        public bool CanLeave => Goal == Leg.Keys && !Talking && (Rider != Client.Barina || Notch == Original);
        public void Leave()
        {
            if (!CanLeave) return;
            switch (Rider)
            {
                case Client.Vlasta:
                    VlastaFare = Comfort >= 75 ? 380 : 300;
                    if (!ReturnedSeat) Say("VLASTA", "Počkejte, já si ju posunu sama. Na tu bílou rysku.");
                    Say("VOJTA", "Vy máte tak dlouhé nohy?");
                    Say("VLASTA", "Muž měl. To já sem pokaždé otevřela dveře a říkám: Ježišmarjá, on mi to zas nechal až vzadu.");
                    Say("VOJTA", "A teď?");
                    Say("VLASTA", "No právě. Teď si to tam dávám sama.");
                    Say("VLASTA", "Ráno, než mi to dojde, tak mu eště stihnu vynadat.");
                    Say("VLASTA", "Tu máte kousek dortu. A děkuju.");
                    Dispatch(Client.Barina);
                    break;
                case Client.Barina:
                    BarinaFare = 450;
                    Say("BAŘINA", "Pane Zapletal, já vás dneska někde potkal.");
                    Say("VOJTA", "Včera. Nesl sem vám kafe.");
                    Say("BAŘINA", "Vidíte. A já si vás nemůžu zařadit.");
                    Say("BAŘINA", "Do prdele. Já sem tam nechal střevíčky pro malou.");
                    Dispatch(Client.Patrik);
                    break;
                default:
                    Notch = 4;
                    Goal = Leg.Exchange;
                    break;
            }
        }

        public void Scrape()
        {
            if (Goal != Leg.Exchange) return;
            Goal = Leg.Witness;
            Say("HRADIL", "Kdo řídil?");
            Say("VOJTA", "To já.");
            Say("HRADIL", "Tak si tam ještě sedněte, pane Zapletal.");
        }

        public void Prove()
        {
            if (Talking || Goal != Leg.Proof) return;
            Notch = Driver;
            Settled = true;
            Goal = Leg.Receipt;
            Say("HRADIL", "Teď už to sedí.");
            Say("HRADIL", "Máma ti nechala rozsvíceno.");
            Say("PATRIK   /   SMS", "Už vím, co tam vzadu jezdilo. Dvacetikačka. Mám ti ju schovat?");
            Say("VOJTA   /   SMS", "Jo.");
            Say("ŽANKA   /   SMS", CoffeeTogether == true
                ? "V pět u hodin. A Vojto? Přijď pěšky."
                : "Pět u hodin. Beru i ostatní z Ranní. Dobrou.");
            Say("ZAPLETAL VEZE   /   03:34", $"Vlasta   {VlastaFare} Kč      Bařina   {BarinaFare} Kč      Patrik   —\nNa splátku: {Paid} Kč z 8 400 Kč");
        }

        public void Wreck()
        {
            if (CanDrive) Goal = Leg.Wreck;
        }

        public void Retry()
        {
            if (Talking || (Goal != Leg.Wreck && Goal != Leg.Road && Goal != Leg.Keys)) return;
            if (Rider == Client.Vlasta) StoppedForVlasta = ReturnedSeat = false;
            if (Rider == Client.Barina) Introduced = null;
            Dispatch(Rider);
        }
    }
}
