# Contacts, damage and street fixtures

Start a normal shift, enter a car and drive as usual. There is no separate damage toggle. A small parking bump stops/rebounds off the lower post; a sufficiently strong resolved hit tips an ordinary street lamp over. The toppling pole moves to a bounded resting pose on surrounding terrain, goes dark, loses its upright post collider, and only its low shaft, arm and head obstruct movement. The wider pieces compress if the surrounding space is tight. Cable-bearing trolley supports are deliberately still fixed.

A light contact with an ambient walker brakes the car and produces a stagger. A stronger contact in a clear spot can cause a short stylized lift, then a low ground slide; the walker then gets up and rejoins the same route. Constrained space selects a smaller upright reaction. There are no injuries, bodies left behind, or reward/score for touching pedestrians. Near misses are still normal avoidance. Story actors retain their pre-existing protections. Existing NPC drivers do not initiate an impact sequence; they still slow for the player, other vehicles and pedestrians.

Contacts report an actual supporting point on the convex vehicle shape and use relative velocity normal to the surface. One resolved event affects both persistent car records where applicable (parked car or another drivable car); the receiving side gets reduced damage and its own contact point. Continued overlap does not reapply the hit. Lamps/debris and short reactions are per shift, not written to saved outdoor checkpoints. Delivery restart restores lamp collars, lighting and vehicle health; no duplicated collider or debris survives. Existing resumable checkpoints still enter a fresh city.

## Reproduce

After building locally in Unity:

```sh
./check.command impact 1280 720 -fast -impactCheck -batchmode
./check.command impact-frames 1280 720 -fast -impactCheck -impactFrames -batchmode
./check.command impact-actors 1280 720 -fast -impactCheck -impactActorFrames -batchmode
./check.command impact-fling 1920 1080 -fast -impactCheck -impactFlingFrames -batchmode
```

The check uses an isolated scene component for deterministic fixtures, actual city lamp data for the real light atlas check, and (optional second command) the same URP camera before a calibrated contact, with the lamp down, and after restoration. The actor option adds a matched-camera walk / brief stumble / recovery sequence on an actual ambient route and a front-quarter pairing using the same car and lens angle before and after a resolved collar impact. It is not a clean/after proof of dents on builds without the separate body-wear patch. The body is repositioned at the exact same parked pose after the simulated contact so the mark, not a camera or angle change, is what differs. The hard-reaction option freezes the actual driving camera for the before/airborne pair, then provides a closer view of the same airborne pose, the slide, and return to walking. Capture flags may also be combined. Results are in the selected `Checks/` directory. Add `-contactOverlay` in normal play to inspect the low debris/character envelopes as they change.

Logic verification includes slow/strong impacts, corner-target deduplication and another genuine rapid contact, a near-miss and a confined pedestrian, bounded recovery without overlap or hit tally, original authored lamp fixtures, rearm/reset, neighboring light preservation, and byte-equivalent restored atlas pixels. A CPU test of these pixels does not replace checking Metal/URP look and the rig animation in the real player.
