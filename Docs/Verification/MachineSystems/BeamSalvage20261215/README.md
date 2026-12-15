# Keep the beam or take the wood?

In the Grovelands a sound hatchet could cut a standing tree to the east. Directly north, the same tool offered no action on a loose roof timber with one charred end. The traveler could move its entire 60 lb weight, or walk around.

**C on a fallen beam** and **Pack → hatchet** now offer two salvaged timber for one action. Both warn that cutting uses the entire beam. Hauling preserves a movable obstacle. A passing traveler can still walk around. The choice matters when the traveler wants wood or wants a barrier they can move again. On this walk the clear route around the obstacle was free.

## Matched private Mac walks

The earlier BrushFuel20261215/beam.log and beam-haul.log establish the baseline. One controlled copy exchanged the payload of a pack fire clay for a sound hatchet in a barrel. No claim of finding a hatchet in play. The traveler walked from (37,15) to (28,2) in Overworld.2.6.0. At tick 3610 the old save had beam 7181 on (28,1), tree 4898 east, hatchet 15341 in the pack and one timber 15311.

| Choice | Observed result |
| --- | --- |
| Haul intact in the earlier comparison | Strength 8 required. Taking hold and releasing were free. A south step at Speed 76 took 14 ticks. Fresh Continue kept the beam at (28,2) and one timber in the pack. |
| Inspect and back out | At tick 3610 the same beam, tree, hatchet and stock remained. |
| Cut from C or from the hatchet, on separate copies | At 3620 the beam was gone. Both routes kept the tool, tree and original timber and added exactly two units in 15344. East still offered three. |
| Continue while gripping the beam | C said to let go. The hatchet offered only the tree. Release kept 3610. Cutting then matched the other two runs. |
| Fresh Continue after cutting | Three timber remained and C showed grass. Walking north put the traveler on the former beam square at 3630. |
| Make a fire there in a separate branch | Built an unlit fire at 3630. The original timber went first, for 10 fuel. The next action took one of the two cut lengths, bringing fuel to 20. Continue kept fire 15346 unlit, 20/30 fuel, the hatchet and the other cut length at 3650. |

## Coverage and limits

* The nine declared timber sources share the existing wood cutter. The fallen beam is the only new source. The pallet and field rig keep their existing actions. The barrel, cured body, coffer, frame, anvil and millstone gain none. No material, fire, collision or art rules changed. The normal generator can place this beam in the Spread, Grovelands, Sodden, Ruins, Cave and Jungle. Only the Grovelands had this live comparison.
* An ordinary older beam gains the action when loaded. A removed definition stays removed. Storage, walls, hidden cells, changed yields, ownership, porter reservations, grips and cargo sleds were negative controls. Late reservations on either path kept the source without awarding timber. Overflow on the ground survived a session replacement. Existing grip rollback tests now exercise a real pallet because it allows dismantling while hauled. The same penalty, grip and rollback assertions remain.
* A test setup error in tag assignment was corrected before the baseline. Native baseline had 17 failing cases and 79 passes. All 628 final focused cases passed, including generated shortcuts and presentation checks. Independent design, source and recorded gameplay reviews found no blocker. The fuel follow-up was checked separately by the root. The private Mac build succeeded with four warnings. Pack text is small. The menu captures do not prove every map sprite, every site or controller usability.
* The isolated traveler copy retained tick 24337, zone, cell, HP 11/43, drams, 32 carried entries and checked temper effects through Continue and resave. Four production hashes matched. No public package change, full regression, performance benchmark, Intel execution or Deck claim. Logs, saves and test results are in ~/coo-verification/runs/BeamSalvage20261215.
* Keep the cost of losing a useful object next to the choice. If hauling proves to have no practical benefit where a beam is found, revisit the placement before increasing salvage rewards.

[Cutting the beam gives two timber. Hauling keeps it whole.](01-choice.png) · [The hatchet offers the beam north or the tree east.](02-hatchet.png) · [While hauling, let go before cutting.](03-release.png) · [The world log records two salvaged timber from the beam.](04-output.png) · [After Continue the new campfire still holds 20 fuel.](05-camp.png)
