# Who would pass the box?

**The design question.** Can a player notice actual traffic, decide where to help or trade and find out later what came of the decision? There should also be people with their own reasons for going somewhere even if the player never builds a box.

[C's shelter](Histories.md#peat-edge) was a place worth coming back to. Neither it nor C’s second site was on a published freight circuit in the saved world. A visible strip of road, a set of old tracks, regular traffic, someone with an injury and an actual meal taken are different pieces of evidence. See the [save check](Checks.md#who-used-the-hut). A merchant encountered in the wild need not be on a delivery.

## How the four explorers got around

From [six closed recordings](Records.md), before changing personal travel. These are counts of transitions during inputs. Underground trips, ordinary walking within an area, menu actions, loading and session boundaries aren't crossings. The player can go up to the world map and come back down in the same area.

| Life and sessions | Map steps | Step ended an input request | Descents | Direct changes between surface areas |
| --- | ---: | ---: | ---: | ---: |
| A 1–3 | 338 | 44 | 95 | 10 |
| B | 112 | 15 | 28 | 0 |
| C | 168 | 18 | 55 | 4 |
| D | 66 | 12 | 30 | 9 |
| Total | 684 | 89 | 208 | 23 |

Count adjacent receipts within a session when the second has keys. A surface area has a zone ID of the form `Overworld.x.y.0`. Count a change of position within `WorldMap`, a change from that map to surface or a change between distinct surface zones. For each map step compare the resulting frame to the returned frame of an issued keys request. Eighty-nine is an opportunity to inspect a new picture. It does not measure attention. Very few of the intermediate map cells were the last view of a burst. The map does not give the player a series of close views of each place they pass over.

The two most common landing squares across all 208 descents were (40,12) with 91 and (39,11) with 88. The [landing rules](../../../Assets/Scripts/Gameplay/World/Map/WorldMapTraversal.cs) can restore the previous position or find an open neighbor. Those numbers say nothing about how often a person would use fast travel. They suggest checking opportunities near the middle of the area as well as on each route. Simply counting workers on a roster would miss both concerns.

## A controlled comparison

Use the ordinary opening network in a fresh world. Keep renewal, the watch and the opening allowance of 50 rounds. The player stays in a separate underground zone. Let the real clock and offscreen travelers run. No player trade, pursuit, box, forced injury, teleporting NPC or disposition changes in the count.

* Fix six world seeds in advance, 6, 9, 17, 18, 64 and 938721. Record the actual outward and home routes. Check their coordinates match before comparing. No assumption that two independent plays share all later random events.
* Record the scheduled workers and their actual positions every 100 ticks starting at 50 and ending at 71,950. This gives 720 snapshots over six game days. Check each roster, six daily balances and the last freight report. A visit that fits entirely between samples can be missed.
* Exclude every area at either end of any published road. Count a place and time once even if there are two people in it. Separate presence from a change of position by the same walker since the previous snapshot. Missing previous samples don't count as moves. Check changes by person as well.
* Use two fixed ground locations for a nearby opportunity. For each area use the middle step of the first continuous segment there, taking outward trips first and then returns in road ID order. Also check (40,12). Count positions within six squares in each axis of the chosen spot, including diagonals. This is a measure of proximity. No sight, recognition, useful offer or completed interaction follows from that threshold.
* Inspect places that stay empty, delays and deliveries. Sampling the last action every 100 ticks can't count every blocked step. A watch, a paid carrier, a seller and a visitor can yield different opportunities for someone walking there.
