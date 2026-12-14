# Ranní | front, studio and roof

The café at the player start is a fictional tenant in Svit parcel 227337152,
not a reconstruction of a specific business. The existing factory wings, survey,
doorway, sightline triggers, seats and interactions are unchanged.

* **RanniStreet** appends to the café's normal solid mesh. The pastry window
  and rising-sun bezel dress the previously blank east return. Folded cloth,
  braces, brass bands, readable canted signage, lamps, threshold, pots and a
  menu frame the entrance. The sun reappears in a five-print valley sequence.
* **RanniCrown** is the entire disappearing volume: splayed concrete piers,
  recessed studio windows, tilted casements, blinds, zinc seams, barrel lights
  and the roaster hood. It uses the existing weather-aware MarketShelter shader
  on the café's own roof material. Follow still owns the single renderer and
  its opacity. No post effect, global material or gameplay camera was changed.
* Both meshes use the existing ZCK1 loader. If either is missing/invalid or the
  shelter shader is unsupported, the previous complete façade is used. No new
  scene objects, dynamic lights, third-party textures or runtime font dependencies
  are needed. Letter meshes are baked from the repository's OFL Barlow Condensed;
  see District/Assets/Resources/Dispecink/barlow-condensed-OFL.txt.

From the repository root (Blender 4.3.2; the optional .blend is a working copy):

    blender -b --factory-startup --python-exit-code 1 --python Data/RanniArt/bake.py -- --blend Build/RanniArt/studio.blend
    python3 Data/RanniArt/check.py

The second command checks the exported bytes, bounds, winding, triangle budgets,
clear door prism and letter orientation, without Blender. Coordinates are local
to the existing 180°-rotated tenancy, in metres; do not reproject or drape them.

After rebuilding the macOS player, use the same camera and light for each pair:

    ./check.command ranni-prev 1440 833 -castCheck -ranniArtBase -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
    ./check.command ranni-next 1440 833 -castCheck -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
    ./check.command ranni-proof 1440 833 -proof -atmoTime 12:40 -atmoWeather dry -atmoWet 0 -batchmode
    ./check.command ranni-route 1440 833 -fast -atmoTime 18:50 -atmoWeather dry -atmoWet 1 -batchmode

Check RANNI ART installed=True in the new player logs. Compare spawn.png and
door.png, then Svit-close.png in proof. Check the folded door and counter remain
reachable, the crown leaves no orphaned strips when entering, and the wings and
front stay visible. The reference flag is ignored without -streetTest.
