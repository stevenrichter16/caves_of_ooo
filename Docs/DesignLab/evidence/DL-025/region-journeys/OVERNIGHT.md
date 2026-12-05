# Overnight builder checkpoint

Updated December 5 at **3:50 a.m. America/Chicago**. Checkpoint at **8:00 a.m. CST (14:00 UTC)**. The flagship is the trip between Gantry and Cinderhold, including one real ground boundary, a reason to choose a route, an activity at the destination and a later return using learned geography.

## Where the work stands

- The regional sheet shows the actual surface chunks of the traveler’s region. V opens the compact world, Shift+V the terrain chart, L inspects and Shift+T finds a town. The traveler and Look cursor use separate colors. The seed-84 and seed-137 charts on edition 3 matched all eight corresponding edition-2 full-screen captures. [Regional report](README.md) · [Technical results](technical/README.md)
- On earlier release `7d485de01` the same river-seeking player went north on 137 to the drover’s letter, and west on 84 to a genuine ford. They crossed two actual boundaries on each journey. On `cfd876a90` a different traveler on 137 sought timber and met Nerrel. On 84 their counterpart took berries and a sword and left a frost tonic they hoped to find again. [Matched grounds](CROSSING.md) · [Release walks and saves](OVERLAND.md)
- The original seed-84 camper came back an hour later. Their own notes reminded them of the drover’s hives. At the ford two steam vents and a crate sent them looking elsewhere. Without fuel for their new campfire they returned under their own direction to the real fire one cell south and slept on the paper until dawn. Wetness fell from 53% to 33%. Save is turn 1200, full health. [Outing](DROVER.md) · [Same character at dawn](towns-replay/drover-84/53f1d864d8294b72a798441f8c02758c/)
- Edition 3 gives a recently placed drover’s tally a bearing only when an existing unspent hive was within 24 ordinary walking steps of the paper. The wording stays with the physical copy. On `f9a55a030` a directed reader on seed 24 finished a 16-step-range hunt for that hive, spent nine HP getting past a scrabbler, cast Calm, harvested two honeycombs and stopped on turn 380. A separate, destination-directed 84 traveler found a paper with the conditional offer and crossed a surface edge on foot. They stopped at Cinderhold’s fire on turn 840. On 137 the traveler planted gladroot beside a seed keeper, cast rain, crossed into the Grovelands and reached town. [Both outings](ASH-AND-FEN.md) [Hunt, prior failure and prompting](DROVER.md) · [Edition-3 saves](harvest-replay/README.md)
- The native regression run on `f9a55a030` found that Unity constructs an empty nested field in ordinary document rows. This made unrelated books unreadable. The published correction is **`f22df42987a018606979f886774843d3371aee3e`**. It restricts the variant to the intended tally and preserves ordinary documents’ exact text. The same purchased Sill history now opens, reaches page four and saves with 47 drams. [Before](story-before/view-005.png) · [After](story-after/view-005.png) · [Last page](story-after/view-006.png). The full gate and both initial final-build journeys are complete. The installed Desktop build is now `f22df4298`.

## Play stations and immediate actions

1. The final-build travelers left for the same destination on two new worlds. On 84 the traveler carried the paper through the real ford and first read it in town, turn 700, full health. On 137 a viper caused the traveler to abandon a bank draw point. They crossed into a field, saw its seed keeper die and reached town at 22/40 HP on turn 840. Both chose their own approaches and received one assigned on-foot boundary. The storage interruption is in their journals. Both original saved characters and curated screens are retained. [Two outward journeys](FINAL-JOURNEYS.md)
2. Juniper’s unprompted return on `cfd876a90` is complete. The ordinary town log reminded them of the smith. They accepted the job, spent eight HP at Isk’s camp, then looked for merchant ore to protect their newfound standing. They stopped on turn 1260 at 32/40 HP. [Choices and actual stock](OVERLAND.md)
3. The edition-2 seed-84 character’s first visit to the old western camp retained the text about the stile. The edition-3 seed-24 paper retained its western bearing in the inventory of the reader who had depleted the hive. Both were checked on `f22df4298` with fresh Continue. [Legacy ground](legacy-paper-final/view-004.png) · [Carried paper](spent-hive/view-004.png)
4. The clean full native rerun completed with 1,566 passes, 49 inherited failures and six inconclusive results. All 1,603 prior case identities kept their prior result. All 18 added tests passed. Verified both app signatures, arm64/x86_64 slices and matching gameplay DLLs, then installed the final player. [Native XML](technical/paper-final-f22df4298.xml.gz)
5. Birch freely returned to the southwest shop without a recap. Kess’s remarks about Theron led them to ask Nyla Vex about her buyers before stopping between the two at turn 560. [Return](PROVISIONS.md). Next handback is Rowan at 04:05 CST. The private Editor is configured from their real town save. Ask for recall before a frame.

