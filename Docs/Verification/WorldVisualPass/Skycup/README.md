# Skycup · Summit Scrub and Rim Forest

## What belongs here

The summit is a place to stop out of the wind. I used open shelters where a traveler can get out of a sky-sari’s dive and reach a supply crate from the same floor. The three blocks across the rear form a real stone windbreak. Scrub shelters have a green ridged roof and a bandage. A shingled store holds timber on the forest rim. The adjoining high ground is open. Walls and roof rise above it, but neither offers a second climb.

A separate exposed shelf follows the lee of a dome or tree to one existing tank-brocchinia. Each end offers a way down. The plant keeps its identity and water action. Other rosettes stay on the low route, including those within two steps of a sentinel at generation. There is no extra water source on the rock below. This pass adds no waterfall or transfer between levels.

## Check the ground first

These are foreground player captures at desktop zoom. Each pair shows the original above and the ground update below, before any platforms. The camera crops out the sidebar. Arrival coordinates and the daylight clock were controlled on a private seed 65 save. All 8,883 visible records agreed across the flat comparisons.

![North scrub at 3,2 on tick 39660](West.png)

![Forest rim at 2,3 on tick 39700](Cut.png)

![East scrub at 4,3 on tick 39760](East.png)

![South scrub at 3,4 on tick 39820](South.png)

The stone, joined domes, rosettes, wind-bent trees and low heath use the same grid as before. Only visible branch slices are allowed to cover a neighboring cell.

![Flat forest rim at night with a controlled clock](Night.png)

### Grainfield follow-up

The brine at (61,15) through (63,16) in the eastern Grainfield was a dark L. The new pool tiles connect like material at the same depth. The shallow rim stays level with the rock. The same 2,238 visible records loaded from the previous mining trip. This detail is enlarged three times.

![Old brine above, new shoreline below](Brine.png)

## Placing the shelters

Only a fresh, ordinary summit can receive these two shelves. Population and cave entrances come first. A pair must fit on dry rock off the reserved traverse. The check preserves every previously reachable low square outside the footprint and verifies the first and last step of each flight. It checks every open top, a reachable working position beside each obstacle, nine covered tiles and access to cave stairs. Rejected fits revert to the original ground. Save loading recognizes the marked solid rock and restores protection. The buildings remain destructible.

## Read the building before stepping inside

The first pass had a sliver of bare ground between the three-block windbreak and the low hood over the deck. In these enlarged player captures the old shelter is above the new one. The shingled roof now continues over the actual wall positions, with an open gable, lit lantern and a darker space to stand under. The two gables identify the supplies in the side crate. The supply signs describe the stop. Only the crate holds a removable item.

![Bandage shelter before and after, same player position](Join.png)

![Timber store before and after](Store.png)

The extra eighteen frames for the rear are cached on the zone sheet. The three rear cells respond to changes in the awning as well as the wall’s own condition. The roof line cannot continue over a missing block. Concealing the anchor or removing the roof releases the rear tiles to the normal masonry renderer. The final cloudcapSign suite passed 43 of 43 tests including visibility, wall damage, unchanged frames and removing the roof.

## Normal desktop view

![Northern stop and water, with the cave left open](North.png)

![Timber stop on the forest rim](Forest.png)

![Eastern shelter and the approach to the water shelf](EastShelf.png)

![Southern water between two domes and the shelter opposite](SouthShelf.png)

## Walking the eight rises

[Watch both climbs, the bandage, Continue and drinking](Skycup.mp4). The video uses enlarged live captures. Starts on the world map and at stair feet were staged on a private seed 65 save. The climbs, combat, opening the crate and drinking used ordinary input. The visual test used controlled daylight. Some layouts shift with earlier population and the order of arrival. These are the actual save’s coordinates.

| Place | Shelter walk | Water walk |
|---|---|---|
| South (3,4) | From (47,19) to (47,16), took the bandage from (46,16). Continued on the same floor and descended at (56,16). | From (13,16) to (32,16). Drank at (24,16) from (23,16). The native well action is free. |
| East (4,3) | From (45,4) to (33,7). A counterattack and bleeding killed the sari-snake. The player reached level 2. | From (63,21) to (77,21). |
| Forest (2,3) | From (32,22) to (20,19). | From (48,9) to (68,9). The fresh isolated test had the stair one row north. The in-game focus text identified the correct stair here. |
| North (3,2) | A sky-sari occupied (45,16). Retreated down the front cut at (54,19). Entered from (44,16) later and got past a snake to the front steps. | The western foot was farther out on this visit. Walked from (22,9) to (4,9). |

