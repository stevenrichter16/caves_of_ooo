# Across the Sodden in daylight

17 December 2026. Foreground Mac player, isolated saves, 1440 × 900, world 2. Left is the prior build at 9b3dfa262. Right is the new build. These crops use the same camera and clock for each pair.

## A real wall beneath the reeds

![Fight beside the reeds](FrogBank.png)

At (10,6) in Overworld.17.6.0 on turn 9600 a bandfrog was one step west. All five cells immediately south and along the fence line blocked passage. Four looked like ordinary walkable reeds. The visible woven face now survives that overlap. The top actor, loose items and special appearances retain priority.

![One hit point left](Broken.png)

Fought the frog in both runs. To match the subsequent blows, reloaded the same private save at nine hit points of wall strength on turn 9650 and walked south into the wall nine times. The opening widens through six states before the obstacle is gone. At one point the low rail still blocks passage.

![Inside the hut](Herbalist.png)

One more move reached (10,7) at 9750. Saved there, checked the view in the hut and used Continue. The visible cell surveys at the opening matched. Walking south again reached the Rotwood Herbalist at (9,8) beside the traveler at (10,8). The new hat and leaf bundle distinguish the herbalist from the rushes.

## The causeway

![Normal zoom landing](Crossing.png)

From the same world map save, entered Overworld.19.7.0 at (40,12) on turn 9830. Wear varies across five sets of boards. Sixteen visible edge combinations keep the perimeter raised and the middle clear.

![Seven steps east](Bend.png)

After seven steps east, one south and nine more east the traveler reached (56,13) at 10000. Inventory and back restored the view. Continue reached the same position before the next map trip. No change to collisions, pools, world generation or save data.

## Cost and limits

Environment pass only. The existing writes counter covers selected tile, color and flag calls. It excludes some clears and transforms. Timing excludes other work such as the shared material lookup in the zone renderer and GPU work. These are observations from one matched route, not a frame rate estimate.

| Sample | Previous writes per pass | New writes per pass | Previous ms | New ms |
| --- | ---: | ---: | ---: | ---: |
| First causeway view | 9,636 | 10,944 | 90.55 | 121.91 |
| 17 walking turns | 9,635 | 6,954 | 88.66 | 8.34 |
| Eight blows before the final break | 7,972 | 6,304 | 10.39 | 10.91 |

The first view and some blows cost more. The walking passes still resolve 2,000 cells each. They reuse 22,631 unchanged foreground or decoration tiles across those 17 steps with no fog uploads. Reuse is limited to a full paint of the same supported map. Claims, lights, actor state, shadows and visibility are refreshed. Inventory return did one full restoration. Breaking the wall changed 31 fog cells and crossing the threshold changed 1,229, with one upload each. Idle samples of 119 frames before the walk, 121 after inventory, and 121 after loading the hut had zero environment passes or fog uploads.

Native checks initially caught the missing art and repeated drawing. Final clone4 selection had 1,027 passes, zero failures, three inconclusive and one skipped because allocation counters missed a known allocation. Both builds logged a ComputeBuffer disposal warning at shutdown. Its cause remains unresolved.

Private evidence lives under ~/coo-verification/runs/SoddenShale20261217 in Reedway.html, vineOld, vineCombat, vineFinal, vineLoad, boardsOld, boardsFinal and reedway-final.xml. The special-site visit in soddenSpecial found older rendering at the Drowned Ledger, Spivenor and the Quiet’s Door. Those sites need separate checks before leaving this biome.
