# A shared gate and a long corner

[Original scale plans](../../../DesignLab/BiomeLayouts/spread-hedges.png) · [Spread designs](../../../DesignLab/BIOME-LAYOUTS.md) · [Surface coverage](../../../WORLD-VISUAL-PASS.md)

December 18, 2026. The two layout comparisons show the old view above the new one. Both use the isolated Mac player at 1440 × 900. The layout crops exclude the interface. The last pair shows the inventory.

## The shared gate at (7,9)

![The old plots and the two enclosures around the gate](gate.png)

Three steps east put the snake behind the screen. From (40,12) I followed the track to (47,12), went south to row 22, crossed west to column 27 and came back up to the main lane. The snake stayed at (38,8). I finished at (27,12) with all 26 starting HP.

![Behind the southern return](return.png)

Starting four cells farther west changed the fight. From a staged (36,12), I walked east through the gap. A sari-snake hit my left hand. Bleeding left me at 19 HP by (47,12). It followed to (47,22) and killed me on the return. The short loop shows the initial hit and chase. The recorder tried to read the dead player’s position and failed after the death frame. Only the completed crossing and the recorded frames through the death are counted. The private process was stopped and its exit verified.

![Eleven eastward steps with a pursuing sari-snake](crossing.gif)

## The long corner at (9,7)

![The old northern plots and the path around the working yard](corner.png)

The western approach still gives a glimpse of the sack through the central gap. From a staged (27,2), the traveler walked 25 steps along the north edge carrying 20 of 22 lb. The sack at (46,8) was visible at (32,2), hidden at (40,2), (48,2) and (52,2), then visible again at (52,9). The snake came down the far side too. A counterattack and bleeding ended the pursuit at the turn. The traveler reached level 2.

![Sack concealed on the northern trail and revealed after turning south](approach.png)

At (46,9) I used C, north and Enter, then took all four gold with Tab. The balance rose from 31 to 51 drams. F5 and a fresh Continue kept the empty sack, 51 drams and 41 HP at tick 40,080. All 1,429 visible records matched after sorting by record. From the other side I walked back through (48,18), (37,18), (37,8) and (27,8). The sack disappeared from view again on the western leg.

![Four coins in the sack and its empty contents tab after Continue](sack.png)

## How to reproduce the comparison

Seed 65, same private checkpoint at (1,1), staged clock at tick 39,660, both addresses uncached. Controlled world map arrivals through GameBootstrap. Start at (40,12), walk three cells east, enter the second site at tick 39,690, then walk three west. The old and new captures use the same zoom. The season and time were held consistent across builds. Fog and local encounters are live.

The gate comparison is from (43,12) and the corner from (37,12). The closer views use Page Up. All walks after staging used movement and interaction keys. A separate Continue from the old build’s save at (37,12) retained all 2,291 sorted visible records before the next step. These comparisons cover visible entities and selected state, not a full serialization diff. The original working graph was left in place.

### Desktop measurements

Each movement sample spans three steps. Time is the renderer's mean milliseconds per paint. The transitions are one sample each. The machine was shared. Treat these as short observations.

| Sample | Old ms | New ms | Old / new writes per paint | Old / new fog uploads |
|---|---:|---:|---:|---:|
| Gate arrival | 4.69 | 5.69 | 6,890 / 6,454 | 1 / 1 |
| East | 2.17 | 4.60 | 238 / 844 | 0 / 3 |
| Corner arrival | 3.91 | 4.97 | 7,133 / 6,403 | 1 / 1 |
| West | 2.38 | 4.18 | 306 / 710 | 1 / 3 |

Idle, opening the sack and returning from the empty sack menu recorded zero world paints and zero fog uploads. Taking the coins cost one incremental paint, 41 cells, 22 writes, 1.06 ms and no fog upload. The longer north walk averaged 4.88 ms over 25 paints. Every movement paint still checks all 2,000 cells. Sight changes around the new screens accompanied 642 fog-cell updates east and 588 west. Movement cost increased. Profile the repeated full traversal and fog transfer before extending this pattern. No long memory test. The existing ComputeBuffer warning still appears on exit.

### Evidence limits

The full-size pictures show the fog cutting off unseen crowns and the shift from open track to the enclosed turn. Some bushes still read very small. The shared gate can conceal the snake but the rear lane is unsafe with a close pursuer. No guarantee of escape, exhaustive play across seeds, or night and rain comparison. A crate with dried meat and three coins and a successful counterattack at the shared gate belonged to the earlier revision. The final layout rolled a sack on that side instead. No extra supplies were spawned for the pictures.

Local receipts are in the December 17 SoddenShale run directory under bwayRed, bwayOriginalTrips, bwaySuite, bwayScreen, bwayTurns, bwayOld, bwayFinal, bwayCross, bwayRound, bwayNorth, bwayBack and bwayLegacy. bwayGate and bwayNew are intermediate evidence.

## Generation and review

| Question | What the game does |
|---|---|
| Does the plan reach the running game? | The manager opts in during fresh, authorized Spread generation. The composition builder selects the layout before creating terrain and recording source owners. No migration, repaint from the seed or second stock roll. |
| What belongs here? | (7,9) has an occupied bank on bank-crossing terrain. (9,7) has a field passage on offset lanes. A shared gate is an opening between hedges. The working wicket is a separate object placed by the passage encounter. Neither address has a crop-row budget. |
| What determines the route? | West and east exits within three rows of each other get the shared gate. Greater offsets get the long corner. The original approaches, lawns, trees and bushes keep their cells. Worn grass records the path locally. |
| What provides cover? | The tall sections of laid hawthorn screen vision and light. Low runs block movement only. The normal destructible hedge owns its height. No wall tag, new masonry memory or change to projectile rules. Visible neighboring pieces select the connected crown. |
| Which sites stay separate? | Existing visits, legacy generation, named places including Posy, the opening kitchen, Nella, Woven Doll and collector trips. The same address (7,9) is a collector site in seed 1729. |
| Why protect collectors? | The first draft lost the combination of a rolled bird, loose goods and a home on all three collector test seeds. Restoring the original population stream alone recovered one. Retaining their original terrain and generation order recovered all three, including the carried item and single deposit after reload. |
| What changed after play? | Tall outer hedges made much of the fence line disappear behind fog. A pair of adjoining tracks produced short rungs on the southern walk. The second pass limits tall cover to key turns and gives each feeder a single junction. |

### Verified by tests

The first two tests failed on the unchanged game. A later run caught a disagreement between actor and player sight. After that correction and the collector exclusion, 626 selected EditMode cases passed. The visual revision then exposed a missing link on the north walk. After reconnecting both ends, the final 182-case selection passed with zero compiler errors. These runs overlap.

The final plan sweep covers 79 shared gates and 76 long corners. All 123 sacks and crates and 135 plants in the three full-generation samples had an approach.

| Seed | Shared gates | Long corners | Accessible sacks and crates | Accessible plants |
|---|---:|---:|---:|---:|
| 1 | 12 | 15 | 44 | 54 |
| 65 | 13 | 14 | 41 | 48 |
| 817 | 14 | 12 | — | — |
| 1729 | 11 | 12 | 38 | 33 |
| 3391 | 16 | 11 | — | — |
| 88041 | 13 | 12 | — | — |

Four-direction searches check all open cells and each marked crossing. At the center of each map the test cuts off one route, then the other. Access to real supplies and plants uses the populated graph, treating creatures as movable. Visibility checks use the player's shadowcasting and the AI's line of sight in both directions, then remove the hedge and insert an ordinary hedge. These samples cover selected seeds and situations. They do not establish that every encounter in every world is balanced.
