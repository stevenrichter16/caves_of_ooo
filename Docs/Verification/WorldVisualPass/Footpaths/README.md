# Where the paths lead

December 18 • seed 65 • Spread • follow-up to [River Meadow](../RiverMeadow/README.md)

## What to fix

Steven asked why a path looked like a ladder. The first river walk had cross links everywhere adjacent path cells touched. The [flower](../FlowerMeadow/README.md) and [croft](../Fallow/README.md) walks were built from similar groups of stops. I checked all four on the same world, at ordinary desktop zoom.

The Spread has [local harvest customs](../../../../Lore/History/03_History.md#L128) and [everyday magic](../../../../Lore/History/09_Magic.md). The charm-flowers already belong here. A worn way can take you past the token dish to something worth carrying home. Nobody needs to tread a circuit around a bare patch of grass just to make a landmark.

| Earlier idea | What the first walk showed | Revision to try |
|---|---|---|
| A fork around the flowering tree | One small square at local (23,8). The long east leg stopped far from the crate. | Pass the offering place on the way out from the cart. Add a branch only for a usable stop. |
| A crescent around the grove | A closed circle crossed open ground and ignored the steps out. | Enter near the stump, choose a side of the trees and meet the stair approach. |
| A way through the gate | All three ends stopped in open grass. | Join an approach, storage and the stair. Follow an actual opening between hedges. |
| Two flanks at the thorns | There was a spur at (56,3) above the cover. | Keep both ways around the trees and prune the tail. |

## How a trail forms

The meadow and croft builders work on the largest connected stretch of unoccupied grass. They look for things the world actually put down. A strongbox, a shrine or a way underground can anchor a route. A border approach can serve when a side has no stop. Connections face inward so a traveler can reach a stump without first walking around it. The reed ring around a shrine can leave only a diagonal approach.

A trial walk from the flowering tree ended in a ten-tile leg to a berry bush. That made a small forage stop look like the main job of the meadow. The revised design leaves that grass alone. At the crescent, two ways around the trees meet on the way to the steps. At the old stand, use the crate or follow the outside of the northern hedge.

The builder prunes blind ends and short circuits, checking that the remaining arms still connect. It does this before marking soil or fitting flowers. Only fresh routes receive the wear marker. Earlier grass keeps its old joins and appearance. A stair can gain a clearer sprite on an existing visit without changing the map, destination or interaction.

The renderer draws the bend into the ground tile itself. Straw breaks up the warm earth around the fields. Petals and a thinner band of trampled grass run through the meadow. Three variations on each of sixteen joins per surface, plus one stair tile, live in the existing day and dusk atlas. No new per-turn route search or path overlay.

## Checks on fresh creation

All 735 selected EditMode cases passed in the isolated copy. This includes the six-seed pass on 154 actual layouts across seeds 1, 65, 817, 1729, 3391 and 88041. There were 36 groves, 37 rises, 61 lanes and 20 thorn circuits.

The new checks read the finished floor and its neighbors. All 154 had connected joins, no two-by-two blocks, at most one circuit, at least two stops or exit approaches and no blind ends. All 20 thorn circuits retained an alternate route. Existing checks still require the four border crossings, supplies, plants, reserved sites and encounter behavior. This is a sample of procedural worlds. It cannot establish how every possible seed will look.

## Four foreground comparisons

Seed 65 in the private Mac player. Each pair shows the earlier generator above the revision. They use the same source save, order of arrival, controlled daylight, camera and scale. World map placement is staged. The walks, attacks and item exchange use ordinary actions. Dark areas are behind cover.

### Flower Meadow (9,9) • the offering path

![Before and after at the cart, dish and tree](fork.png)

The old 96 tiles included a square at (23,8). The new 74 run from (12,4), beside the strongbox, to (74,9), diagonally against the river shrine. I inspected the joins and walked west from the middle. On a later attempt a sari-snake killed the player at (35,10) before reaching the dish. The private recorder tried to query the dead player and stopped accepting commands. I closed that test process, preserved the preceding quicksave and verified it in a fresh process. The full walk to the shrine remains unverified.

### Flower Meadow (10,9) • a reason to round the grove

![The old ring above and the stump, sack and steps below](bank.png)

At the west end stand on (17,20) by the stump. Take the southern path to the sack at (54,17) or walk on the high side. Both lead to (59,6) by the descent. The tiny triangle has become four steps with a strip of yellow cloth.

![Following the last leg from the junction](stairway.gif)

From a controlled start at the east junction (52,12), 13 walking turns brought the player to the stair. I changed the clock from day to night, then walked onto (60,6). No descent to a different depth was tested.

![Same landing in controlled daylight and at night](stairs.png)

### Fallow (8,9) • through the gate

![The abandoned field above and its new path below](gate.png)

The west approach at (2,12) connects the sack, the hedge opening and the stair at (54,5). The trail ends one step west of the stair. The eastern field stays open and unmarked. Dark ground behind the tall hedge conceals part of the track on arrival.

### Fallow (7,11) • between the crates

![A sari-snake at the gate](fight.png)

![The thirteen steps from the stand to the southern crate](approach.gif)

The two ends near the crates are (11,17) and (39,18). The far arm ends by the steps at (74,18). I followed the track from (44,12) through the gap. Rejoinder hit a sari-snake for three and five. It retreated and lost sight. At (39,18) my pack was too heavy for a dagger. I left two dried meat in the crate and took the dagger. After Continue I opened the crate again and found the two pieces of food.

## Desktop cost

The four rows follow the order above. Values are earlier → revised. Timings in milliseconds refer to the instrumented render pass. Each approach took one full paint and one fog upload. Each walking sample is four steps with four full paints. The last sample also had one incremental paint on both builds.

| Site | Arrival ms | Mean paint ms walking | Writes per paint walking | Fog cells and uploads walking on both builds |
|---|---:|---:|---:|---:|
| Offering path | 6.41 → 5.89 | 3.04 → 3.07 | 473 → 475 | 161 / 4 |
| Grove | 4.42 → 4.80 | 2.62 → 2.58 | 291 → 291 | 30 / 2 |
| Gate | 4.64 → 4.69 | 3.28 → 3.13 | 394 → 394 | 357 / 4 |
| Stand | 4.29 → 4.34 | 2.67 → 2.61 | 339 → 339 | 409 / 4 |

No paints or fog uploads over 410 idle frames before and 412 after. Opening the crate menu or failing the weight check also produced none. Taking the dagger and closing the menu checked 80 cells, wrote 53 and uploaded no fog in one 4.46 ms incremental pass. Night required one 3.79 ms full paint without a fog upload. Full movement paints still check 2,000 cells. The timing differences are mixed. No speedup claimed. The existing ComputeBuffer disposal warning remains at quit. No long memory soak.

## Returning

The pre-change save and its reload agreed on all 1,996 surveyed rows at (7,11). Returning from there to (9,9) kept exactly the 96 old track coordinates, including the old square. Fresh generation there gives 74. The new save at the stand matched all 1,996 rows on first reload. After the trade, the saved crate approach at tick 39,960 matched all 2,093 rows on another reload. These are sorted survey comparisons, not binary file checks.
