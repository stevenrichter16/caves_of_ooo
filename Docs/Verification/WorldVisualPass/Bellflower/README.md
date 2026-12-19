# Bellflower · The fork and the crescent

December 19 · Seed 65 · [Walk both meadows](Bellflower.mp4) · [Original meadows](../FlowerMeadow/README.md) · [Why the paths are here](../Footpaths/README.md)

## The offering trail at (9,9)

![The sign and token dish on the old path and on the flower bank](Fork.png)

Follow the tread east from the overturned cart and strongbox. At (32,8) the trail touches the recessed front steps. Go north to read the sign and look in the dish. Walk behind it and leave by the short east stair at (33,5). The flowering tree, steam vent, river shrine and continuous route through the middle stay below. The ground path still reaches the other side without requiring a climb.

## Inside the crescent at (10,9)

![The turn towards the sack before and after the bank](Crescent.png)

From the hollow stump at (16,20) the southern way around the grove takes you to the sack. At the end of the path, turn south one square for the side steps at (53,18). Open the sack from above, cross the turf and descend towards the lilac flowers. The route north of the trees still leads to the cave entrance at (60,6).

## Where the fruit grows

![An existing berry bush at the southern edge of the fork meadow, before and after](Pick.png)

A second, separate rise can carry an existing berry bush. The two side stairs give a way out when an animal stands on one approach. Ground separates the picking hill from the other stop. Both tops stand exactly one block above the meadow.

## Rules and checks

The [Spread](../../../../Lore/History/03_History.md#L128) keeps its [everyday magic](../../../../Lore/History/09_Magic.md). The lasting charm-flowers keep their identities, colors and coordinates. The offering and orchard sketches guided the shapes. All the pictures on this page came from the Mac game.

Only newly populated, eligible wilderness can change. The builder tries to lift a real stop with the turf under it. An offering dish brings its paired sign. A sack gets a short return beside the path. A fruit patch can form independently. No goods are added. Each site must leave ground crossings open, keep old dry routes connected outside the footprint and preserve access to nearby supplies. Every walkable upper cell must connect to both stairs on its own bank. If the placement fails, the original meadow remains.

The initial two movement tests failed on flat ground. Three paths then lost a destination in the first round. A path ending beside a lifted object now needs a real stair foot within one square. The tests check a reversible step there, then independently walk the entire floor. They put a snake on each exit in turn, test an alternate route, remove a container, save with the player on that spot and check access again after loading. Attempts to wall off stairs or remove their supports fail.

| Seed | Raised / ordinary meadows | Two rises | Upper cells | Ground cave entrances on affected maps |
|---|---:|---:|---:|---:|
| 1 | 2/16 | 0 | 29 | 1 |
| 17 | 3/16 | 1 | 46 | 2 |
| 65 | 4/15 | 2 | 85 | 3 |
| 1729 | 2/14 | 0 | 32 | 0 |
| 88041 | 2/16 | 0 | 23 | 0 |
| Total | 13/77 | 3 | 215 | 6 |

The five-seed sample follows assignment order. The featured pair also ran separately. The first focused Unity run passed all 78 checks. Adding a shorter fruit patch alongside the two longer shapes brought the sample from 8 to 13 raised meadows. The expanded run passed 105 checks, including first and last item changes in the sack and dish, Loamyard, Fallow, Hedgerow, path wear, slingshots and movement.

## Visible slopes

![The first raised fork above, the revised edge below](Edge.png)

![The first raised bend above, the revised edge below](Turn.png)

The first pass blended into the grass along the far and side edges. The outer corners now carry the slope around from the front, with a light grass crest, a darker band of roots and a narrow line where it meets lower grass. At the stairs, the crest parts to leave a landing. The upper flowers use the same bell clusters as those below. All exposed edges belong to a single rise. The renderer prepares the terrain when the map opens and reuses its tiles while walking.

## Foreground checks

The isolated Mac player used seed 65 at 1440 × 900. The private driver set the arrival points, the clock and selected walking starts. The matched stops used tick 39,660 at the fork and 39,700 at the crescent. Movement, interactions and combat used game controls.

The matched arrival surveys agreed on coordinates, object IDs, blueprints and recorded physical state for 2,353 entries at the fork and 2,203 in the crescent. The visible surveys counted 332 and 191 flowers. The independent generation tests counted all 339 and 191, including flowers the player could not see.

On the crescent, the player approached from (52,18), opened the sack from (54,18) and took the dried meat. It filled the pack from 20 to 22 pounds. After saving on top, Continue restored all 2,206 surveyed entries. The sack stayed empty. The player walked down to (56,21), returned via the front steps and dropped back to the path via the west side.

![Two vipers on the picking hill, then the player back on the ground](Vipers.png)

For combat, the driver moved the player to (11,10) on the western side of the map. Six steps west took the player up to the berry bush. One viper reached the high grass while the other was on the east step. A bite caused confusion and poisoning. A five-point counterattack and a three-point dagger hit killed the first viper. The player left by the west stair to (1,9) with 19 HP as the second viper reached the bush. Neither creature was placed by the driver.

The earlier, flat version of the crescent matched all 2,203 surveyed entries on Continue. That visit kept its original terrain.

From a second controlled arrival at the fork the player climbed from (32,9), opened the dish from (32,7), took two gold and a rainward bead and went east to (34,5). A sari-snake attacked on the return. A counterattack and bleeding killed it. The player gained a level and walked back down to the starting square.

From (59,20) the player climbed the southern picking hill. Harvesting one wild berry from (62,20) left the same charm-flowers on (62,21). The player walked down the other side to (69,21), crossed back and saved. All 2,359 entries matched on Continue. The bush stayed gone and the player climbed and descended again. In a separate light check the clock moved ahead to tick 46,260. At dusk the outline still reads clearly, although the flowers on the upper surface draw darker than those on the ground.

## Matched render checks

The first number is the old flat meadow. The second is the shipped layout. Each row is one short sample on the same machine.

| Action | Tile writes per paint | Average map paint (ms) | Fog cells | Fog uploads |
|---|---:|---:|---:|---:|
| Fork arrival | 7429 / 7497 | 7.80 / 10.80 | 2000 / 2000 | 1 / 1 |
| Three steps east | 474 / 462 | 4.04 / 3.21 | 127 / 127 | 3 / 3 |
| Inventory return | 7518 / 7470 | 7.16 / 5.02 | 0 / 0 | 0 / 0 |
| Crescent arrival | 6873 / 6933 | 5.14 / 5.98 | 2000 / 2000 | 1 / 1 |
| Three steps west | 296 / 294 | 2.60 / 2.94 | 15 / 15 | 2 / 2 |

The five matched idle windows recorded zero paints and zero fog uploads in 607 frames before and 601 after. Both arrivals took longer. Movement still checked 2,000 cells per step. Emptying the sack checked 46 cells and wrote 35 tiles in 1.04 ms. Emptying the dish checked 64 and wrote 41 in 1.29 ms. Harvesting the berries still needed a full map pass and 461 writes in 3.10 ms. None of the three actions uploaded fog. These are short measurements and do not establish a general speed improvement. The existing ComputeBuffer warning still appears on exit. There was no long memory test.
