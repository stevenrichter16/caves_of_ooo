# Cinderhold • the well, the pump and the workshop

December 18 • Two new yard layouts • Foreground Mac test player at 1440 × 900

## What a traveler sees

[The two plans](two-paths.png) • [From the well in both worlds](approaches.png) • [Walk through the north lane](shortcut.gif)

The street between the office and the workshop stays open in both versions. The ruts run past a break in the traffic at the well. The workshop crate moves outside beside a short run of real stone. The town still has two crates. This separates work from foot traffic without creating a dead end. The three new wall cells interrupt sight. The yard has room to go around either end.

- Seed 65, above. The lane branches beside the pump, runs along the north side of the wall, then turns down toward the forge. In the playtest a sari-snake chased the traveler around the end. It landed hits and caused bleeding. The traveler reached the porch at (54,10) with 10 of 40 HP. Brinna stood at (54,9) and blocked the last step. The screen offers cover, never guaranteed safety.
- Seed 2, below. A longer return lane bends under the loading yard. Walked 24 steps from (39,11) to (53,11), rejoining the main road in rain. The workshop doorway is farther east in this world. The diagram includes the remaining walk to the doorway. The playtest stopped at the rejoin.
- Both plans are drawn from generated ground and placement data. The mint line shows a possible walk, with no change to porter routing. Only new towns receive a different yard. The diagrams omit wandering people, encounters and settlement additions.

## Before and after

[Mine pump](pump.png) • [Inside the workshop](forge.png) • [Fire-moss before harvest and on Continue](harvest.png)

The first two pairs show the earlier view above the new one. Same position, camera and seed at dusk. The pump pair compares fresh generations. The workshop pair uses the same pre-change save and steps to (55,9). Townspeople moved independently, including the tinker. The player and snake reached the same cells. These are crops of actual frames. The GIF samples one frame per input, played at five frames a second.

The pump shows its sheared lever, a binding for a patch, or an animated stroke for a working pump. The inspection at (39,9) showed the break, missing repair supplies and submerged basket. Temporary and permanent repair art passed state tests. We did not complete a repair or collect washings in play. The forge has a live flame, the workshop porter carries a pack, and the fire-moss has glowing tips. The workshop floor, roadside grass, cart tracks and iron-strapped stone use the same lighting and remembered terrain as the other regional materials. Reduced the regular clumps in the grass and the bright red speckles on the street after checking the first pass at dusk and in daylight.

From the old town I walked the main road past the porter and used the gather action from (65,12). Two pieces went into the pack and one landed on (66,12). On Continue the tuft was gone, with Take available on the loose piece. No second harvest. The loose item is still small. Some residents in the workshop still have plain sprites.

## What was checked

- Controlled world-map arrivals with private saves, a staged clock and normal movement, interactions, weather and combat. The two daytime worlds had different weather. The existing Mac release and personal saves were untouched.
- Seven initial tests exposed missing art and layouts. Two more caught the old loading glyph. Final Unity run **584 passed**. Includes 24 independent seeds for base reachability, both bypasses across 100 plans, actual tile submissions, custom appearances, removal, hidden cells, changing wall ends, pump stages, roads, shadows, market marks, hazards, other Grovelands scenes and Morrowfast. A standalone run of the same planner with minimal dependencies checked 2,000 seeds. Each layout occurred 1,000 times. No plan object occupied a reserved approach. These were plan checks, not 2,000 world visits.
- Old town, fresh north lane and harvested patch each matched all 2,000 board rows before and after Continue. Visible records also matched at 1,325, 1,320 and 1,229 respectively. The earlier two-step pump approach on the older save matched all 1,301 visible records. No claim of byte-identical complete saves.
- Short idle samples after arrival and Continue showed no terrain paints or fog uploads. Entry and inventory return each still took a full paint. In this pair each went from 4,204 to 4,320 writes, with one additional fog upload on entry and none on return. On the same old save the 15-step street walk averaged 4,418 writes and 18.37 ms per paint before, 414 and 3.91 ms after. The new fog uploaded once per step, previously zero. Residents differed. This measures map paint, not a frame-rate guarantee.
- The north walk averaged 647 writes and 4.37 ms for 26 paints, the south 643 and 3.69 for 24. Each still checked 2,000 cells per step. Gathering in active combat produced one paint, 330 writes and zero fog uploads. No long memory soak. Existing ComputeBuffer disposal warning at exit remains.
- Private evidence under SoddenShale20261217 includes castRed2, castMarkRed, castSecond, castBase, castOldPick, castTwoFresh, castTwoStay, castSmith, castTwoLane, castSouth, castTwoPick, castTwoReturn and castMedia. Only crops and diagrams are included here.

## Morrowfast • existing walks and proposed art

[Study of the routes](morrow-plan.png) • [West landing today](bridge.png) • [At Sella's stall](market.png)

The gate should be visible between its guards as you come north. Use worn pale stone for the approach and make the cistern large enough to see from either street. Coming from the bridge, follow the wear left by loads passing Pell's crates. Keep a quieter path south past the handcart so a crowd at the stall need not block access. The drawing uses the installed scene's collision cells, owner footprints and bridge supports. It is a proposal for how to make the walks visible. Apart from the loading mark shared with Cinderhold, the scene is unchanged.

Walked from (38,10) to (40,1) between the guards in 11 steps, then back through the square to Pell and the bridge. From the west bank (21,14) the market walk to Sella (48,20) took 33 steps. After Continue, going behind the stall took 37. Both brought up her pickup terms, unavailable without the fish. No delivery booked. All 2,000 board and 959 visible rows matched across Continue. See castMorrow and castMBack.

The two posts at (22,14) and (26,15) still have a source I. A letter is visible at the west bank. Keep the bridge, loading space, doors, roofs, footprints, owner anchors and routines. Check each entrance in person before working on the streets. Current 33 and 37 step walks averaged 6,380 and 6,403 writes per paint, 31.16 and 32.39 ms. The north approach averaged 4,154 and 23.50 ms. No idle map paints or fog uploads in the short sample. Reuse these walks as the next baseline.
