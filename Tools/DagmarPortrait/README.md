# Dagmar Přikrylová · MODUL

One named character, aged 64. The reference is the bottom-left portrait on the
game's original `BilyKunCast.png` sheet and entry 3 in `Narrative/04-Cast.md`.
No portrait pixels are in the mesh. Asymmetrical silver bob, pearls, relaxed
eyes, defined cheek planes, restrained brow and a lifted chin above a slate
ribbed roll-neck. The camel coat is a single shaped shell with turned lapels,
set-in sleeves and one visible watch. No change to the dialogue atlas,
story, desk spawn, movement, height, pivot, physics or camera defaults.

## Runtime and comparison

Adopting this commit includes both baked assets. There is no separate install,
editor package, network download or runtime Python dependency. Rebuild normally.
`BuildRanni` instantiates Dagmar; `DrawRanni` makes her visible when Ranní is
active and the player approaches the MODUL desk. A visit outside the mission
does not spawn a new pedestrian. `-dagmar-original` restores the old geometry.
Missing or invalid DM01 data also return to the original outfit and head as
one unit. Existing Žanka ZP02 data are not interpreted as DM01 or vice versa.

| Construction tier | Head vertices | Head triangles | Resource bytes |
|---|---:|---:|---:|
| Street (normal play) | 11,910 | 21,960 | 477,170 |
| Close (lineup or `-close-cast`) | 40,992 | 78,388 | 1,659,116 |

The cache is per tier, not per frame. The head uses the game's original
chest and head transforms. DM01 uses the ZP02 vertex layout and 16-bit indices
with zero hand counts. No new materials or separate renderers for eyes and
earrings. In particular street is **not** a dynamic distance LOD.

Native macOS inspection, from the project root, after building in an isolated
checkout:

```sh
./build.command
./check.command dagmar-a 1440 833 -lineup -street-cast -dagmar-proof -dagmar-original -batchmode
./check.command dagmar-b 1440 833 -lineup -street-cast -dagmar-proof -batchmode
```

Compare `Checks/dagmar-{a,b}/dagmar-portrait.png` and `dagmar-three.png`.
Omit `-street-cast` on **both** commands for close-tier inspection. Check
the colour of the silver hair in sun/shadow, the neckline during idle and
the actual desk dialogue. `-dagmar-proof` alone does not choose a tier.

## Offline verification

```sh
bash Tools/DagmarPortrait/verify.sh           # .NET 8 + Python 3
bash Tools/DagmarPortrait/verify.sh --render  # plus Blender 4.3.2
```

Outputs go under `Build/DagmarQA` or `$DAGMAR_QA`. Reuses the existing
RigLab Unity shims with real `CastFigure → Dress → StepPose` and
`StudioCast → StudioFrame` sources. Checks pivot positions over 120 desk
and 120 moving frames per tier, mesh dumps at rest and in stride, 7 other
named and 9 ambient mesh controls, lineup capture dispatch, and 5 bad data
fallbacks. The shim uses a ramp, not MODUL's actual street grade.
The optional Blender comparisons use fixed lights and identical poses across
the pair. `dagmar-play.png` is a 1:1 crop of the unobstructed three-quarter
walking lens at 1440×833 looking at the actor; it is not a game screenshot.
These checks do **not** certify native Unity materials, culling or performance.

## Geometry source and deterministic rebake

The only external geometry is the neutral head / ear / neck topology of
Blender Studio and the Blender community's Human Base Meshes 1.4.1 (CC0).
See the [source manifest, licence and checksums](../ZankaPortrait/README.md#source-and-licence-manifest).
The shared extractor verifies the .blend SHA-256. Only its `v` and `f`
arrays are read by this sculpt, not the forearm, any rig or other character's
mesh. Face deformation, skin colour fields, eye and brow shapes, creases,
pearl drops, hair shells, weighted throat and coat are authored here.

For a fresh bake, set `BASE` to the verified extracted
`human_base_meshes_bundle.blend`. Linux: Blender 4.3.2, Python 3.12,
NumPy 2.3.5 and SciPy 1.17.0.

```sh
blender -b --threads 2 --disable-autoexec --python-exit-code 1 \
  --python Tools/ZankaPortrait/anatomy.py -- "$BASE" Build/DagmarSource
OPENBLAS_NUM_THREADS=1 python3 Tools/DagmarPortrait/bake.py Build/DagmarSource Build/DagmarSource/rebake
for part in DagmarPortrait DagmarPortraitStreet; do
  cmp District/Assets/Resources/"$part".bytes Build/DagmarSource/rebake/"$part".bytes
done
```

SHA-256 of shipped resources:

```text
de76c0a5286f10564bf4027c8781e59f946619fd1df1ad513c4b9a92ce906fd3  DagmarPortrait.bytes
cb9dd6c5115a4f5678f61ba4d68e342bcdf196c439677caef579d543817b5fd3  DagmarPortraitStreet.bytes
```
