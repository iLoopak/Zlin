# Ordinary car entry and exit: doorstep, not a cutscene

The old display override moved the hero towards a seat assigned by the
approached flank. After an exit it pulled the hero back to that fixed car
while movement had already resumed. The camera, vehicle, ground position,
delivery state and input were independently committed correctly.

The new display-only handoff bends the legs at the actual sill, and settles
onto the accepted pavement with a maximum 22 cm inward offset. Motion
immediately releases it; a quick accelerator or a repeated interaction
cancels the presentation, not the action. Where a blocked or unsuitable
flank has no clear decorative swing the accepted game action is shown without
one. Opaque cars do not gain an interior or a visible passenger-side driver.
Existing Odvoz/Noční service animation ownership is retained. The still
setting disables the ordinary transition. No camera, tyre, collision, audio,
mission, door choice or vehicle permission is changed.

## Compare in the existing player

After making the macOS player in the usual way:

```sh
./check.command doorstep 1280 720 -rideTransferCheck
```

Look for the `ROUTE PASS` line and four matched A/B crops in
`Checks/doorstep`: first with E at the car door, then E followed immediately
by a sprint. Both variants use the original crossover at Ranní, same inputs,
same simulation tick, and a matched camera and time of day. The check freezes
ambient traffic for the exact A/B comparison, temporarily adds a blocked
exit and a separate blocked decorative leaf, checks both flanks, verifies
pause and the still setting, and tests the actual Ranní delivery interaction
including parcel ownership. For an ordinary-camera pass, also start Volná
jízda, use E at the crossover, wait for it to close, and repeat while pressing
W or Shift. No new input.

The C# playback check compares identical 90 Hz physical traces at 30, 60 and
144 Hz and an uneven frame pattern. Its measured quantity is world-space
distance from the displayed actor root to the accepted collision capsule
during the sprint exit, not a claim about a new collision radius. Native
mesh occlusion and final camera composition need the actual Unity player.
