# BÍLÝ KŮŇ — campaign story bible

Narrative documentation for the Zlín open-world project. The scripts describe the campaign, not a feature list for the current build. The playable cuts of Ranní, Odvoz, Barumka, Myčka, Noční služební and Kotelna are listed below.

> **Ve Zlíně se všichni známe. Proto nikdo nic neví.**

A Zlín courier and former rally driver sees his trolleybus-driver father arrested as the front man (*bílý kůň*) of a subsidy fraud. He follows the signatures up to his own godmother, who is buying the city one debt at a time so she can rebuild "the Firm" where nobody is ever alone.

## Reading order

| # | Document | What it covers |
|---|---|---|
| 1 | [01-Pitch.md](01-Pitch.md) | Title, logline, one-page pitch, pillars |
| 2 | [02-Synopsis.md](02-Synopsis.md) | Full-spoiler synopsis with the ending; how the conspiracy works; who gains, who helps, who's caught; clue ledger; calendar |
| 3 | [03-Chapters.md](03-Chapters.md) | Five chapters and an epilogue: goals, how each plays, 3–4 signature missions each, reversals, what carries over, build labels, verb map |
| 4 | [04-Cast.md](04-Cast.md) | Eight principal characters and the minor cast; who owes whom; a voice-direction card with three Czech audition lines for each principal |
| 5 | [05-Script-Ranni.md](05-Script-Ranni.md) | **Script (Czech):** the full-length opening mission *RANNÍ*. See below for the shorter playable cut. |
| 8 | [08-Script-Odvoz.md](08-Script-Odvoz.md) | **Script (Czech):** three clients, three cars and one seat adjustment that gives a lie away. Mission 1.2; the playable route stays inside the Svit block. |
| 6 | [06-Script-Nocni-sluzebni.md](06-Script-Nocni-sluzebni.md) | **Script (Czech):** the pivotal scene *NOČNÍ SLUŽEBNÍ*, where the father's lie breaks inside an empty night trolleybus |
| 7 | [07-World-Map-Mechanics.md](07-World-Map-Mechanics.md) | Map expansion plan by district, mechanics roadmap, combat and tone rules, notes for the weather and audio teams, real-versus-fictional guardrails, open questions |
| 9 | [09-Barumka.md](09-Barumka.md) | **Mission treatment (Czech):** a summer rally flashback with a private recording, one missing line and the crowd in front of city hall. Microphone/track comparison slice playable. |
| 10 | [10-Pesky.md](10-Pesky.md) | **Relationship arc (Czech):** Žanka and Vojta, as friends or on a second try. The invitation and reply are playable, later scenes are planned. |
| 11 | [11-Mission-Playbook.md](11-Mission-Playbook.md) | **Gameplay matrix (Czech):** what you do first, the switch halfway through, consequence, recovery and reusable systems for each mission. Includes the camera handoff rules. |
| 12 | [12-Mycka.md](12-Mycka.md) | **Playable cut (Czech):** inventory, contact-sheet alignment and first recipient. |
| 13 | [13-Kotelna.md](13-Kotelna.md) | **Playable cut (Czech):** the receiving yard, moving tray and two on-foot routes. |

Scripts, treatments and audition lines are in Czech. The core bible is in English.

## What plays today

At the Ranní counter, **F** starts the episode and jumps the sky to 05:46. During the 7.5-second counter insert, **E, Enter or Space** returns straight to the first message; the bus clock waits for the conversation to finish. **E** still starts the separate *Poslední rozvoz* job. Neither starts automatically. In conversation **E** advances one line, **Space** skips to the next decision or objective, and **1 / 2** take or refuse the envelope. **Backspace** leaves the episode. Progress is per run, not a campaign save.

1. Meet Dad at the front door of the real in-game articulated line 6. The open door waits forty seconds. If it leaves, follow it to the next simulated stop (westbound, not the future Březnická routing in the full script). If delayed, use **F** at the stop to leave him a message. Missing both stops or stalled traffic moves the story on; hear his reply at the counter.
2. At the café, **F** reads Marie's recipe, **E** takes the order. The order travels with Vojta on foot or in any available car. Sprinting, hard braking, sliding and impacts cost coffee. Less than half left cuts the tip from 360 to 180 Kč, never the scene.
3. At the outdoor MODUL desk on Dvacátá, **F** inspects the board. **E** hands over the order. The choice changes the exchange both here and back at Ranní. The job ends in free roam.

This cut uses subtitles, handheld props, a stand-in figure at the desk and the existing street simulation. The cold open in the car, full site interior, additional named cast models, voice acting, wallet and phone UI remain in the longer design. [Episode state](../District/Assets/Scripts/Ranni.cs) · [integration](../District/Assets/Scripts/RanniPlay.cs) · [street test](../District/Assets/Scripts/RanniCheck.cs) · [branch tests](../Tools/StoryLab/Program.cs).

### 1.2 Odvoz

**G** at the same counter starts the night shift. No prerequisite; finishing Ranní in this run changes Žanka's opening line. Accept a date or meet as friends. Take each client's keys on foot and get into their car (**E**). Find Vojta's seat position, drive, stop at the destination and park (**E**). You can stop for Vlasta, answer Bařina's call and inspect Patrik's programme before taking the keys. The third car has its own answer to who was driving.

