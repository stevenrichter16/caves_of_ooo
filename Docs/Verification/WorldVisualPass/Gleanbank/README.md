# Gleanbank · the four northern farms

Seed 65, first row of the Spread. The private desktop player started from the same saved world each time. The daytime clock and arrivals were staged. The map comparison uses the same camera position at (40,12) and the kitchen close view uses (20,11). The upper areas come from the ordinary world generator. Each flight links ground and +1 only.

[Watch the farm walks](Gleanbank.mp4)

## Kitchen before construction

![Windbreak, oven and cook before and after](kitchen.png)

The cook and oven previously showed as symbols. The existing figure, oven and individual stone wall pieces now use the resident's role and actual location. Look and foreground drawing share the same visible owner. The kitchen stays on the lower road.

## Western loading field · (8,0)

![Storage and the cart lane](west.png)

The grazer still has both assigned rows on the ground. The eastern sack stays at (63,15), now on a 37-cell loading bank. The west flight starts at (60,14). The south flight at (66,16) joins the cart lane. The other sack stays down by the grazing field.

## Two sides of a crossing · (9,0)

![Two packing areas with open ground between](crossing.png)

There are two separate jobs here. The approach inside the northern hedge now serves the crate at (38,9). The existing southern packing yard keeps its stock at (49,18). The two areas have ten and eleven upper cells respectively. The road between them stays open. Each has a side stair and a south stair.

## Wayside provisions · (10,0)

![Long storage aisle beside the opening](screen.png)

Here the hedge leaves one more cell of working width. The fourteen-cell store turns back along the hedge and has a clipped rear corner. Cross from the western approach at (36,7) to the loading lane at (39,10). The cook, oven and camp stay at road height.

## Eastern harvest · (11,0)

![Standing crop and harvest aisle](east.png)

A 57-cell field carries the ripe row at (40,7) and the crops beside it. The western flight at (37,9) and the lane flight at (42,11) avoid the plants. The cave at (16,14), the other ripe row, the hatchet and the eastern freight stay below.

## Generated checks

All 245 selected Unity EditMode tests passed in swathRegress. These are focused checks, not the whole project suite.

| Group | Seeds | Raised | With a cave among raised | Upper cells |
|---|---|---:|---:|---:|
| Last Gleanings and Cooling Work Patch field candidates using Gleanbank | 1, 17, 64, 65, 777 | 40 of 87 | 21 | 1,761 |
| Hedgerow candidates using Headgate, including existing layouts | 1, 17, 65, 1729, 88041 | 65 of 122 | 36 | 1,108 |

Sixteen of the Hedgerows had two independent yards. Counts cover generated candidates across seeds and do not count as individual play visits. Route checks start on dry ground, keep the lower exits and caves reachable, and follow every walkable upper cell. On the four named farms, a player walked each flight in both directions. With a snake on the first landing, the other stair still gave access to the lower lane. Saving on top, loading, descending, attempted wall placement and foundation removal were tested independently on each farm.

## Foreground play and persistence

I staged the walk starts on open ground, then used ordinary movement and actions. I opened the sack, both crossing crates and the five-stack wayside crate. I spoke with the cook on the ground. The western grazer ate at (10,4) and left (16,8) uncut. I took one grain into the pack, leaving zero on the upper row. Continue at tick 40010 restored the player at (41,7) with the row cut. All 2,324 visible records matched. I walked out via the west flight.

![Harvest before and after](harvest.png)

I introduced one sari-snake at (37,10) on the lower ground after Continue. A thrown dagger hit for five. The snake followed the player up the west steps to (39,9) with 9/14 health. The player returned to the lane at (42,12) while the snake was still above at (40,10). No creature was moved directly onto the bank.

![Ground hit, pursuit upstairs and exit below](chase.png)

The earlier farm save at tick 39700 restored all 2,312 visible records. The old western field stayed flat and the player could still walk across the future foundation. These are private gameplay captures, cropped and held for readability. The builds share the same farm seed and camera. The final build also includes the intervening melee update on main.

## Desktop rendering

The four 1.2-second idle windows after arrival showed zero terrain passes and zero fog uploads over 576 frames before and 580 after. Each arrival made a single 2,000-cell pass and one fog upload. Writes changed from 7,228 to 7,302 in the west, 6,642 to 6,665 at the crossing, 6,533 to 6,561 at the kitchen and 7,243 to 7,351 in the east. First western arrival rose from 18.37 to 23.92 ms in this run.

On the current player, two east and two west steps on the eastern road averaged 335 writes and 5.83 ms on the old flat save versus 366 writes and 5.63 ms on the fresh field. Inventory return cost one pass, 7,246 vs 7,203 writes and 7.50 vs 6.31 ms. No fog uploads on those steps or UI return. The harvest cost one pass, 304 writes and 5.15 ms. These are single samples at different game ticks. Movement still checks 2,000 cells per step. There is no demonstrated speedup. The existing ComputeBuffer disposal warning remains on player quit. Long-session memory growth was not measured.
