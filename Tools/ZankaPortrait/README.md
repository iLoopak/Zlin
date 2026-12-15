# Žanka · voluntary character study

One fictional adult speaker. Two outfits (café and Barumka), two mesh budgets.
**Off unless the player is launched with `-zanka-portrait`.** No replacement of
the original portrait, game cameras, saves, other cast members or default model.
`-zanka-proof` alone only sets up additional cameras in `-lineup`; it does not
choose the model. Omit the portrait flag to go back to the existing model.

## Source and licence manifest

* The *only* third-party geometry in this candidate comes from Blender Studio and
  the Blender community's [Human Base Meshes](https://www.blender.org/download/demo/asset-bundles/human-base-meshes/human-base-meshes-bundle-v1.4.1.zip/),
  [official archive, v1.4.1](https://download.blender.org/demo/asset-bundles/human-base-meshes/human-base-meshes-bundle-v1.4.1.zip).
  [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/); confirmed by the
  embedded text **README**, headed “Human Base Meshes: Asset Bundle - Version 1.4”,
  which declares “All provided assets are public domain under the CC0 license.”
  [Blender project corroboration](https://projects.blender.org/blender/blender/commits/commit/4c4293010c2e21122b54681cd22556b727efbb11).
  Another embedded text, “License”, refers specifically to the Rain Rig
  (© Blender Foundation | cloud.blender.org, CC BY 4.0). **No Rain Rig**, rig
  data, poses, photos, material images or source files from the bundle ship here.
* `anatomy.py` extracts only `GEO-body_female_realistic` head, upper neck and
  one forearm/hand. `sculpt.py` recuts and shapes the face, jaw, neck, wrists
  and fingers; `detail.py` authors the eyes, brows, mouth details and jewellery;
  `groom.py` creates the asymmetric curls, hairline, flyaways and pencil.
  These additions, pigment fields, two-bone weighting and binary baker are
  authored for this project. The right and left hands share one mirrored source.
* Existing in-project artwork `BilyKunCast.png` (Žanka, first row, second
  cell) was a visual reference only. No portrait pixels were projected or baked.
  The rig, lower body, shoes, acting and materials are from this game's
  `9403247e7775af15ba132ec6843e832193926620`. Garment construction evolved
  from the project's `6160a105c43b9ff885dad2660156883e7afea180` wardrobe study,
  with a new neck opening, collar, revised apron, cuffs and sleeves. No face
  or hair of the rejected study is used. Neither upstream commit is required
  as a second patch. CC0 applies only to the base geometry, not the whole game.

SHA-256 (source and outputs):

```text
811f43accbb31a88266d932f8f5563b2d13586fca0ba2693aad1f5fe582b3515  human-base-meshes-bundle-v1.4.1.zip
3c121505651140ceb4d69fd1d8923f7788ffadd81672f5be14845a5f2c75c137  human_base_meshes_bundle.blend
1bdeb8aba48e52dd1d5db9bd7ab75fbda20bf3538525368fafe1c657eea311eb  ZankaPortrait.bytes
506df6c84ec3589611df9737fbee0ee99a0a390c664c505fa362570fea063395  ZankaPortraitStreet.bytes
```

## Mesh and motion budgets

| Preset | Head verts / triangles | One arm verts / triangles | Café outfit total verts / triangles |
| :-- | --: | --: | --: |
| Street (game) | 14,313 / 26,531 | 1,037 / 2,050 | 20,925 / 38,665 |
| Close (studio) | 53,184 / 101,268 | 4,141 / 8,234 | 73,900 / 140,898 |

These are single-figure, non-shadow totals in the offline capture. Each part
keeps 16-bit indices. This preserves existing `UseStreetCast()` at construction,
not dynamic distance switching. Normal play, including the opening, uses
Street. `-lineup` and `-close-cast` use Close unless overridden by
`-street-cast`. Each preset caches one head mesh with the existing material;
the cervical ring blends between chest and the original animated head pivot.
The two arms copy their own positions into the original limb meshes.
The original fallback also handles malformed or missing ZP02 data.
Neither the visual benefit nor the cost of skinning has yet been confirmed
on the target GPU. Check the actual counter shot and ordinary walking scale
before considering any switch of defaults.

## Matte finish follow-up from `fbd883d`

Only the optional groom vertices use Dusk's material slot 23. The exact
existing copper curl silhouette, head positions, indices, normals, skin
mesh and weights are preserved. The alternate finish spreads the café
highlight (exponent 26 → 14, peak coefficient .19 → .044) and uses a
pigment-tinted rim instead of the cool cloth rim in daylight. Materials
for skin, cloth, other heads and the pencil still follow the old path.

The thinner natural fan is sculpted after the wrist instead of changing
an elbow or wrist transform. The original signed index buffer, cuffs,
forearms, stance and pose remain. Maximum finger surface displacement is
13.2 mm in Close. Both mesh budgets are unchanged.

Use `python3 Tools/ZankaPortrait/finish_check.py <directory-of-original-bytes>`
to verify scope, stable face/groom geometry, original wrist and triangle
integrity against the two assets from `fbd883d`. For a matched Blender
comparison rerender the old and new **opt-in** mesh dumps separately, with
`compare.py --views portrait,profile,palm-side --matte-proof` and
`--views counter,turn,counter-hands --cafe-proof`. The latter approximates
the in-game overhead lamps but is not a Unity frame. The gameplay
walk/back/café views stay at 1:1 pixel crops. Comparing the old and new
opt-in arguments in different native builds is required to verify shader
import and the actual counter light. The no-flag model is still the usual
stock control, not the pre-finish alternate.

## Reproduce

From the repository root, no network or new art needed to run the checks:

```sh
Tools/ZankaPortrait/verify.sh  # .NET 8; outputs Build/PortraitCheck/
Tools/ZankaPortrait/proof.sh   # Blender 4.3; after the rig lab
```

The lab uses real cast code and simple Unity math/mesh stand-ins, not the
Unity runtime. It compares all 304 pose records per tier (120 counter,
180 walking, four intro samples based on RanniIntro.cs), checks normals,
indices, bone weights, pivots, control characters and five fallback cases
(missing asset, bad magic, truncation, non-finite position, invalid index).
The renderer builds 24 diagnostic images: two variants × six street views
(two approximate counter lights plus four neutral) and six detail views.
`walk`, `back` and `cafe` are pixel crops of a 1440 × 833 frame, not zooms.
The 6.12 s counter sample estimates the Dusk shader; it is **not** the
exact timestamp of the native regression shot or a Unity capture.

For the decisive in-engine A/B, use one separately compiled Mac test player:

```sh
./check.command zanka-control 1440 833 -lineup -zanka-proof -batchmode
./check.command zanka-candidate 1440 833 -lineup -zanka-proof -zanka-portrait -batchmode
./mission.command zanka-ranni-control 1440 833 -storyCheck -batchmode
./mission.command zanka-ranni 1440 833 -storyCheck -zanka-portrait -batchmode
```

Compare `Checks/zanka-*/zanka-{portrait,profile,apron}.png` and both
`r00c-zanka.png` frames. Check the neckline while turning, apron clipping,
head at the counter, back silhouette and no visual change to other speakers.

For a **fresh rebuild of the two assets only**, extract the pinned archive
outside the project, point `BASE` to its .blend and run with Blender 4.3.2,
Python 3.12.16, NumPy 2.3.5, SciPy 1.17.0 on Linux:

```sh
blender -b --threads 2 --disable-autoexec --python-exit-code 1 \
  --python Tools/ZankaPortrait/anatomy.py -- "$BASE" Build/PortraitCheck
OPENBLAS_NUM_THREADS=1 python3 Tools/ZankaPortrait/bake.py Build/PortraitCheck Build/PortraitCheck/rebake
for part in ZankaPortrait ZankaPortraitStreet; do
  cmp District/Assets/Resources/"$part".bytes Build/PortraitCheck/rebake/"$part".bytes
done
```

The extractor verifies the .blend SHA-256 before importing the mesh.
Vertex data use little-endian floats for position and normal, four bytes
for pigment RGB and shader class, and one byte for head weight. Each of the
two sections ends with little-endian, 16-bit triangle indices. The 20-byte
ZP02 header contains the vertex and index counts of both sections.
