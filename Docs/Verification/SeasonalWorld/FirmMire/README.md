# Firm mire at the dressing shelter

## Plan · December 18

A dry interval in Stillness draws a temporary raft of reed roots together across the shallow end of a real pool. Let a light traveler see their burden against a 48 lb limit before taking the shortcut. A heavier party still has the dry bank or ordinary wading. Hold a softening crossing under an occupant and belongings. Do not create, duplicate or drain liquid. The player can leave the entire opportunity alone.

* Ready. Existing Sumphold bog country and peat cutters in Lore/History/02_Geography.md, existing camp, wet crossing and dressing shelter. In the older seed 2 game the approach from 53,7 is clear and the dry route reaches 53,2 in 13 actual steps, at 40 HP. A five-step wade back cost 5 HP. An independent dry Stillness control from the same save also took 5 damage.
* Correction. The north lip at the Works is a solid bank. Keep it intact. The shelter has two usable landings near the sumpsieve crop. PeatShelfPart actually displaces water and exposes salvage. This mat floats over the same pool, with no salvage. The existing deck check only recognizes one bridge. Cover only the real source for supported steps. Preserve other spills and hazards. Respect equipment, carried goods and attached cargo, and include a proposed parcel before the porter sets out.
* Sequence. Prove movement and a dry alternative first. Then check changed loads, interrupted travel, weather, cargo, occupancy and persistence. Use the same state in the reader, art, movement and route checks. Focus the first trial on a four-tile strip and keep elaborate erosion, wider map support, dormant species and Low mire for separate studies.
* Performance. Use existing world time and bounded local reconciliation. Cache connected original pixel art and animation frames. Check idle passes, UI return, walking and the last step off the strip, including fog. Preserve actual lighting and visibility refreshes.

## What changed

In Stillness a second consecutive dry weather window brings a mat of roots to the surface of the dressing shelter pool. The shortcut takes five steps between banks. Look at the first tile to check your current load. Gear worn or carried, nested contents and anything being dragged count. A porter considers the packed box before quoting the route. Ordinary land stays open to heavy traffic.

![The old open pool and the same pool with a strip of firm roots](roots-bank.png)

![Look at the same square with a 32 lb load and a 49 lb load](roots-loads.png)

The roots break up during rain. A traveler who entered dry can leave in either direction. A fresh arrival can wade, at the ordinary cost. The mat settles out of sight once the last occupant and loose goods are clear. The four original sources still have 60 measures apiece.

![Five steps north with rain starting on the third step](roots.gif)

![The crossing under the traveler and the same pool after leaving](roots-rain.png)

## Play and safety

Private Mac player, foreground, 1440 × 900. The older seed 2 slot came from the west walk into Overworld.15.7.0. Find the crossing at 53,7, looking north. The clip combines actual steps on either side of a save and Continue, omitting the loading screens. The private clock was advanced to the relevant windows. The weather followed the seed. Normal movement advanced each step by ten ticks. No change to season duration.

* Before. On the spring approach, four west, two northwest, one north, two northeast and four east reached the other landing with full health. Wading back cost five. The Stillness control at tick 73200 took five damage going straight north. The first new player build also showed open mire in that slot. Generation reservations are transient. Checking the district plan and original surviving pools fixed the loaded map.
* After. In the final probe the ordinary wait from 56 into 57 exposed the mat. At tick 73200, 32 lb including three pieces of timber went north and back, still 40 HP. Adding 17 real pieces through the test driver gave 49 lb. Look warned about the limit. The dry walk worked with that load. Five steps back through the same pool left 35 HP. The shape, volume and location of the pool did not change.
* Interruption. An earlier probe saved at 53,4 in rain at tick 73800 with a valid dry step. The sorted 1,354-row local surveys matched across Continue. The next two north steps ended at 53,2 with 40 HP. The roots were gone. The traveler crossed to Overworld.15.6.0 and back. The earlier probe used a punctuation mark the sidebar drew as a question mark. The final readout uses plain punctuation and names the roots over the mire.
* Automated. Four movement and navigation cases first. Three failed before the change. Added missing generation markers, replacement pools, drained water, fog, grounded goods, exact load, attached cargo, increased burden after entry, the rain exit and a real clay parcel quote. A worker with 43 lb of baggage quoted five steps with a five-pound box. A pound more sent the quote around the bank. The ordinary four-direction route between exact landings takes 17 steps. No fare or goods changed hands in the quote check.
* Limits. One sheltered pool. The courier price and routing were exercised in tests, not a live paid delivery. The harness attached a load in the weight test. A live sled crossing, combat on the mat, night visibility and another seed remain open. This first pass used controlled time. It does not establish how often an ordinary player will find this crossing. No claim of a fully tested seasonal calendar.

## Rendering and performance

Four linked sections, three poses each for firm and sinking roots, lit and dusk palettes. The tile animation uses cached frames. Fog remembers water. The world checks up to four bound pool owners here at turn end and on entry. A transition requests a refresh for changed cells and their joins.

| Same bank, normal zoom | Old pool | With roots |
|---|---|---|
| Idle for one second | 119 Unity frames, zero map passes or fog uploads | 120 Unity frames, zero map passes or fog uploads |
| Five steps north | 1,986 writes per pass, 7.24 ms mean | 1,986 writes per pass, 7.39 ms mean |
| Fog during walk | 1,146 cells, five uploads | 1,146 cells, five uploads |

These are short runs on the same Mac. Walking still triggered full map passes. The wait that raised the mat took one incremental pass, 677 cells considered, 529 writes, 8.97 ms and no fog upload. Other turn changes can share that pass. Inventory return took one full pass, 11,219 writes, 7.58 ms and no fog upload. The existing ComputeBuffer cleanup warning appeared on exit. These timings do not establish a speedup or rule out leaks.

## Delivery

The private runs are under SoddenShale20261217 in crustScout, crustBaseline, crustBank, crustBack and crustFine. The retained instrumented app is crustFinal. The game code in the desktop Stillness build (e11ffed10) was checked against main plus this change, excluding pending housing and camp edits. Unity reported zero errors and four warnings. The universal Mac executable, signature, identity shared with Rainfall and presence of the new classes were checked. The game was exercised in isolated copies. The desktop executable was left unopened, with the personal slot untouched. The Rainfall release remains available.

The focused run `crustCargo` passed 92 of 92 cases before final readout cleanup. The separate `crustWide` run used the same source selection as the desktop build. Of 1,481 cases, 1,477 passed, including all nine crossing checks. Three allocation checks were inconclusive because the counter missed its positive control. The single failure was the 3D model survey in Overworld.17.7.0. Its test name and message matched `frogParent.xml` exactly. [The older study](../Reedfrogs/README.md) records the baseline. The missing models are AbandonedFieldWorkRig and PeatWorksStillCase.
