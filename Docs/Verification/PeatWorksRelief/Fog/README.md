# Fog of war at the Peat Works

The Peat Works now remembers the ground the traveler saw. Dark blue mist covers unexplored tiles. Explored terrain outside sight uses muted, static colors. The edge of sight fades into the mist. The game still calculates sight, movement and attacks on the same grid.

## Matched Unity captures

| Scene | Before | After | What to look for |
| --- | --- | --- | --- |
| Crossing at dawn (40,22) | [Before](../GeneratedShorelines/causeway-before.png) | [After](causeway.png) | The narrow path and the wall to its left fade at the limits of sight. |
| North pool (22,10) | [Before](../GeneratedShorelines/cove-before.png) | [After](cove.png) | The lower edge shows the shed floor and the bend in the walkway. |
| East bank at dusk (50,23) | [Before](../GeneratedShorelines/east-before.png) | [After](east.png) | Follow the planks behind the bank past the one bright tile in view. |
| First exchange with the maw-toad (62,23) | [Before](combat-before.png) | [After](hit.png) | The traveler can still see the far walkway in memory. Damage rolls varied. |

All images are full 1440 × 900 Unity Mac player captures in world 2, zone Overworld.17.7.0. I used the rectangular layout from c77dcc4bf. The three earlier exploration images linked above matched the rectangular replay byte for byte. Both runs used the same private version 8 save at tick 2230 in the zone to the south. The driver queued keys into the player's Input System. The [route](../GeneratedShorelines/README.md) reached the toad at tick 3350 with 40 HP in both runs.

After two turns of combat I saved and closed the player. [Continue](reload.png) restored tick 3370, the traveler at 34 HP, the toad at 4 HP and the remembered walkway. Opening and closing equipment kept the map clear of the menu. After the last hit, I walked 22 west and 11 north. The [return view](return.png) shows the two pools and the dry crossing at tick 3710. The final pass joins neighboring observations after the whole view updates. This fixed false diagonal shores that appeared on the first return trip.

## Limits and checks

This pass applies to the flat pixel Peat Works. The optional world property stores one material byte per cell, encoded as text. It records grass, stone floors and walls, peat banks, planks and water. It excludes live entity references, loot, light, hazards, and liquid amounts. An older save keeps its explored map and previously disclosed stone. Other surfaces become recognizable as the traveler sees them again.

Unity 6000.3.4f1 built the isolated player with zero errors and four warnings. Of 478 focused rendering, generation, projection and save checks, 475 passed. Three allocation checks were inconclusive because the counter missed its positive control. All eleven new fog cases passed, including changes made out of sight, joining separate observations, reload, old stone memory, zone changes and fullscreen menus. No hardware performance threshold was measured.
