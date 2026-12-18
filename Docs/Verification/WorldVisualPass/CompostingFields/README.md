# Grovelands • Composting Fields

December 18 • Seed 65 • Foreground Mac player • 1440 × 900

## Two ways through

The Rot Choir returns bodies to the earth. A field should look tended at one end and like the forest has started taking it back at the other. See [Rot Choir](../../../../Lore/Factions/01_RotChoir.md). An open patch gives a player room to watch something approach. The trees outside it give a different way around.

[Cross aisle (6,2)](heads.png) • [Working square (0,4)](square.png) • Old layout above, new below. Matched crops with the same player position, seed, camera and controlled dry daylight at tick 39660. Each comparison starts from a separate copy before the visit. Generation can change where native occupants, supplies and plants end up.

- Long beds line the north-south lane in (6,2). There's also room to turn east or west. A basket sits just off the end, clear of the walking path. The tree line runs along the outside of the rows. (4,0) also showed this pattern.
- At (0,4) the beds stop short and face different parts of the square. Scrub sits behind them. A player coming from the side can cut across the open ground or go around the back. (4,8) also showed this pattern.
- The older plot goes on the long side of the clearing, in the corner with less interference from paths. Logs favor that plot. A fallen beam can lie at its broken end when one rolls and the drag approach fits. No guaranteed prop, basket or new loot. Ordinary low compost remains walkable. Existing caches still give one search each.

## The playable check

[Snake at the row end](strike.gif) • [Mosshulk follows across the aisle](walk.gif) • [Before and after searching](search.png)

After controlled arrival in (6,2), walked three east, saved and continued. Turned back and fought a sari-snake at (40,12) with a dagger, landing 10 and 4 damage with one miss between. Took 4 damage, gained a level and walked onto the row. Opened the woven basket from beside it. It held honeycomb and a mendleaf sprig.

Walked south and eleven east to (51,14) while a mosshulk closed in. Searched the pockets one cell south. One gold took the purse from 31 to 36 drams. The find disappeared and the same row remained. Continue showed the row without a second search. The clips use real successive steps with pauses shortened and the level-up dialog omitted.

| Reload in the updated player | Board records matching | Visible records matching |
|---|---:|---:|
| Field made on the earlier build | 2,000 | 1,494 |
| New field before the fight | 2,000 | 1,828 |
| After the search | 2,000 | 1,768 |

## Checks and limits

- All six new cases failed on the prior generation. A first revision lost most of the far bed on seed −124. A standalone check of 4,000 plans after the fix gave 2,022 aisles and 1,978 squares, 36–117 row cells, no lone tiles and no path overlaps. This checks the plan before other builders run.
- The final Unity selection passed 670 of 670, including 23 finished wilderness fields across seeds 65, 90, −124 and 17. Each had 2–4 finds on actual rows. 55 of 68 baskets or sacks were within four cells of a bed. Other placements include supplies at traveler camps. Only (6,2) had the extended fight and reload check. The other three were visual arrivals.
- Compared to the previous (6,2), idle stayed at zero paints and zero fog uploads over 288 frames. Inventory return went from 4.42 to 5.59 ms with no fog upload. First three steps averaged 377 writes against 397 before, and 5.19 ms against 4.60. The search took one paint, 283 writes, 3.75 ms and zero fog uploads. These are short samples. Movement and the search still visited 2,000 cells per paint. The small mosshulk and logs are hard to identify at a glance.
- Private evidence under SoddenShale20261217 includes rowBefore, rowOther, rowFirst, rowNext, rowWalk, rowReturn, rowCold, rowMedia and rowVerified. Existing visited fields keep their entities and arrangement. The connected damp soil artwork applies to existing rows too. No save conversion or desktop release.
