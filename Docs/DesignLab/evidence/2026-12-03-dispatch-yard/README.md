# Reading the dispatch yard

The southern store in seed 64 holds a healing tonic and timber behind two entrances. A new brass indicator on the outside wall lets the traveler inspect the original front wicket while it is still around the corner. The other entrance opens by moving a fallen beam. The player decides how much time or health to spend reaching the same goods. [Registered comparison](../../DL-015.md) · [Controlled routes and tests](controlled.md)

## What changed during verification

The pre-change native scout approached the south yard on foot, crossing the north boundary at column 66. At (67,13), the wall was visible but both entrances were still unexplored. The actual spike remained at (69,16). The same scout reached a second yard with a different cache and another still-armed mechanism. Simply visiting two yards did not yield two states. [Before screenshot](before-southern-fork.png) · [Native report](native-before.json.gz)

A controlled radius-16 sight search found a covered route in a detached generated zone. In the actual game the default renderer has a much greater sight radius. Descending directly from the atlas at (40,12) marked the real wicket explored *on arrival*. That trial cannot demonstrate learning the condition for the first time at the wall. The foot crossing through the northern boundary is the tested approach. [Geometry survey](baseline-geometry.json) · [Controlled sight search](baseline-fog-paths.json) · [Atlas trial](atlas-disclosure.json.gz)

## Two earned starts at the southern wall

In two fresh seed-64 games the same north-boundary approach reached (67,13) at tick 410 with 40 HP. The traveler had walked 13 local turns since entering the zone at (66,0). The board at (67,14) was visible. Both the front at (69,16) and the rear at (63,16) were unexplored. The same southern cache contained one dried meat, two gold coins, one healing tonic and two salvaged timber. Each saved start was earned with ordinary game inputs and saved with F5.

| Southern condition | What happened before the read | Original save and reader |
| --- | --- | --- |
| Raised | The soursprayer and scrabbler each received 13 turns. The original plate was still present when the traveler reached the board. | [Armed save](southern-armed.sav.gz) · [Raised arm](natural-armed-reader.png) |
| Dropped | At tick 320, the original plate dealt 12 piercing damage to the soursprayer at the wicket. It died. The traveler first read the dropped arm at tick 410. | [Spent save](southern-spent.sav.gz) · [Dropped arm](natural-spent-reader.png) · [Outside view](natural-spent-approach.png) |

The combat log also names an offscreen spike firing. The board ties its reading to this particular wicket and explains how the arm works. The run cannot establish which clue an unfamiliar player would use. Wildlife draws fresh randomness, so matching the seed and the traveler’s walk does not guarantee the same condition.

The first two-yard run reached all four caches but its custody check expected the original gold coins to remain in the pack. Ordinary pickup converts each coin to five drams. The corrected witness checks the wallet, physical items, merged stacks and empty container separately. A second run reached the armed southern fork and stopped when a generic combat guide tried to pursue a guard behind cover. Both failures occurred after the saved forks. [First accounting trial](natural-two-yards-first.json.gz) · [Failed pursuit](service-guard-route.json.gz)

The two travelers took the same twelve steps due south from the boundary and one southeast to the wall. In the spent start the traveler was at (66,4), twelve cells from the wicket when it fired. Both readers show the brass arm’s orientation, the current line tension and the east/west directions together. The saves came from separate sessions. Loose drops, wildlife and its future actions can differ between them. Within each condition, restoring the exact F5 fixes the traveler, gear, stock and state at the decision.

| F5 file | SHA-256 |
| --- | --- |
| southern-armed.sav.gz | `896ab896a2d836552b89ce3f26f700560e00cf9f6cd1184066c21caa4dc814a5` |
| southern-spent.sav.gz | `b570a9c6e1a2b2c497962621520983b3ed48a7e96b68529ffeca72884f9a20d4` |
