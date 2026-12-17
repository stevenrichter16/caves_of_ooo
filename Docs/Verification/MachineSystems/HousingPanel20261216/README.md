# A movable timber wall beside a working bench

December 17 · Overworld.12.9.0 · Private Apple M5 player

Can I spend one piece of timber to put something between me and the clearing, finish a tool, then carry the wall on? Before this change, Craft with showed a chest and a camp box. Neither offered a way to block sight. An open camp lets me see the whole approach. This panel costs two actions to make and stand, cuts my own view as well, and leaves a way around it. A traveler can take it along. A builder can pack the camp while leaving the walls up.

## Try it

1. Choose **Craft with** on sound salvaged timber and make a [timber wall panel](01-recipe.png). One timber makes one 1 lb panel by hand.
2. Beside a clear square in eligible countryside, press **C** toward the square and choose **Set down**. If several kits fit, pick the wall. The inventory also gives directions for legal placements. Keep away from active flames and leave room to get around the wall.
3. Face the panel and use **C → Manage fitting → Move**. Pick a visible green square and confirm. **Take up** returns the same piece. **Drop** leaves it lying flat.

## What happened in play

The comparison starts from the isolated field workshop at tick 4300. The bench stood south of the traveler and the box west. The test supplied six timber. Before the first action the test moved the two snakes on the north approach and eastern hearth to clear grass at (69,3) and (69,4). They remained live. Prior hits and lost-sight messages belong to the setup. No panel, item output or transaction was scripted.

| Observation | Consequence |
| --- | --- |
| Craft with at 4300 | Five timber remained at 4310. The loose panel was item 17604. The north line was clear. |
| A lit hearth stood east | The inventory offered northwest and southwest. The north tile did not offer the wall. Taking up the hearth at 4320 made that square available. |
| [Place north](02-standing.png) | At 4330 the panel at (40,11) stopped movement from (40,12). Trying to walk into it kept the tick unchanged and explained how to move it. The tile beyond went dark. |
| Walk around | East, north twice and west reached (40,10) at 4370. The reverse walk returned to the work square at 4410. |
| [Work behind the panel](03-work.png) | One iron spike and one of two fire clay units from the box became condenser 17605 in the same box at 4420. The other clay, both fish and the flask remained. |
| Continue | A fresh player loaded the same standing panel, serial 1, and the same condenser. The sight query to (40,10) failed. A straight three-cell projectile trace hit (40,11) instead of reaching (40,9). |
| [Move northeast](04-moved.png) | Moving onto the traveler or into the unseen square behind the wall cost nothing. Controller confirmation moved item 17604 to (41,11), serial 2, at 4430. The old line reopened. The traveler walked into the old square and took up the wall at 4450. |

## Put it down, then use it again

A second fresh Continue at 4450 held panel 17604 in the pack. Dropping it at (40,11), stepping off, then walking back over that square worked. Once the traveler stepped away the ground was walkable and sight was clear. Like other loose items it can still be struck by a projectile. **G** picked up the same panel at 4480. The traveler stepped back, opened the panel in inventory and selected **Set down north**. The same item stood there again at 4500, serial 3.

The [throw preview](05-throw.png) predicted cover. From (40,12) the traveler threw empty flask 17599 at (40,10) in two branches of the same save. With the wall carried the flask reached (40,10). After taking one action to stand the wall, the same throw landed at the traveler’s feet. In both branches the flask was found exactly once and condenser 17605 was still in box 17597. See the [save comparison](receipt.txt). This was an actual throw with ordinary controls. No hostile attack or defense guarantee was tested.

## Design and review

The bench remained useful before any room was complete. The box still served as both a source and a destination. Losing sight of the ground behind the screen was a real cost. A barrier can also move a threat around its end. A line blocked in this test says nothing about whether a hunter can take another route.

Standing pieces use the fixture ownership, placement and transaction rules. They have a separate limit of 48 pieces in one zone and 192 across up to 32 zones. Ordinary limits remain 8 per zone and 32 total. Neither automatic setup nor packing includes the panels. Sight and collision use the standing state on the original object. The illustration uses the existing timber planks.

An independent review caught an approach that could be lost after handing over a box, inconsistent chest placement and an inaccurate Examine hint. Playing the menu found a second promise of handover under Manage fitting. A second review raised the chance of scouting a trap in an unseen detour by looking at available directions. Paired tests reproduced it. A detour now needs visible ground, and a hidden trigger farther along a visible path cannot change the preview. Direct siting keeps the physical hazard and reservation checks. The work area search uses cardinal steps within eight cells. A longer way around may be refused. This is a local clearance test. It cannot certify a loaded route, security, shelter, or a roof.

## Checks

The baseline had two passing controls and three expected failures for a missing panel. The first definition incorrectly gave loose boards the Solid tag through their material. The definition now leaves collision to installation. The old fixture lists were also expanded. The single remaining bench correctly has no Pack up camp command when the only other piece is a wall.

Unity 6000.3.4f1 on Apple M5 ran 1,338 focused tests successfully, including 23 panel cases and the shared fixture checks. One opt-in saved contract generator was skipped. No full regression or performance benchmark. The run directory is `~/coo-verification/runs/HousingPanel20261216`. It retains the initial failures, menu and detour comparisons, release3.xml, private build logs, input records, saves and the two versions of the site. Only the local test copy of the game contained the input driver. The public Mac build is unchanged.

The private verification build reported zero errors and four warnings. I reloaded the isolated pre-placement save after the final hint and visibility changes, repeated the walk, bench job and Continue, canceled a move, tried the occupied square and completed a move with a virtual controller. Independent source and gameplay review covered the earlier service gaps and the new comparison.

A separate copy of the current traveler loaded through Continue and saved again. Tick, location, HP, currency, inventory identities and counts, equipped items and weapon temper effects matched. All four source save files retained their original hashes. The tests did not change any public app. Damage and lighting checks, a genuine hostile approach, a door, repeated building mode, room recognition and worker access remain separate work.
