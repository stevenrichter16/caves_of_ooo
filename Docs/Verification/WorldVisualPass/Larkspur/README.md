# Larkspur

Two fresh visits on seed 65. These are cuts from the isolated Mac player, with the same 1440 × 900 canvas, desktop zoom and study clock. Comparisons read from top to bottom. The captures below use the actual scene, including the player and the visibility mask.

## A dispensary in the flowers · Spread (10,1)

![The flower belt and crate before and after](herbs.png)

The bend follows the flowers around the existing freight bay. The crate, main track and forage stay below. Some of the original flowers grow along the high path. The southern flight faces the road. Go west through the east door for the antidote, then out the north door toward the two other flights. The bed, chair and medicine shelf stand on individual floor cells. Separate connected town walls enclose the room on all four sides, with cutaway panels and two operable doors. The blue bottle comes off the shelf when the supply is taken.

## A path to the cave · Spread (11,1)

![The buried stair and its open landing before construction](flight.png)

The original cave roll accepted a living hedge because a tag check and physical movement disagreed. In a fresh eligible Fallow, find a clear verge beside an obstructed roll before writing the link. In this case the stair moves one cell west, to (8,20). The cave stair below agrees. The populated zone has 159 hedges. The matched ground surveys show 151 in view before and after. Old visited maps keep their original terrain and links.

![The repaired farm before and after raising the walk](croft.png)

From the harvested field, climb onto the tool end, cross above two standing hedge cells and turn west toward the cave. There is a torch at the southern stair, a hatchet and a barrel with lantern oil at the field end. The brine, pipe, crate and descent remain at ground level. The stair beside the cave is a different way down from the one beside the torch.


## Placement after population

On tighter sites a field route follows the inside of a hedge near a real descent, crossing the thorns to a hatchet and torch. A smaller meadow route follows a patch of living bells close to berry bushes or a viper and carries an antidote. Both versions need three clear approaches. None are inserted on Continue. Earlier successful layouts get first choice.

| Seed | New hedge walks / Fallow candidates | New herb routes / forage candidates | Already raised | Caves on new routes |
| --- | --- | --- | --- | --- |
| 1 | 0 / 1 | 1 / 10 | 2 | 0 |
| 17 | 0 / 5 | 2 / 10 | 3 | 1 |
| 64 | 0 / 2 | 1 / 6 | 3 | 0 |
| 65 | 2 / 6 | 1 / 10 | 4 | 2 |
| 777 | 1 / 3 | 2 / 7 | 3 | 2 |

These are 60 eligible nonlegacy entries across five seeds, including maps without the needed anchors. Ten new walks, 15 earlier rises and 35 flat visits. The smaller variants were checked by generation tests. They have not all been walked on camera.

200 isolated EditMode tests passed in larkfEdges. The first run counted hedges from a visible survey in a whole-zone assertion. The corrected count includes out-of-view hedges. Tests exercise the full generated footprint, bidirectional dry exits, original low routes, stock and reachable work, an occupied foot, attempted permanent obstruction, protected foundations, actual movement and a round trip through save data with a transferred antidote and lantern oil. In the larger layouts there are 88 upper cells including the dispensary walls, and 43 supports plus two hedge spans at the croft.

## In the player

[Play the walk, pickup, Continue, descent and chase](Larkspur.mp4). The square video crops real player frames at 24 fps and holds a few endpoints. The harness set the daylight clock and positioned us for the visits and at the starts of the walks. All stair movements, door crossings, item actions, combat, cave travel and saved returns used gameplay controls. The outdoor geometry, flowering beds, cave, fixtures and stock came from generation. The ground-only check preceded the upper work. The pre-change meadow and ground-only visible surveys matched all 2,415 rows after ignoring generated IDs. Moving the Fallow landing also changed the later position of a crate and pipe run and the shape of the brine patch on the fresh map.

![Blue bottle on the shelf and empty boards after the transfer](bottle.png)

At (10,1), climb from (44,11), pass through the east door, take the antidote at (39,9), leave by the north door, descend west, then cross to the east flight. The shelf transfer logged one incremental pass, 63 checks, 67 writes, no fog upload.

![Dagger hit at the foot of the bank and pursuit above it](chase.png)

A **staged** sari-snake at (34,4) took six damage from a thrown dagger and followed up to (38,4) behind the player at (40,4). The generated forage visit had two marlback scrabblers and no visible viper. The pursuit demonstrates stair use. It does not establish a natural snake spawn.

The first torch pickup left a pale rectangle near the map origin. A newly created tool renderer displayed an unused texture before receiving a frame. New planes now start hidden. Carrying a torch or candle enables only the painted layer. The gameplay and chase at the dispensary were captured before this separate correction, with the artifact outside the displayed crop. The croft pickup and cave walk in the film were captured with the correction.

Across larkfEdges and larkfFlame, 444 distinct tests passed, none failed and one allocation check skipped because the runtime could not see a known allocation. No allocation claim.

![Same equipped torch at the same moment before and after the renderer correction](torch.png)

### Matched rendering samples

Single runs, renderer counters for the active map at ordinary zoom. Timings are indicative. Ground includes the cave correction alone. Lit includes the final carried-light fix. Each arrival did one full pass, checked 2,000 cells and uploaded fog once.

| Event | Before | Ground | Lit |
| --- | --- | --- | --- |
| Meadow arrival, writes and ms | 7,636 / 15.98 | 7,636 / 16.59 | 7,843 / 24.41 |
| Fallow arrival, writes and ms | 6,685 / 5.68 | 6,689 / 5.31 | 6,794 / 8.00 |
| Four movement turns, average writes and ms | 330 / 3.65 | 330 / 3.74 | 330 / 3.67 |
| Inventory return, writes and ms | 6,797 / 4.64 | 6,801 / 4.25 | 6,801 / 4.70 |

The new maps cost more on arrival, especially the meadow. No lower frame cost is claimed. Movement still checked 2,000 cells each time, updating 282 fog cells across four uploads. Inventory return had no fog upload. Across 285 idle frames in the two new scenes there were zero world passes and zero fog uploads. The equipped torch changed lighting and cost one full pass with 383 writes and no fog upload. No long-duration memory study.

Continue on the upper walk at (11,22), tick 39,770, retained the equipped torch and matched all 2,174 visible rows including IDs. Walked down to (8,20), descended to Overworld.11.1.1 and returned to the same square on the surface. The pre-change save at tick 39,700 matched all 2,158 visible Fallow rows and 2,415 visible meadow rows including IDs after revisiting. These are surveys of visible objects, not byte comparisons of whole worlds. The existing ComputeBuffer disposal warning still appears on player exit. Only the isolated build was played.