Three short routes connect the café, Dvacátá, Building 12 and a fictional service gate near Dům kultury. The last car's pursuit is a pair of lights in the HUD mirror, not a physical AI vehicle. Seat movement is conveyed by a rail indicator, sound and the characters' reactions; there is no cockpit view. **G** retries the current drive, **Backspace** cancels, **E** on the receipt returns to free roam. No wallet or save between sessions. [Episode state](../District/Assets/Scripts/Odvoz.cs) · [integration](../District/Assets/Scripts/OdvozPlay.cs) · [street test](../District/Assets/Scripts/OdvozCheck.cs) · [branch tests](../Tools/StoryLab/OdvozLab.cs).

## Build labels used throughout

- **`SLICE`** — fits the current Svit block around Building 21. This describes geography, not implementation status.
- **`DISTRICT · name`** — needs a later map area.
- **`MECHANIC · name`** — needs a new gameplay system.

The campaign is designed for the whole of Zlín, not for today's map. The Svit block remains its emotional home: the opening, the arrest, the night trolleybus, the café siege, the Sunday table and the epilogue all happen there.

## What happened to the optional seeds

| Seed | Decision |
|---|---|
| Café delivery | Kept as the playable prologue *RANNÍ* (1.1). It sets up every major character and four fair-play clues. |
| The parcel | Became *ZÁSILKA* (1.3), the birthday parcel that turns out to be the father's yearly hush money. It's one of the two missions reinterpreted in Chapter 3. |
| Ghost trolleybus line | Reworked as *VÝLUKOVÝ JÍZDNÍ ŘÁD* (4.3): an empty trolleybus marked *MIMO PROVOZ*, running on battery through a closed line with a witness dressed as Saint Nicholas. |
| An earlier conspiracy | Two layers of backstory: the 1990s privatization of Svit, and the 2016–2023 straw-director subsidy shells. |
| Title *Výlukový jízdní řád* | Used as a mission name rather than the game's title, which is *Bílý kůň*. |

## Core decisions

- **Protagonist.** Vojta Zapletal, 32, courier, night driver-service and former rally driver. The ochre jacket and messenger bag match the slice's player model.
- **Era.** 26 October – 17 December 2026, then March 2027: just after the municipal elections.
- **Antagonist.** Ing. Dagmar Přikrylová, his godmother. She wants to keep a 1992 promise and rebuild a company town where nobody is alone. Money and control are only her tools.
- **Conspiracy.** *Dluh → podpis → hlas → město.* Debts bought, then "forgiven" in exchange for powers of attorney. Straw directors front the shell companies. The proxies carry a cooperative vote, and the council vote on the DÍLNA memorandum is the last step.
- **Ending.** Patrik, Dagmar's son and Vojta's co-driver, testifies against her at the council microphone and goes to prison. The forgiven debts come back, the father's included. Vojta drives on alone, reading his friend's pace notes aloud.

All people, companies and wrongdoing are fictional. Real Zlín places are used as locations only. See [the guardrails](07-World-Map-Mechanics.md#guardrails).

### 1.3a Barumka

**B** by the programme stand on náměstí Míru starts the playable flashback. A short demo of the real centre is accessible with `-barumka`. Bring the orange microphone to one of two stations on the pedestrian side, see two fictional exhibition cars and compare the PA to the private monitor. The response is optional in the wider story. Backspace aborts without a save; completing or leaving the memory restores your live plaza. The longer programme remains in the [mission treatment](09-Barumka.md). [State](../District/Assets/Scripts/Barumka.cs) · [integration](../District/Assets/Scripts/BarumkaPlay.cs) · [street test](../District/Assets/Scripts/BarumkaCheck.cs) · [branch tests](../Tools/StoryLab/BarumkaLab.cs).

### 3.4 Noční služební

**N** at the line 6 shelter by Building 21 starts the night service; `-nocni` puts a demo player beside the stop. Board the moving 27Tr, walk to the rear bench for the copy and return to the cab. The same stage supports a rhythm cue (E) or an assisted confirmation (F), not a real maintenance procedure. After arriving at Atlas, exit by the door and choose a documented handover. On abort you return to your original stop. This is a late preview with a short recap, not the complete third chapter. [Full treatment](06-Script-Nocni-sluzebni.md) · [state](../District/Assets/Scripts/Nocni.cs) · [street test](../District/Assets/Scripts/NocniCheck.cs).

### 3.3 Myčka

**Y** at the inventory bay between buildings 14 and 15 on Svit. Carry the clean copy to the green lamp and align its missing attachment. Patrik in person and Jindra by phone are different routes, not ranked endings. The completed branch changes the opening of Noční služební during the same game session. [Playable treatment](12-Mycka.md) · [state](../District/Assets/Scripts/Mycka.cs) · [street test](../District/Assets/Scripts/MyckaCheck.cs).

### 4.1 Kotelna

**L** at the fictional Svit receiving yard (on the **M** plan). Catch the moving tray, hand the essential file to Iva, and select what else to carry out. The low aisle closes. A heavy box needs the wide path; the smaller load can also cross the narrow walkway. Either existing Noční handover supplies its own opener if played in the same session. [Playable treatment](13-Kotelna.md).
