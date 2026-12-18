# Three ways through the Spread’s grain fields

December 18 • [Original plans](../../../DesignLab/BiomeLayouts/spread-fields.png) · [Other formations](../../../DesignLab/BiomeLayouts/CHUNK-TYPES.md)

Each pair shows the **previous field above and the new field below**. These are crops of foreground GameBootstrap play in the isolated Mac player at 1440 × 900. Both runs began from the same seed 65 save outside the fields. The camera, controlled daylight and visit order matched. We traveled directly to the study addresses, then used movement and action keys. The lane, yards and fork were first entered at ticks 39660, 39690 and 39720.

## The loading lane • (12,7)

The cart ruts cross open ground between rows. Two turning places point to the side fields. The hooked hedge to the south and the long open lane give a pursuer different lines of approach.

![Loading lane before and after](lane.png)

From the middle of the lane I walked one step west and four north, used C toward the ripe grain at (39,7) and took one sheaf. A sari-snake reached the next row. On the first attempt the snake killed the traveler after the cut. I repeated the approach, started with 26 HP and saved immediately after the harvest with 13 HP. The snake was still one step south.

![Standing and cut grain with snake beside the traveler](sheaf.png)

![Approach, harvest and combat at closer zoom](skirmish.gif)

Continue kept the spent row, the player at 13 HP and the snake at (39,9). Moving the clock forward to tick 42660 brought dusk rain. The tracks remain visible but the cut rows lose contrast at the wider zoom.

![The same field in rain after Continue](rain.png)

## Two farmyards • (7,10)

The far exits are five squares apart. The track turns at two yards with a cut across the middle. Two sacks flank the ripe western planting. Trees and bushes break up the old open center. The wet patch moved off the crops. The critters, hazard patches and containers can differ between new rolls as the free cells change.

![Two work yards before and after](yards.png)

## The fork • (7,13)

A shortcut through the middle runs between the shorter beds. The upper track passes a crate by the wheat. The lower route swings past a sack. The crate and the ripe row can each be reached separately.

![Split field before and after](third.png)

From a staged approach at (14,12), four steps east and four north led to (18,8). C north and Enter opened the wooden crate at (18,7). It held a dagger, a hatchet and five gold coins. I went around the hedge via (22,4) and opened the same crate from (18,6). Both approaches worked. I left the contents in place.

![Dagger, hatchet and five gold coins in the wooden crate](crate.png)

On an earlier revision a marlback scrabbler followed the traveler around this hedge. The fight ended with 3 HP and two of the return inputs struck the crate. The final run took the same route without that fight.

![The scrabbler catches the traveler behind the hedge](behind.png)

## Generation and compatibility

- [Field layout](../../../../Assets/Scripts/Gameplay/World/Generation/SpreadFieldLayout.cs) starts from the actual east and west crossing positions. A small offset gives a straight lane, a larger one two yards and an intermediate one a fork. The generator keeps the border paths, lawns, trees, ripe cells and total number of rows. It adds hedges only if open ground stays connected. Containers prefer a free end near a row and a track. The native stock builder still chooses what to roll. No guaranteed crate, free stock, speed bonus or extra harvest.
- Only new eligible field construction opts in. Other formations, legacy geography, Nella’s plot and visited zones keep their layouts. The floor owns a small wear mark. It survives a save without rebuilding the plan. The artwork reads dry visible grass, native hedge joins and tree bodies. A changed coating still takes priority. The extra art is generated with the existing palette. No new render pass or per-frame terrain generation.
- The previous version rejected the shelter groups as soon as trees gained a timber yield. All five field-margin failures reproduced on the unchanged source. The margin now accepts a single sound timber source on an ordinary tree and searches along the margin for empty ground. Tests reject cash, oversize, spent and bush harvest substitutes. A separate fix checks every step of a new pool and conductor against occupied land, including walkable crops. The old (7,10) sample placed two hazard cells on crop rows. The first revision put water over a ripe row at (7,13). The final three had zero overlaps.
- When a wet patch stopped short, it used fewer random draws and could change which animals appeared. A grazer test caught this. Eligible fields now roll species from the world seed and zone address separately from terrain. Normal placement, behavior and stock still depend on actual conditions. Tests vary the number of terrain draws for each layout.
- Crop totals and ripe counts stayed **212 / 3**, **147 / 1**, **209 / 3**. All seven ripe coordinates matched. Hedge totals were 40, 32 and 45. Fresh rolls changed the mix and position of several containers and animals. No promise of identical loot on an unvisited field.
- Continue on the previous save matched all 2,257 surveyed records at the fork. The new fork matched 2,297 and the saved skirmish matched 2,295. Compared coordinates, bodies, visible marks and surveyed state, excluding runtime identifiers. This is a gameplay check on private saves. No personal save, release or user settings were used. Also visited (11,8) and walked two steps south. Nella Tern, her crops and reserve tray remained present.

## Checks

403 of 403 tests passed across the selected Unity Edit Mode groups. The layout checks covered 172 eligible plans across six seeds, comparing yield, protected cells and connected ground. The three field visits above are a smaller sample. Travel to their starting points and the change to rainy dusk used test controls.

## Cost at the same camera

| Sample | Previous | New |
|---|---|---|
| Lane entry | 6.61 ms, 6,977 writes | 7.73 ms, 7,145 writes |
| Three east steps | 4.37 ms, 258 writes per paint | 5.05 ms, 302 writes per paint |
| Three west steps in the yards | 3.56 ms, 209 writes per paint | 4.09 ms, 259 writes per paint |
| Idle on the lane | 104 frames, no paints | 101 frames, no paints |

Each move still checks all 2,000 cells. Neither idle nor these six steps uploaded fog. Each lane entry uploaded once. Opening and cancelling the harvest menu cost zero world paints in 169 frames. Harvest cost one paint, 294 writes and zero fog uploads. Movement cost more in this sample. A single run cannot separate scene density from renderer cost. The existing ComputeBuffer disposal warning remains on player exit. No long memory soak, all-season visit, fully loaded route or hardware comparison.
