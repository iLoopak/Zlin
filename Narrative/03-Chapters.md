# Chapters and signature missions

Each chapter lists its dramatic job, the player's goal, how it plays, 3–4 signature beats, the major reversal and what carries forward. Free roam, side jobs and ambient life fill the space between beats. The core side activities are café deliveries, driver-service clients, rally time trials and trolleybus ride-alongs.

## Build labels

| Label | Meaning |
|---|---|
| `SLICE` | Playable in the current Svit block: Kavárna Ranní, the red crossover, třída Tomáše Bati with trolleybuses, Atlas, J. A. Bati, Dvacátá, the forecourt of Building 21. |
| `DISTRICT · name` | Needs a later map area. The map plan is in [07-World-Map-Mechanics.md](07-World-Map-Mechanics.md#map). |
| `MECHANIC · name` | Needs a gameplay system the slice doesn't have yet. |

**Baseline, needed everywhere and not repeated below:** mission objectives, subtitled dialogue, a phone (calls, texts, map pins), named NPCs, cutscene/scene control and a save point at Ranní. See [the playable cut](README.md#what-plays-today) for the subset already implemented.

---

## Chapter 1 — DOMA (Home Turf)

> *Start. Rovně, plný.* — Start. Straight, flat out.

**Dates.** Mon 26 Oct – Mon 2 Nov 2026.

**Dramatic job.** Show who Vojta is before the trouble, what he wants and who depends on him. Give the player time to love the city. End with a personal event that makes normal life impossible.

**Player's goal.** Get through the week: keep Ranní's deliveries running, scrape together the **8,400 CZK installment** due on Monday, keep Patrik out of trouble, and be at Mum's grave for Dušičky. A light economy counts it: every delivery, tip and driver-service fare goes into the *NA SPLÁTKU* jar.

**How it plays.** Mostly open and low-stakes. Dawn deliveries teach careful driving, night driver-service teaches the city and its gossip, and the family flat on Jižní Svahy teaches what's at stake. There is no combat; the only violence is the arrest at the end. The player should finish the chapter able to drive from Ranní to Svahy without the map.

### 1.1 RANNÍ — the opening ([full script](05-Script-Ranni.md))

05:46, rain stopping. Vojta parks the red crossover after a night shift and walks into Ranní. Žanka hands him the run sheet. First, Dad's coffee, handed through the door of the line 6 trolleybus at the stop outside Building 21. If the player misses it, they can chase it by car to the next stop. Then fourteen coffees and a box of koláče go to MODUL's 7 a.m. site meeting (*kontrolní den*) in a container on Dvacátá, with a spill meter running. Inside the container the network is assembled: Dagmar, Patrik, Bařina, Ondra, Hradil and Kristýna. Dagmar offers him a job and he declines. The bank texts him: *nedostatek prostředků*.

- **Plays:** walk · timed intercept · fragile-cargo driving · talk · examine.
- **Where:** Ranní, the stop by 21, the avenue, Dvacátá.
- **Build:** `SLICE` — short playable cut with a spill meter, trolleybus dwell, two optional clues and an outdoor desk standing in for the site container.
- **Plants:** Marie's recipe card on the café wall. The whiteboard *1) R. 2) Domov 3) Svahy 4) ZM 17/12*. Kristýna signing for Dagmar. Patrik's 600 CZK handed over in a MODUL envelope. Everything Vojta drives is in Jindra's name.

### 1.2 ODVOZ — a night of driver service ([full script](08-Script-Odvoz.md))

Tuesday night, three clients, three cars, three ways of seeing Zlín.

1. **Paní Vlasta**, 72, a retired Svit secretary, tipsy after her great-grandson's christening, in her late husband's spotless 1980s sedan. She talks about 1992: *"Dášenka tehdy četla jména a brečela. Pak už nikdy nebrečela."* Dášenka read the names and cried, and never cried again.
2. **Deputy mayor Bařina**, in his own SUV after a MODUL dinner above Štípa. He's indiscreet and asks whether "ten Zapletal" can keep his mouth shut: *"Až padne Šťastný, půjde to samo."*
3. **Patrik**, at 3 a.m. outside a sports bar near náměstí Práce, cleaned out. A REVA car follows them and Vojta loses it. At the villa Patrik insists on driving "the last two hundred metres", scrapes the gate pillar and dents a MODUL car. When Hradil comes out, Vojta says *"To já."*

- **Plays:** drive other people's cars, each with its own handling · keep the passenger comfortable (a smooth ride means a bigger tip and no vomiting) · in-car conversation · lose a tail.
- **Where:** the centre (náměstí Práce), the road to Štípa, the villa quarter.
- **Build:** [short playable cut](README.md#12-odvoz), three client cars and the seat interaction in `SLICE`. The long route still needs `DISTRICT · Štípa road`, `DISTRICT · villa quarter` and a physical tail.
- **Personal:** [Pěšky](10-Pesky.md). Žanka offers Vojta coffee on her day off. His answer sets up a date or a get-together with the café crew; both get a text at the end of the shift. The meeting itself is planned.
- **Plants:** the network's language ("ten Zapletal", "půjde to samo"); REVA's pressure on Patrik; Vojta's reflex to take the blame; the gate pillar that pays off in 5.2.

### 1.3 ZÁSILKA — the birthday parcel

Dagmar asks Vojta, through Žanka, to collect "a little something" from Kristýna for Jindra's 61st birthday: *"Ať to má od tebe."* Let him have it from you. Vojta delivers it to the coop flat on Jižní Svahy. Inside is Vizovice slivovice and a thick envelope, and Jindra pockets the envelope quickly. The card reads *Díky za všechno. D.* Over dumplings and beer the player explores the flat: rally posters in Vojta's old room, Marie's photographs, and a letter addressed to *"Jindřich Zapletal, jednatel"* ("posílají to sem omylem"). In the cooperative garage, under a tarp, is Vojta's orange rally hatchback, **Mrkev**. Starting it unlocks the Kudlov hill-road time trial.

- **Plays:** pick up and deliver · explore a home · family dialogue · optional time trial.
- **Where:** Svit (Kristýna), Jižní Svahy (flat, garages), the Kudlov hill road.
- **Build:** `DISTRICT · Jižní Svahy`, `DISTRICT · Kudlov road`, `MECHANIC · enterable interiors`, `MECHANIC · time trials`.
- **Plants:** the parcel (reinterpreted in 3.3), the "jednatel" letter, Mrkev (which matters in 4.x and 5.3), and the garage row (demolished in Ch4).

### 1.3a NAHLAS AŽ PO MOSTĚ — [Barumka](09-Barumka.md) (optional memory)

In the garage the player lifts a pair of repaired headphones from Mrkev's passenger seat. Cut to 14 August: take a catering delivery around a closed street, find the radio crew among spectators on náměstí Míru, choose between covering Žanka’s stall and meeting Patrik for autographs, and try the simulator with him on the notes. When the evening stage drowns out the microphone, an unsent message survives on a separate track. Back in October, Patrik has finally sent it. Listen to what he couldn't say in 2017, then call him or write back.

- **Build:** full scenario needs `DISTRICT · centrum` and event crowds. The small folded-programme exchange in 1.2 is playable, not a prerequisite. A compact public-station cut is already playable at the square with B. Fictional people and incidents only.
- **Echo:** the next time we stand at the town hall listening to Patrik, he has three minutes and everyone can hear him.

### 1.4 DUŠIČKY / KONEČNÁ — the candle weekend, then the terminus

**Sunday morning.** Dagmar's ritual at Ranní: 10:00, the window table, one slice of Marie's koláč, Rozárka on her knee. She asks everyone about their families and knows all the names. When she leaves, she pays for every guest in the café, *"Dneska platím já,"* and the regulars applaud. Vojta, behind the counter helping Žanka, claps too.

**Sunday dusk.** Lesní hřbitov, thousands of candles in the mist. Vojta, Jindra, Žanka and Rozárka light a candle at Marie's grave. Dagmar arrives with the biggest wreath, card signed *— D.*, and Jindra won't shake her hand. It's a quiet walk with no objective beyond being there.

**Monday dawn.** Vojta finally has the 8,400. He does the coffee ritual at the stop by 21, but this time two police cars box in the trolleybus. Kpt. Hana Juříková steps aboard and arrests Jindra in front of his passengers. The player can push through the cordon, which earns pepper spray and two hours in a cell (fail-forward), or stay back and film it on the phone, which earns Hana's dry *"Natočte si to celé, pane Zapletale. Ať to máte pro advokáta."* Either way, a tow truck takes the red crossover because it's registered to Jindra. Last shot: Vojta alone on the wet avenue with the installment money in his pocket and nobody to pay it for.

- **Plays:** café social scene · explore and reflect · a scripted arrest with a fail-forward choice.
- **Where:** Ranní; Lesní hřbitov; the stop outside Building 21.
- **Build:** Sunday table `SLICE`; cemetery `DISTRICT · Lesní hřbitov`; arrest `SLICE` + `MECHANIC · police NPCs & scripted arrest`.
- **Plants:** "Dneska platím já" (returned to her in 5.1); Jindra's refusal; the unsigned wreath; Hana as a by-the-book officer.

**Major reversal.** The gentle father is legally a fraudster. The family's safety net, Dagmar, is suddenly the only one helping.

**Carries into Ch2.** No car and no income. Jindra charged and suspended. His lie that Šťastný made him sign, told in the first scene of Ch2. Dagmar's "help": a lawyer, a MODUL car, and a MODUL phone via Patrik. The whiteboard clue in the player's memory.

---

## Chapter 2 — KŠEFT (The Deal)

> *Pravá čtyři, otevírá. Plný.* — Right four, opens. Flat out.

**Dates.** 3 – 13 Nov.

**Dramatic job.** Vojta chooses to get involved, partly for himself. He gets a run of satisfying wins and two allies with incompatible agendas, and the chapter ends with the realization that his first victory made someone else's plan possible.

**Player's goal.** Take down REVA and Roman Šťastný, get Jindra's charges dropped and the crossover back.

**Why he's in, and what each ally wants.**

| | Wants from taking down REVA |
|---|---|
| **Vojta** | Father cleared, car back, and his own 240k REVA debt gone. He also wants to hit back at the man he's been told ruined his family. |
| **Patrik** | His 1.4 M betting debt erased without his mother finding out. Then a chance to show her he can "handle things" and be her heir. He wants the Kniha kept quiet, as leverage. |
| **Iva** | Every inflated debt voided in court, publicly, for all 200 of her clients. She wants the Kniha filed in a collective action, names and all, Patrik's included. |

Iva and Patrik bicker through every mission, and the player decides tone, not outcome: whose side Vojta takes in each argument. Their disagreement over the Kniha comes to a head in 2.4. Iva wins: the book goes to court and the police. That victory is what Dagmar needed.

**How it plays.** The action ramps up: pursuit, social stealth, the first heist and the first fight. In 2.3 the **co-driver mechanic (Rozpis)** arrives, with Patrik calling pace notes. Combat is mostly melee and improvised; firearms appear only in enemy hands.

### 2.1 VYMAHAČI — the collectors

A REVA flatbed is hauling away the car of Monika, one of Iva's clients and a home-care nurse who needs it for work. Vojta, in the MODUL car, catches the flatbed on the Malenovice road. Iva drives alongside while he climbs across, drops the ramp and reverses Monika's car off the moving truck (a scripted stunt). REVA's men give chase, and it ends in a brawl at a petrol station. Iva, unimpressed: *"Každá tvoje honička mi u soudu bere jeden důkaz."* Every chase of yours costs me a piece of evidence in court. She joins anyway.

- **Plays:** pursuit · scripted stunt · brawl · recruiting dialogue.
- **Build:** `DISTRICT · Malenovice road`, `MECHANIC · pursuit AI`, `MECHANIC · melee`, `MECHANIC · vehicle-to-vehicle stunt`.

### 2.2 ZIMÁK — the hockey night

Home game at the winter stadium. Patrik goes up to "negotiate" in the MODUL VIP box, the sponsor's logo etched on the glass. Down below, Vojta works the crowd and the coat check to lift Šťastný's keys and clone the car-wash alarm fob, while dodging REVA men who know his face. Šťastný spots him anyway and is delighted: *"Ty seš ten Zapletal, co hrál levé křídlo?"*

- **Plays:** social stealth · pickpocket · dialogue under pressure.
- **Build:** `DISTRICT · zimní stadion`, `MECHANIC · crowd blending & suspicion`, `MECHANIC · pickpocket`.
- **Plants:** the MODUL box; Šťastný's two-metre frame and grey mane, which contradict Jindra's "short bald fellow".

### 2.3 KNIHA — the car wash

Night at REVA's car wash in Malenovice. Iva watches the cameras from the car. Patrik has the safe code "od jednoho známého". Inside, Vojta searches the offices, then the safe gives up the handwritten ledger. The alarm brings REVA's men with bats and Šťastný's hunting shotgun, and the fight runs through the wash tunnel: foam, spinning brushes, a pressure lance used as a weapon. The escape is the first **Rozpis** chase: Patrik reads the Malenovice back lanes as rally notes while the minimap dims.

- **Plays:** infiltration · search · improvised combat · co-driver chase.
- **Build:** `DISTRICT · Malenovice`, `MECHANIC · environmental combat`, **`MECHANIC · Rozpis (co-driver pace notes)`**.
- **Plants:** the code's source; Iva's *"přepsané načisto"* (a fair copy).

### 2.4 ZLÍN BEZ DLUHŮ — the win and the catch

Iva files the Kniha and Hana moves on REVA. Šťastný bolts in his snowplough pickup. The chase runs from Malenovice along the Dřevnice embankment into the Svit stretch of the avenue, where Vojta forces him off by the river. Šťastný surrenders smiling: *"Pozdravuj kmotru."* Days later he confesses to Kotelna Svit. Jindra is cleared and the crossover is returned. The **party at Ranní** is a playable celebration where the player talks to everyone, and it's the warmest scene in the game. Then comes the Domov press event at the congress centre. The player walks through the crowd and sees the banner, Patrik on stage and Dagmar in the front row. Iva reads the small print.

- **Plays:** pursuit and takedown · celebration dialogue · exploring an event.
- **Build:** `DISTRICT · Dřevnice embankment`, `DISTRICT · congress centre`; the chase ends and the party happens in `SLICE`; `MECHANIC · pursuit takedown`.
- **Plants:** "Pozdravuj kmotru"; Klimeš representing both Šťastný and Jindra.

**Major reversal.** REVA's fall let Nadace Domov buy the whole debt book cheaply and trade "forgiveness" for powers of attorney. Vojta's win was the opening move of someone else's plan.

**Carries into Ch3.** Jindra has signed and framed his clearance; Vojta hasn't signed. Patrik directs the foundation and is happy for the first time. The MODUL car and phone are still in Vojta's pocket. Iva wants to know who the proxies are for.

---

## Chapter 3 — MĚSTO POD MĚSTEM (The City Under the City)

> *Přes horizont. Nevidíš. Věř rozpisu.* — Over the crest. Blind. Trust the notes.

**Dates.** 14 – 24 Nov.

**Dramatic job.** Widen the conflict: one man's scheme turns out to connect the places the player already knows. A reversal changes the meaning of two earlier missions, and someone close to Vojta turns out to have lied for reasons that still make sense after the truth comes out.

**Player's goal.** Find out who the proxies are for, stop the cooperative vote, and get the truth about Kotelna out of the one person who knows it.

**How it plays.** Investigation first: door to door, a dialogue scene in a moving set, a search. Then the first firearms fight. Then the slowest, most intimate scene in the game. A **connection board** in Jindra's garage tracks the web, linking the container (1.1), the villa (1.2), the stadium box (2.2), the car wash (2.3), the coop (3.1), Ranní's lease and the trolleybus.

### 3.1 PLNÉ MOCI — powers of attorney

Door to door on Jižní Svahy. Each household is a two-minute story: the pensioner who signed for a gift basket, the young couple who signed for a deposit, the man who signed because "paní Přikrylová paid for my mother's funeral". Vojta collects **revocations**, people willing to come to the assembly in person. A foundation canvasser runs with the day's signatures, and the foot chase goes through stairwells, across garage roofs and down the estate steps. On 21 November Iva objects at the assembly and is overruled, and the sale passes by eleven votes. On the projected list of proxies: *Zapletalová Marie — ANO.*

- **Plays:** door-to-door conversation · on-foot chase · assembly scene (a failure the player can't prevent).
- **Build:** `DISTRICT · Jižní Svahy` (+ community centre interior), `MECHANIC · revocation counter`, `MECHANIC · on-foot chase / light traversal`.
- **Systemic payoff:** the number of revocations decides how many Svahy neighbours turn up in the council gallery in 5.4.

### 3.2 VÝTAHOVÁ KANCELÁŘ — the lift office

A Domov donors' evening in Building 21. Dagmar takes Vojta into the moving lift office, and the lift climbs floor by floor while her offer climbs with it: an August rally seat, Jindra's full rehabilitation, then "head of logistics" for the Firm, her driver. At each stop the doors open on someone who owes her: a security guard, a cleaner, a late-working clerk. When Kristýna steps in at the ninth floor, the player can photograph her tablet: *Domov 2 917 / Svahy 312 / ZM 17/12.* Dagmar never says anything a court could use. *"Já nic nepodepisuju, Vojtíšku. Já jen pomáhám."*

- **Plays:** dialogue in a moving set · covert photo.
- **Build:** `SLICE` (Building 21) + new interior (lift office, glimpses of corridors), `MECHANIC · phone camera`.

### 3.3 MYČKA — the car wash, again ([playable inventory-bay slice](12-Mycka.md))

The longer Malenovice treatment follows Vojta back to the sealed car wash. The playable slice instead takes place at an authorised temporary handover bay in Svit: match the impression from a fair copy and choose who sees the gift page first. The longer scene accounts for three discoveries:
- REVA's credit agreements with **Stráž Svit**;
- Šťastný's note *"Kniha — opis pro P. (dle D.) — jen Svahy + ZM"*;
- the **gift page**: *Zapletal J. — 29. 10. — 40 000*, every year since 2019, alongside thirteen other straw directors.

In the longer planned scene, a MODUL crew arrives; there is no combat or break-in in the playable handover bay. Vojta picks up a gun for the first time: *"Já neumím střílet." "Já taky ne. Tak aspoň nahlas."* Patrik calls enemy positions in pace-note language. In the car afterwards Vojta shows Patrik the note. Patrik genuinely didn't know: the code came from Kristýna. He gets out at the villa gate.

- **Plays:** search · first firearms combat with Rozpis callouts · confrontation dialogue.
- **Build:** `DISTRICT · Malenovice`, `MECHANIC · firearms & cover`, `MECHANIC · Rozpis combat callouts`.

**The reversal** lands here. The **Kniha heist (2.3) was a delivery**: the curated list sent exactly the right debts to court, sank REVA and handed its book to Domov. The **birthday parcel (1.3) was hush money**, and Vojta carried it, smiling.

### 3.4 NOČNÍ SLUŽEBNÍ — the night service run ([full script](06-Script-Nocni-sluzebni.md))

01:38. The overhead lines are under repair and Jindra is test-driving an empty trolleybus through the closure. Vojta flags it down at the same stop as the opening and rides at the front, in the seat he had as a boy. Jindra's lie breaks on a detail (Šťastný's height), and the reason for it comes out. The lights drop and father and son have to confirm two fictional signals together. Jindra agrees to testify. Then the MODUL phone buzzes: *"Pozdravuj tátu. Ať se nenachladí. D."* At Atlas Vojta stops using the MODUL gear and chooses whether to get a receipt from the desk or document its handover with Iva. The phone and the copy remain potential evidence.

- **Plays:** a playable conversation in a moving vehicle (walk the aisle, sit, stand at the cab) · recoverable two-signal interaction · documented gear handover. **The compact slice is playable.**
- **Build:** `SLICE` (avenue, the stop by 21, Atlas), `MECHANIC · free movement inside a moving vehicle`, `MECHANIC · fictional signal confirmation`, **`MECHANIC · asset handover`**. Vojta stops using the company gear; later campaign consequences remain planned.

**The lie, and why it holds up.** Jindra lied for three reasons:
1. To shield Vojta from Klimeš's threat, since his guarantor signature and the MODUL car make him an accomplice on paper.
2. To keep him from learning that his mother's last good year had been bought.
3. Because he knew his son would go straight at Dagmar and lose.

Vojta does exactly that in Ch4 and nearly loses everything, which proves Jindra right.

**Carries into Ch4.** Jindra is a witness and Dagmar knows it. Vojta has lost the MODUL car, phone and garage and is back to the crossover. The next morning he hands everything to Hana (a short scene at police HQ, `DISTRICT · police station`). Svahy is sold. Patrik has gone to confront his mother.

---

## Chapter 4 — ŽÁDNÉ NEUTRÁLNÍ ÚZEMÍ (No Neutral Ground)

> *Pozor, zavírá. Nezkracovat.* — Caution, tightens. Don't cut.

**Dates.** 25 Nov – 6 Dec.

**Dramatic job.** Make the consequences visible in familiar places and relationships. Take away Vojta's easiest option. Build the biggest action around specific goals: win time for someone, protect a witness, recover something before it's lost.

**The easiest option taken away.** Going to the police. Hana sits on the file for 48 hours because of her brother, the originals leak back to MODUL and she is suspended. With Dagmar's resources gone in Ch3, Ranní is the next thing to go.

**Consequences in familiar places.**
- **Ranní:** MODUL terminates the lease with effect from 1 December, and Klimeš's letter questions Rozárka's "stable environment". After 4.2 there is a padlock on the door.
- **Svahy:** the garages are fenced and Iva's clinic is evicted.
- **The avenue:** Stráž Svit vans park outside the café.
- **Cameras:** Stráž Svit runs the city's parking cameras, so **`MECHANIC · camera heat`**: any car Vojta drives gets flagged within minutes. Swapping cars, back streets, trolleybuses and walking keep him invisible.

**Relationships under strain.** Patrik returns from confronting his mother, who told him plainly: *"Udělala jsem tě nepostradatelným, synku."* As director of Domov, he is the one who goes down. He stays with Vojta through 4.2, then stops answering on 3 December. Iva loses her clinic. Žanka loses her neutrality. Hana loses her badge.

**Player's goal.** Save the evidence, get it out of Zlín's web, and get the witness out alive.

### 4.1 KOTELNA — recover it before it burns

At dawn on 30 November the shoeboxes of original proxies ride a conveyor toward the incinerator of the old Svit boiler house. Vojta and Iva come in through the **steam tunnels under Svit**, the literal city under the city. They sneak past Stráž Svit guards, fight on the gantries over the conveyor, and grab boxes against the clock. Carrying slows Vojta down, so Iva's UV torch flags the boxes worth saving. The way out is the tunnel again, now filling as the Dřevnice rises. They save about a third, including the forgeries. Back at Ranní, on its last open day, Žanka holds the recipe card next to Marie's "signature": no curl on the M.

- **Plays:** stealth · gantry combat · carry against a timer · flooding escape.
- **Playable cut:** [Kotelna](13-Kotelna.md), an authorized receiving yard with Iva, a moving tray, two carried loads and a reroute when the lower aisle closes. Follows the existing Noční handover but does not require it.
- **Build:** `DISTRICT · Kotelna block` (a fictional derelict boiler house east of Dvacátá that extends the slice) + tunnels, `MECHANIC · carry objects`, `MECHANIC · stealth`, `MECHANIC · rising-water hazard` (with the weather team).

### 4.2 NEUTRÁLNÍ ÚZEMÍ — win time for Iva

1 December, after closing. Iva needs about 25 in-game minutes (6–8 real minutes) to scan the proxies and send them through the state **datová schránka** to the regional court and the Olomouc prosecutor. Stráž Svit arrives with a bailiff to seize "MODUL property". The defence runs in three waves:
1. Žanka stalls the bailiff with legal objections and coffee. The player feeds her documents from the back room.
2. Vojta runs a decoy chase around the Svit block with an empty shoebox, with Patrik calling the notes. It's Patrik's last ride before he disappears.
3. A brawl inside Ranní when the guards force the door. Žanka's rule holds, *"V mojí kavárně se nestřílí"*, so the fight is with chairs, trays and the espresso machine.

The upload completes and Ranní is wrecked. This is where the chapter title lands: Žanka has taken a side.

- **Plays:** defend against a timer · decoy chase · melee with props.
- **Build:** **mostly `SLICE`** (café interior, the lot, the avenue loop), `MECHANIC · timed defence`, `MECHANIC · prop melee`, `MECHANIC · destructible café states`.

**Side beat — GARÁŽ.** Break Mrkev out of the fenced coop garages before the demolition crews arrive. `DISTRICT · Jižní Svahy`.

### 4.3 VÝLUKOVÝ JÍZDNÍ ŘÁD — protect the witness

Mikuláš night, 5 December. Jindra has to get out of Zlín, every road is watched, and Patrik hasn't been seen for two days. The run comes in three phases:
1. **Mikuláš.** Jindra in Saint Nicholas's mitre, Vojta as the devil with a chain and a sack, Iva as the angel, walking through crowds of identical trios from Svahy toward the depot. The player keeps Jindra inside the trio and away from Stráž Svit spotters. A guard who recognizes them gets a brawl in costume.
2. **Vozovna.** In the depot, Jindra's friend and manager Láďa Šimek looks the other way. Jindra takes an empty articulated trolleybus with *MIMO PROVOZ* on the sign.
3. **Na baterky.** The Otrokovice line has a closure (*výluka*) for wire works. The trolleybus runs on the wires, then on battery through the closed stretch. Vojta escorts it in Mrkev, ramming and blocking Stráž Svit SUVs while the battery gauge falls. One segment lets the player drive the trolleybus itself, where taking a curve too fast pulls the poles off the wire. At the Otrokovice terminus Hana is waiting in her own car, suspended, having made her choice, and drives Jindra to Olomouc.

- **Plays:** crowd escort · stealth · escort driving · trolleybus driving.
- **Build:** `DISTRICT · centrum/Svahy` (Mikuláš crowds), `DISTRICT · vozovna`, `DISTRICT · Malenovice–Otrokovice corridor`, `MECHANIC · crowd escort`, **`MECHANIC · trolleybus driving (wires + battery)`**, `MECHANIC · escort blocking`.
- *Design liberty:* the battery range on the articulated trolleybus is for drama. Check it against the real fleet before marketing copy.

### 4.4 ZAHRÁDKA — the real book

Šťastný calls from custody. His family's money has stopped and his daughter's flat is in the sold block: *"Řekni jí, že můj dluh je splacený."* The original Kniha is in his mother's allotment shed in Příluky. Vojta finds it in fog thick enough to lose his hand in, as Hradil's men close in. The stylized shootout plays between sheds, greenhouses and compost heaps, with shapes appearing and vanishing in the fog. Then Hana calls with what Klimeš has filed. She's still suspended but now working with the Olomouc team.

- **Plays:** exploration in fog · shootout in fog · phone reveal.
- **Build:** `DISTRICT · Příluky allotments`, `MECHANIC · reduced-visibility combat` (with the weather team).

**Major reversal.** Dagmar's statement names **Patrik** as the sole decision-maker at Domov, making her own son the last straw man. He's held at the villa without a phone and goes to Vienna on Thursday. Vojta rereads Patrik's last text, *"Jedu domů. Věř mi. Levá tři, dlouhá. Neřež to."* Patrik never betrayed them. He sent his mother on the long route and bought the trolleybus its window.

**Carries into Ch5.** Jindra is safe in Olomouc. The proxies are filed and the Kniha recovered. Šťastný has turned. Patrik is held. The vote is on 17 December, and only Patrik can say *she decided*.

---

## Chapter 5 — ÚČET (The Price / The Bill)

> *Cíl. Brzdi.* — Finish. Brake.

**Dates.** 7 – 17 Dec, then March 2027.

**Dramatic job.** Bring Vojta back to a place and person from Chapter 1, now with the power to act differently. Resolve the conspiracy and his arc. Make the victory cost something the player has come to value. One ending.

**Player's goal.** Get Patrik to the council microphone before the DÍLNA vote, and settle the account with Dagmar.

**How it plays.** A quiet dialogue, a raid, the best drive in the game, and three minutes in a public room. Every verb the player has learned comes back once.

### 5.1 NEDĚLNÍ STŮL — the Sunday table

Sunday 13 December. Vojta and Žanka open the wrecked Ranní for one morning, with coffee from a camping stove and the recipe card back on the wall. He invites Dagmar to her usual Sunday table, and she comes, because it's her table. Now Vojta has the leverage: Jindra's testimony, the forged proxies, the original Kniha. He offers what she never offered anyone, a way out for someone else: take it on yourself, withdraw DÍLNA, and Patrik walks. She refuses: *"Patrik je můj syn. Udělá, co je správné."* He pays the bill in coins from the *NA SPLÁTKU* jar: *"Dneska platím já."*

- **Plays:** dialogue only, with tone choices but a fixed outcome.
- **Build:** `SLICE` (Ranní in its wrecked state).
- **Mirror:** 1.4's Sunday at the same window table, where Dagmar paid for the whole café with the same words.

### 5.2 VILA — the ask

The night of 16 December, in sleet. Vojta goes to Dagmar's villa with Šťastný, out on bail and now his reluctant muscle. They move through the garden and the dark modernist house, room by room, and the fight among glass, concrete and a lit pool is the game's most stylized. Vojta doesn't come to rescue Patrik but to *ask* him: *"Víš, co po mně chceš?" "Vím."* Patrik chooses to come. Šťastný drives his snowplough pickup through the gate, taking out the same pillar Patrik scraped in 1.2.

- **Plays:** stealth · stylized shootout · companion orders (Šťastný holds, breaches, covers) · the ask.
- **Build:** `DISTRICT · villa quarter`, `MECHANIC · companion commands`.

### 5.3 ROZPIS — the last stage

Thursday 17 December, first snow. From the hideout at the Kudlov film studios to the town hall on náměstí Míru, Vojta drives Mrkev and Patrik reads the road. First the forest descent, a rally stage in snow where hiding the minimap earns a "pure notes" bonus. Then the city: Stráž Svit SUVs, and a police cordon that has to be **slipped, never fought**. The last block is cleared by Hana, reinstated by the Olomouc team. They arrive at 14:51.

- **Plays:** a full Rozpis stage · city pursuit · non-violent police evasion.
- **Build:** `DISTRICT · Kudlov forest road`, `DISTRICT · centrum`, `MECHANIC · snow handling`, Rozpis at full strength.

### 5.4 TŘI MINUTY — three minutes

The council chamber, livestreamed, with the gallery full of Svahy neighbours (as many as the player convinced in 3.1). Bařina refuses Patrik the floor. From the gallery Dagmar says *"Ať mluví,"* and Bařina obeys a private citizen on camera. Patrik speaks for three minutes, opening with *"Mami, díky."* Meanwhile the player controls Vojta in a back corridor, stopping Hradil's man from cutting the stream in a silent takedown intercut with the speech. The memorandum is withdrawn. Hana arrests Dagmar in the gallery, and Patrik walks to her with his wrists out. On the steps in the snow, Dagmar and Vojta have their last exchange (see the synopsis).

- **Plays:** exploration (the town hall) · silent takedown intercut with the scene · the final dialogue.
- **Build:** `DISTRICT · náměstí Míru + town hall interior`, `MECHANIC · intercut playable cinematic`.

**Major reversal.** Dagmar herself hands Patrik the microphone. Her certainty that her people are hers is what undoes her.

### EPILOG — RANNÍ (March 2027, playable)

Dawn. Ranní has reopened as a cooperative café. Vojta hands his father coffee at the stop by 21, with the lines from the opening swapped between them. A short visit to the prison visiting room, where Patrik hands over his notes for the Lukov stage. Then free roam resumes: Vojta drives the Kudlov forest road alone, reading Patrik's handwriting aloud, and from now on the Rozpis voice is Vojta's own.

- **Build:** `SLICE` (dawn stop, Ranní co-op), `DISTRICT · prison visiting room` (small), `DISTRICT · Kudlov road`.

**What it costs.**
- Patrik: three years, and his voice gone from the passenger seat.
- About 2,900 families back in debt, Jindra among them.
- MODUL's 1,400 jobs in limbo.
- The godmother.
- For a few weeks of game time, the city's goodwill.

---

## Verb map

[Per-mission gameplay matrix](11-Mission-Playbook.md) · Opening actions, reversals, consequences and recovery paths, including the three distinct night fares, the summer rally memory and the short in-engine shots. This frames the player controls; the chapters above describe the full dramatic beats.

| | Driving | Exploration | Dialogue | Pursuit | Combat |
|---|---|---|---|---|---|
| **Ch1** | deliveries, client cars, time trial | flat, garage, cemetery | café, container, back seat | lose a tail | — |
| **Ch2** | flatbed stunt, Rozpis intro | car-wash offices | recruiting, stadium, party | flatbed, Šťastný | brawls, foam tunnel |
| **Ch3** | — (on purpose) | door to door, car-wash search, trolleybus | lift office, father | canvasser on foot | first firearms |
| **Ch4** | decoy, escort, trolleybus | steam tunnels, fog | Žanka vs. the bailiff | decoy, escort | gantries, café brawl, fog |
| **Ch5** | final Rozpis stage | villa, town hall | Sunday table, the ask, the steps | city chase | villa, silent takedown |

## What fits the current slice

The Svit block around Building 21 is the campaign's dramatic home, and it bookends the story:

| Beat | Slice use |
|---|---|
| 1.1 Ranní | almost entirely in the slice: café, red crossover, the stop by 21, Dvacátá |
| 1.2 Odvoz | short night shift on the existing streets; fictional service gate stands in for the villa |
| 1.4 Sunday table and Konečná | Dagmar paying for the whole café; the arrest at the stop by 21 |
| 2.4 | the chase ends on the Svit stretch; the party at Ranní |
| 3.2 | the lift office in Building 21 (new interior) |
| 3.4 Noční služební | avenue, the stop by 21, Atlas |
| 4.2 Neutrální území | café, lot, avenue loop |
| 5.1 Nedělní stůl | Ranní, wrecked |
| Epilogue | dawn stop, Ranní co-op |