## Design question during the break

Cedar saw the same carved-token wording that interested the earlier seed-84 reader. A source audit found that the letter records a past memorial and gives no bearing to it. A separate river shrine and flower field can contain offerings. None ties its offering to this drover. Read-only inspection found no such blueprint in Cedar’s saved visited zones. A trace of the general custom on an actual crossing could make a search worthwhile, but there is no evidence yet that the player found the search disappointing. Preserve the wording until the original traveler chooses whether to look. Consider leaving it alone if the place is worth revisiting for its story. [Actual words and outward actions](FINAL-JOURNEYS.md)

On 137 the turn-840 town save contains the prior farm’s named seed keeper corpse, its dropped goods, four dry living crops, the sign, cut stubble and one ripe gleaning. These are builder observations. Keep them out of the returning player’s briefing. A free attempt can show what they recognize about the field.

An independent reader chose the pale-green tree east of Gantry from the unaltered regional screenshot. They requested Right and L because they could not name the diagonal sign. The resulting screen identified wetland, woodland and road. They entered, recognized the adjacent trees and reeds, noticed the timber prompt and chose to stop there. This short directed chart exercise is separate from the travel results. [Ordinary ground](east-pine/view-005.png) · [Their own words](pine-reading/PLAYER.txt)

## Reserved returns in Chicago time

| Earliest | Participant | What to resume | Instructions before any frame |
|---|---|---|---|
| 3:45 a.m. | Birch | 137, turn 410, original campfire-137 in provision-replay | Free continuation. No recap or memory question. |
| 4:05 a.m. | Rowan | 84, turn 820, Tavvit in overland-replay | Record open recall before frames or notes. Then free first action. If needed, separately ask for a return to any previously learned ground place. |
| 4:12 a.m. | Fern | 137, turn 810, original fern-137 in harvest-replay | Free continuation without a recap. Observe what happened to the reason they planted. |
| 4:40 a.m. | Cedar | 84, turn 700, cedar-square in paper-replay | Open recall before the first frame or personal notes. Free first action. A separately labeled return to a place of their choosing if needed. |
| 4:45 a.m. | Willow | 137, turn 570, elder-137 in home-replay | Record open recall before frames or notes. Use the original buyer, never the copied comparison shop. |
| 5:05 a.m. | Rye | 137, turn 840, rye-town in paper-replay | Free continuation. No recap, goal or memory question. |
| 5:45 a.m. | Hazel | 84, turn 900, campfire-84 in provision-replay | Record open recall before frames or notes. Then free play. |
| 6:00 a.m. | Maple | 84, turn 1160, smith-84 in home-replay | No recap or memory prompt. Observe whether their delivered ore affects their next decision. |

The times are earliest openings; let a participant finish their current outing. The earlier extended Alder return is complete. After 63 minutes they revisited the ford by chart on the way to Gantry and bartered real gear, seeds and cash for a spike. [Actual return](TOWNS.md) · [Other destination decisions](IN-TOWN.md)

## Morning ownership

The sole builder uses `/tmp/coo-spread-pilot`, local branch `codex/spread-terrain-pilot`, push destination `lab/designer-capability-2026-12-01`. The marked verification Editor is `/tmp/coo-spread-verify`. Standalone and Editor station records live under `/tmp/coo-overnight-native` and `/tmp/coo-overnight-editor`. Native batch tests and Mac builds have independent designated clones. The frozen Outing 50 and paused companion have separate originals.

The same-chat `caves-of-ooo-builder` heartbeat is active every 20 minutes. Its prior paused companion configuration and preserved replay saves are in `~/Documents/Caves of Ooo Playtests/DL-025 overnight/`. The independent reviewer has its own task. From 7:30 a.m., prepare the final report and remain available until 8. Restore the original private standalone profile, marked Editor’s private bridge from `/tmp/coo-overnight-editor/bridge-before-seed1.txt` and original Game view preset. Verify both frozen hashes and the published remote head. Restore the paused companion automation with the Automations action, verify its actual state, and release only the builder’s lock. Record the actual state at the boundary.
