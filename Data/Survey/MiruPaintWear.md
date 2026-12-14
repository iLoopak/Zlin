# Míru: selective paint wear, opt-in for matched review

Playtest switch: `-miruPaintWear`. Omitting it leaves this and every
other marking untouched. No angle, stripe edge, strip width, stop meaning,
curb, atlas byte, collision, lamp or controller changes.

The existing ZCK1 kit is unchanged. For this pilot, only its ten existing
zebra bands and one stop marking are given an extra in-metre/edge vertex
channel. Stroke widths and grade are from `miru-zebra.py` / its checked
kit; the wear intensity is an artistic choice, not a reconstruction of
current traffic conditions. Uneven coverage follows the simulated lane
directions, a few wheel bands and occasional fine perimeter pinholes.
Most of the white remains sound; abstract detail fades with pixel
footprint, not by driving distance or time. Painted upright props and
all other `Paint` geometry are unchanged. No added texture or overlay.

`Forms.FitRoadWear` takes the site's local horizontal axes and actual
stroke rectangles/individual strength. It validates each intact paint
mesh tile before tagging it; missing/moved/overmixed paint remains
unmodified. Kind 25 reuses the ordinary paint's 11 lighting path; its
metadata is not emission. Its U/V repeats are metre-scale. With the
existing stroke profile there are no completely missing pixels, and
the analytic mask's maximum colour mix toward binder is capped at
31.5%. There is no clip, depth bias, or change in wet/night lighting
permissions. A separate native render review is still required.

## Verification

- `python3 Data/Survey/check-miru-paint-wear.py --preview /path/to/ab.png`
  checks the 74 original triangles, all 11 footprints and 17.462 m²,
  mirror-samples the mask at six scales; preview **is not Unity**.
- A/B .NET runtime harness: 1,134 pedestrian clearance placements each,
  eight original kerb spans and two existing excluded dashes. Same 3,316
  local trajectory poses for seven motor actors and same 2,229 obstacles
  (route `B0D9A7FC50A999C9`, collision `D32F4B32697FBF5B`).
- In a native package, optionally append `-miruPaintWear` to an otherwise
  identical command. Use the same comparison/time/weather options:

```sh
./check.command miru-paint-dry-a 1440 833 -miruPaintCheck -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
./check.command miru-paint-dry-b 1440 833 -miruPaintCheck -miruPaintWear -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -atmoPause -batchmode
```

Repeat wet day (`-atmoWeather rain -atmoWet 1`) and night
(`-atmoTime 22:15 -atmoWeather dry -atmoWet 0`). Check the same three
frames, `01-miru-paint-near`, `02-miru-paint-contour` and
`03-miru-paint-approach`. Distant baseline and alternative should come
together without shimmer; reject if rain/night make a missing line or if
other surfaces noticeably change. Log must show `ROUTE PASS`; baseline
should report `wear=False: 0/0`, alternate `wear=True: 11/74`.
