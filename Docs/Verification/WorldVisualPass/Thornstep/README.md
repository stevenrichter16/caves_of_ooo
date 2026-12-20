# Thornstep · harvest crossing and flower garden

December 20 · The Spread · Seed 65 · [Watch the walks](Thornstep.mp4) · [Address review](../Wayside/AddressReview.md#spread)

## A way over the thorns at (8,1)

The hedge splits the surviving grain from the crate. Climb at (46,21), cross above two living hedge cells and cut the ripe row at (54,17). Leave east at (59,18), or take the harvest back over the hedge and down to (54,23). The packing apron has a sack, the crop has a basket and the original crate stays on the ground. The hunt and merchant still have their own space.

![Same camera before and after the Fallow crossing](croft.png)

The walk packed one grain. Continue restored the actor at (54,18) on the high field at tick 39820. All 2,240 survey records matched. The return followed the bridge and front stair to (54,24) on the ground.

![Ripe and cut, with the picker in the same place](harvest.png)

## Water and berries at (9,1)

The garden rises on either side of the path to a farmer's house. Climb at (30,15), walk past the original berry bush at (34,15) and cross the boards. A cistern and an empty skin stand on the east bank. Exit south at (45,21) or east at (48,15). The six deck squares over the approach also work as a passage underneath. The lower path and cave remain open.

![The garden before and after, with the farmhouse to the right](garden.png)

One drink left two measures. Picking up the skin and filling it took both. The top of the cistern changed and the loose skin disappeared. The cave at (65,7) had two live vipers. A dagger thrown east from (65,8) dealt eight damage, killed one and awarded nine XP.

![Cistern and skin before and after use](cistern.png)
![The cave entrance before and after the throw](cave.png)

## A different hedge at (12,6)

The high field follows a hedge across the northwest corner. Enter from (17,5) via the east stair, walk west to (7,5), cross north above the thorns, then leave the small far landing at (10,2). The return loop took the west stair and reached (1,5). The stair down to the cave at (14,9) stays on the ground. The first comparison uses the [previous Fallow hunt](../Fallow/README.md) at the same arrival position and time, from a different seed-65 save. The second pair shows both ends of the walk.

![Original croft and the new landing at the left of the map](hunt.png)
![Starting at the orchard and arriving on the far side](ridge.png)

## Check the ground first

The hunt and kitchen populations left some native plants unmarked. The graphics pass now recognizes approved plants without editing the encounters. Comparing the original and art-only worlds yielded the same 2,230 Fallow records and 2,258 meadow records after excluding generated IDs. Only then did the upper placement run. The first raised meadow showed blue placeholders in place of flowers. Drawing the unmarked plants directly in the upper renderer fixed the flowers without altering any protected plant tags. Both surfaces now use the softer turf painter with a little straw on the croft.

![The original hedge and its restored foliage before building](ground.png)
![Original and restored meadow plants on the ground](bells.png)
![The early placeholder bug and the corrected flowers](flowers.png)

## Fit and access

[Generation](../../../../Assets/Scripts/Gameplay/World/Map/Zone.Thornstep.cs) runs only on eligible, nonlegacy wilderness visits after population. It tries the existing crate or berry bush first. On a different layout, it measures clear aisle length, checks live thorns or flowers and looks for a far landing on the opposite side of the hedge. A failed fit must leave the ground and its occupants intact. The rise can use solid earth or a span. Both share one walking height.

[Movement and persistence tests](../../../../Assets/Tests/EditMode/Gameplay/World/ThornstepTests.cs) check the four ground exits, arrival, cave descents, every passable upper square and actual stair travel. Both featured routes also kept a way down when a snake occupied an exit. These counts are generated cases, including repeats of the same address across seeds.

| Seed | Hunt crossings | Kitchen gardens | Span squares | Descents |
|---|---:|---:|---:|---:|
| 1 | 5 of 5 | 0 of 0 | 10 | 4 |
| 17 | 3 of 3 | 1 of 1 | 6 | 1 |
| 64 | 7 of 7 | 0 of 0 | 14 | 2 |
| 65 | 2 of 2 | 1 of 1 | 10 | 2 |
| 777 | 5 of 5 | 0 of 0 | 10 | 3 |

The two fixed layouts fit only two cases. Tracing the actual field edges brought that to 24 of 24 and 790 supported squares. These counts do not predict acceptance on every seed. A blocked fit leaves the site alone.

## Intact rooms

The Old Road infirmary has a through aisle between two side doors and a third door onto the crossing. The mill keeps timber inside a narrow room reached from its south apron. The grain barn has east and south doors. The orchard prep room opens onto the cook's outdoor oven. The produce store in Morrowfast and the summit shelter also use enclosing walls with working leaves.

[Building plans](../../../../Assets/Scripts/Gameplay/World/Map/BuildingBlocks.cs) require walls at corners and jambs. Leave the threshold free of props and extra floor owners. While a person stands on the threshold, the leaf cannot close. New ground camps, hermit huts and farmhouses also put doors in their existing entries. Older saves keep the old openings.

At the west threshold of the infirmary, closing the door took one action. Walking against it opened it. Continued movement passed through the ward to the east cistern.

![Infirmary before and after](ward.png)
![Open, closed and open again](passage.png)
![Mill timber room before and after](mill.png)
![Barn before and after](barn.png)
![Orchard prep room before and after](bake.png)

## Performance and saves

The isolated desktop player ran at 1440 × 900. Captures use the normal game camera, with crops for legibility. The driver staged arrivals, clock and some walk starts. Travel on each route, harvesting, drawing water and fighting used game input. The matching field and meadow runs used the same starting save and clock.

| Renderer sample | Before | Ground art | With routes |
|---|---:|---:|---:|
| First meadow paint, ms | 16.96 | 19.63 | 25.76 |
| First croft paint, ms | 4.95 | 6.81 | 8.14 |
| Four steps in the croft, mean ms | 3.01 | 3.93 | 3.28 |
| Return from inventory, ms | 3.98 | 5.74 | 4.46 |

Both idle windows were quiet for 145 frames each. Each arrival uploaded fog once. The four steps still performed four whole-map scans at 2,000 cells each with 260 writes per step and zero fog uploads. Harvest measured 2.74 ms and filling the skin 3.63 ms. These are single-run renderer samples. First paint was more expensive and the full scans remain a performance issue.

The pre-change save loaded at tick 39700. The original flat croft matched all 2,230 records and the previously visited meadow matched all 2,258. Continue preserves the saved floor and occupants. Use a fresh visit to see the new geometry.

## Verification scope

The full run exercised 664 tests after integrating the independent trade changes at `c414c0740`. Eight checks caught two mistakes. We were claiming ordinary two-stair bank identities on special crossings, and the first correction to the flowers changed the protected bank tags. The final version separates the shared turf appearance from the encounter type and leaves flower metadata intact. The targeted rerun passed all 259 cases, including the eight unchanged tests. That gives 664 distinct passing results across the two runs. The entire suite was not rerun after those corrections.

The harvest, water, combat, Continue trials and timings above used the isolated player before the trade merge. The final room and route checks used an isolated player rebuilt from the combined sources. The signed Desktop app excludes the test driver.

The final player reproduced both (8,1) and (9,1) arrival views with zero differing pixels in each 1056 × 600 map crop. The 38-second movie uses those earlier play sequences followed by the second croft and door checks from the combined build.
