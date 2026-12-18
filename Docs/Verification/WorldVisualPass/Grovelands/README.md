# Grovelands • the orchard edge

December 18, 2026. Desktop Unity, seed 65. Work in a private Mac player at 1440 × 900. The main Editor and personal saves are outside this study.

## Where to look

The older private save `canShowerSave` starts at (55,10) in Overworld.1.1.0. Its clock is set to a summer rain window, tick 17,430. The six ordinary trees southeast of the traveler look small and much alike in rain. Moving two steps south puts a nearby opponent directly under the northern projection of the nearest trunk. The apple tree at (55,9) is different. Its dapple marks actual cover from dives. Ordinary trees should look substantial and leave that distinction clear.

| Observation | Code checked before drawing | Decision |
|---|---|---|
| Crowns look smaller than a traveler | The old woodland painter has eight variants but confines most leaf tips to the center 16 pixels of a 48-pixel canvas | Draw broader forks, distinct slopes and wet upper edges. Preserve a short form under obstructions. |
| Upper branches disappear at fog | Ordinary trees use the cell immediately north. The summer apple projects nine floor cells and six canopy pieces individually. | Keep the dapple on disclosed floor. Where a whole upper center would be missing, use the live single-cell fruit stage. |
| Three blue strokes in grass | (60–62,16) are three PeatBog sources. The five blue-green tiles in (6,1) hold brine. Neither is the grove's drinking seep. | Join visible, compatible pools at ground level. Keep the seep, ice, mixed liquids and access rules separate. |

## Art study

The input is the live cropped `crownBefore/close.png` at two zoom steps, stored with the study as `crownMedia/plate.png`. The exact concept brief is `crownMedia/concept-prompt.txt` under the local verification run `SoddenShale20261217`. The reference image is `exec-20135831-c956-4777-8226-241a20b16eca.png` in the thread's generated images. The study suggested a wind-bent fork, a high spire and a low umbrella with hanging moss. It used finer strokes than the game can show and its branches overlapped walkable space. The runtime artwork uses original pixel shapes drawn by the woodland painter. All gameplay comparisons below use the game itself.

The grove sign in `Lore/Codex/11_ChoirGroveSign.md` distinguishes the seep and the red growth. Keep edible fruit and red growth readable against cool foliage. The trees here are not new wood species, extra sources of shade or new harvests.

## How the canopy works

A tree owns its existing trunk cell. A clear cell directly north permits a taller silhouette. The upper center gets an independent left and right edge. Each edge checks the same visible neighbor as its branch. Two nearby trees can compete for the same gap. A narrow spire yields to a wider crown. If a wall, actor or another crown takes that space, a rounded half of the same silhouette replaces the squared-off edge. The painter makes the three alternate centers when building the shared atlas. The paired light palettes use identical geometry. Unity cycles the wind poses without moving a trunk, changing game time or rerunning the environment painter.

The first running version clipped a flat edge against a vine wall. The second recovered the whole silhouette but squeezed a spire into a twig between its neighbors. The final drawing sizes each compressed edge by the actual reach of that form. A short apple tree at the fog boundary still uses its seasonal fruit stage on a dappled floor. The rest of the neighbors receive only disclosed information.

## Automated checks

Five new cases in the existing Grovelands renderer fixture check moving crowns and stationary trunks, two trees competing for a gap, summer fruit with a hidden upper cell, and mixed or hidden neighbors at peat and brine. The first run failed all three original cases. Two early test assumptions needed correction. The paint fixture installs a turn manager of its own, and a mixed pool can share an atlas with bare soil. The corrected checks require the actual summer stage and the separate liquid mark. The blocked-edge assertion also failed against the first drawing. The final `crownWide` Unity EditMode run passed 432 of 432 selected cases, including all five. This was a focused regression, with no change to world generation, saves, cutting, combat rules or shelter.

## In the player

Paired views show the earlier game on the left and the new one on the right. Crops and nearest-neighbor enlargement keep the shapes readable. The rain window, survey arrivals, hatchet and snake encounter were controlled. The walk, attacks, chopping, wetness, saving and Continue used game actions.

![The same stand in summer rain](thicket.png)

![Rain moving across the new crowns](rain.gif)

- In (1,1) the older private save returned the same 1,519 surveyed records. Wait once and step south twice to (55,12). Open and close Inventory and zoom in twice. The comparison keeps the camera, weather and local stand fixed. Two distant shamblers moved differently. The loop shows rain and movement in the leaves with the turn clock stopped.
- A staged sari-snake at (56,12) stands immediately above the trunk. Its body and outline remain clear. The fight took three dagger attacks on the final run and two on the baseline. Chopping southeast yielded three timber and the tree to the south filled the gap. Save and Continue in a fresh private player matched all 1,641 sorted surveyed entries, including the missing trunk. These are survey comparisons, not every field in the save.
- The last panel below also caught an existing fallback. A green percent sign represents a venom gland on the corpse.

![Clear path, occupied cell, then the felled tree and drops](duel.png)

![Joined bog near the traveler](peat.png)

At (60,15) step south into a three-cell peat bog, get wet and wade out. Water meets grass at the same height.

![Full fruit when the top meets fog](fog.png)

In (5,1), two trees at the fog line kept their fruiting bodies. Walk three steps north. The neighboring visits were ten ticks apart between runs because of the extra attack. The surveyed (5,1) arrangement matched across 1,742 records. The camera and weather matched in (6,1) with different entity IDs after the fight.

![Dry daylight at an L-shaped salt pool](salt.png)

At (28,9) in (6,1) advance to dry summer light at tick 18,060. Walk into the pool and east from (31,11) to (33,11). The traveler picked up brine.

## Desktop measurements

Private runs crownBefore and crownRain. Time is the renderer's reported average per paint, not end-to-end frame time. Writes are per paint. The final chop includes the menu return.

| Action | Paints | Writes before → after | ms before → after | Fog uploads before → after |
|---|---|---|---|---|
| Idle for 1.1 seconds | 0 | 0 → 0 | — | 0 → 0 |
| Wait once | 1 incremental, 49 → 48 cells | 9 → 5 | 1.14 → 1.29 | 0 → 0 |
| Two steps | 2 full, 2,000 cells each | 532 → 529 | 3.67 → 3.81 | 2 → 2 |
| Return from Inventory | 1 full | 5,835 → 5,744 | 2.73 → 3.05 | 0 → 0 |
| Chop | 1 full | 4,948 after | 3.10 after | 0 after |
| Enter (5,1) | 1 full | 5,460 → 5,442 | 4.35 → 4.32 | 1 → 1 |

The moving rain sample covered 406 Unity frames in 3.38 seconds without an environment paint or fog upload. The walking peak went from 3.88 to 3.96 ms. Small sample times varied and several were slower. Walking and UI return still evaluate the whole view. The separate crownKeep Continue trace over 63.48 seconds included 7,523 Unity frames, seven full paints, one incremental paint and six fog uploads. It included movement. Both the earlier and current players logged a ComputeBuffer disposal warning at shutdown. Long-term memory use and its source remain unverified.
