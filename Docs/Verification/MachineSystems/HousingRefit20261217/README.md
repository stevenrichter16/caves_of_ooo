# Putting a corner back

The traveler was standing inside a workshop in the clearing. They had removed a corner panel to get out to the yard. A warning to leave a way around the wall gave little help with getting it back in place.

| Northwest corner | North after fitting the corner | North after opening the door |
| --- | --- | --- |
| ![Take up the north panel to fit the corner first.](aim.png) | ![The closed door is northeast of the traveler.](together.png) | ![The square now allows one panel.](openway.png) |

## What worked

1. Try to put the corner back. Red. The one panel stays in the pack at tick 4890.
2. Take up the north panel. Fit the corner. One panel remains at 4910.
3. Try to finish with the door closed. Red again. The second instruction suggests opening the northeast door. No time or panel spent.
4. Open the door. The north square is now green. Install the last panel and shut the door. At 4940, C and Examine both read a closed boundary. The 15 panels, bench, box, door and boundary survived a fresh Continue.

In a second run from the same gap the traveler opened the door first, lifted north and placed both pieces together. Same cost and result. Opening alone had failed to solve this corner in the [earlier trial](../HousingBuild20261217/README.md). Advice depends on where you aim. Doors and walls still use the normal placement rules. Seeing a door does not mean there is a path through it.

## Verification and limits

Independent review caught two risks. A dropped panel might be mistaken for a wall. A hidden object could change the door hint if the builder checked whether the door could be lifted. The final preview requires installed pieces and checks normal opening permission. A disclosed obstruction suppresses the door tip. Loose, unseen, foreign, overweight, locked, spiked and braced cases are in the [test and play record](proof.txt). The controller offered B on red, A and B on green. A held press placed one panel. Red no longer instructs a player to confirm. Independent source and replay review found no remaining blocker.

The isolated Apple M5 player used a previous field setup with supplied stock and two snakes moved away. This was a construction exercise. No claim about defense, a roof, hostile play or other hardware. A separate copy of the existing traveler continued and resaved with matching progress, carried stacks, equipment and tempering. The four protected originals matched. No new public app or full regression.