The eight crossings used the final terrain geometry. The combat still is from that first walk before the roof redraw. In the northern encounter the player took 23 damage, then escaped via the open stair.

![The bird on the top step, with a second exit still open at the front](Blocked.png)

![Taking a bandage beside the shelter](Crate.png)

![One bandage in the pack after Continue](Bag.png)

![Drinking at the upper rain plant](Water.png)

### Continue and second walk

Loaded the earlier upper save in the final player at (47,16), turn 39860. All 2,219 visible rows matched and the inventory showed one bandage. Repeated the south descent and drank on the second rise. Entered the Rim Forest shelter from (32,22), took one salvaged timber from (33,19) and left by (20,19). The old flat Rim Forest save at turn 39700 still had all 2,238 matching visible records. No platforms were retrofitted. A separate fresh run differed by the movement of two summit singers. The matched health sign comparison above uses the same save.

![Player beside the working crate](Rest.png)

![Both new shelters at four times desktop scale](Shelters.png)

## Verification boundaries

Seeds 1, 17, 64, 65, 777, 1729 and 729490642 each ran all four addresses through the populated generator. The 28 maps had 56 separate rises with 112 flights, 3,011 upper cells and 11 paths down to caves. Area per map ranged from 77 to 142 raised cells. Checks included the lower crossing, all exits, the eight plants, wildlife refuges, ordinary movement, temporary occupation, blocked construction, destruction and a save on the sheltered floor. The demolition and blocked-stair scenarios are automated checks.

One existing test expects a group of eleven rocks and plants on a particular shoulder in seed 64. It got zero in both the first combined test and a clean 1710d9ad9 run of the earlier code (124 of 125 passed in cloudcapPocket). That separate StumpSummitPocketTests expectation remains unresolved.

The broader run (cloudcapFinal) passed 477 of 480. Three model lookups in StumpCompositionRenderingTests rejected the new awning. Fixed the optional 3D rendering path for the summit’s fixed canopy and stone wall with existing roofed-stall and wall models. All 191 checks in cloudcapRoof then passed, including those three seeds across 18 native addresses, the live relief material tests and the seven-seed generation sweep. The captures here show the dedicated desktop pixel art. The optional voxel view has lookup coverage only.

The first trim removed every empty single-column shoulder. That lost the entire pair at (3,2) on seed 729490642. Keeping just the water plant failed the same check. The final pass scores complete footprints first. It cuts a tip only if it can expose connected ground, and checks both low and high routes again. All 29 tests in cloudcapLip passed after that change, including all 28 populated layouts, movement and the native rendering recipes. The full 480 were not repeated after the contour adjustment.

## Desktop observations

The columns show original / ground artwork only / final buildings. Each is one player run of the same script. A zone arrival includes fresh work. The new path paints more tiles on arrival. It uses one fog upload at each zone change, whereas the previous material renderer did not use that sheet. Ordinary movement still checks 2,000 cells per step, with fewer writes. These are render counters, not a timing guarantee or a full frame rate measurement.

| Event | Writes per pass | Render ms | Fog cells | Fog uploads |
|---|---|---|---|---|
| North scrub arrival | 6931 / 6960 / 7221 | 36.46 / 10.72 / 18.36 | 0 / 2000 / 2000 | 0 / 1 / 1 |
| Three east presses | 6931 / 368 / 385 | 36.59 / 7.41 / 8.76 | 0 / 0 / 0 | 0 / 0 / 0 |
| Inventory return | 6931 / 6960 / 6956 | 39.57 / 9.82 / 9.82 | 0 / 0 / 0 | 0 / 0 / 0 |
| Rim Forest arrival | 7130 / 7348 / 7601 | 32.86 / 7.54 / 11.75 | 0 / 2000 / 2000 | 0 / 1 / 1 |
| Three west presses | 7130 / 436 / 439 | 34.36 / 5.81 / 6.50 | 0 / 0 / 0 | 0 / 0 / 0 |
| East scrub arrival | 6929 / 6958 / 7155 | 34.14 / 5.24 / 8.43 | 0 / 2000 / 2000 | 0 / 1 / 1 |
| South scrub arrival | 6857 / 6887 / 7186 | 33.55 / 4.87 / 8.59 | 0 / 2000 / 2000 | 0 / 1 / 1 |

No map passes or fog uploads in 849, 856 and 854 idle frames, respectively. The three-step approach averaged 279 writes per pass, and taking the bandage used 69 on one pass. Neither uploaded the fog sheet. Inventory return still does a full pass. The existing ComputeBuffer disposal warning on player exit remains. No long memory soak was run.
