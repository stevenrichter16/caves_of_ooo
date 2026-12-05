# Overnight builder checkpoint

Updated December 5 at **3:34 a.m. America/Chicago**. Checkpoint at **8:00 a.m. CST (14:00 UTC)**. The flagship is the trip between Gantry and Cinderhold, including one real ground boundary, a reason to choose a route, an activity at the destination and a later return using learned geography.

## Where the work stands

- The regional sheet shows the actual surface chunks of the traveler’s region. V opens the compact world, Shift+V the terrain chart, L inspects and Shift+T finds a town. The traveler and Look cursor use separate colors. The seed-84 and seed-137 charts on edition 3 matched all eight corresponding edition-2 full-screen captures. [Regional report](README.md) · [Technical results](technical/README.md)
- On earlier release `7d485de01` the same river-seeking player went north on 137 to the drover’s letter, and west on 84 to a genuine ford. They crossed two actual boundaries on each journey. On `cfd876a90` a different traveler on 137 sought timber and met Nerrel. On 84 their counterpart took berries and a sword and left a frost tonic they hoped to find again. [Matched grounds](CROSSING.md) · [Release walks and saves](OVERLAND.md)
- The original seed-84 camper came back an hour later. Their own notes reminded them of the drover’s hives. At the ford two steam vents and a crate sent them looking elsewhere. Without fuel for their new campfire they returned under their own direction to the real fire one cell south and slept on the paper until dawn. Wetness fell from 53% to 33%. Save is turn 1200, full health. [Outing](DROVER.md) · [Same character at dawn](towns-replay/drover-84/53f1d864d8294b72a798441f8c02758c/)
- Edition 3 gives a recently placed drover’s tally a bearing only when an existing unspent hive was within 24 ordinary walking steps of the paper. The wording stays with the physical copy. On `f9a55a030` a directed reader on seed 24 finished a 16-step-range hunt for that hive, spent nine HP getting past a scrabbler, cast Calm, harvested two honeycombs and stopped on turn 380. A separate, destination-directed 84 traveler found a paper with the conditional offer and crossed a surface edge on foot. They stopped at Cinderhold’s fire on turn 840. On 137 the traveler planted gladroot beside a seed keeper, cast rain, crossed into the Grovelands and reached town. [Both outings](ASH-AND-FEN.md) [Hunt, prior failure and prompting](DROVER.md) · [Edition-3 saves](harvest-replay/README.md)
- The native regression run on `f9a55a030` found that Unity constructs an empty nested field in ordinary document rows. This made unrelated books unreadable. The published correction is **`f22df42987a018606979f886774843d3371aee3e`**. It restricts the variant to the intended tally and preserves ordinary documents’ exact text. The same purchased Sill history now opens, reaches page four and saves with 47 drams. [Before](story-before/view-005.png) · [After](story-after/view-005.png) · [Last page](story-after/view-006.png). Full native regression and final-build journeys are underway. The previously installed Desktop build is still `cfd876a90`.

## Play stations and immediate actions

1. Two unfamiliar travelers are playing equivalent new Gantry starts on `f22df4298`. **cedar-84** owns the private standalone. **rye-137** owns the marked Editor. They received the same destination and one assigned country boundary on foot. At each natural handback, save its exact state, retain the journal and screenshots, and reserve the same participant for a real break. The first seed-84 return gets open recall before any frame or notes. Seed 137 gets a free continuation without a recap. Their stations briefly lost local screenshot storage. After the coordinator retired superseded generated app staging copies, each participant was asked to refresh their view before moving.
2. Juniper’s unprompted return on `cfd876a90` is complete. The ordinary town log reminded them of the smith. They accepted the job, spent eight HP at Isk’s camp, then looked for merchant ore to protect their newfound standing. They stopped on turn 1260 at 32/40 HP. [Choices and actual stock](OVERLAND.md)
3. Check the original edition-2 seed-84 paper on a first visit and the carried edition-3 west-bearing paper after the seed-24 harvest on the current build. Follow the reserved returns below, including Rowan’s free first action and directed revisit if needed.
4. Compare full native test identities to the prior gate. The corrected fixture filter includes the parameterized map cases. The earlier partial run omitted 192 cases and exposed 42 new book failures. The repaired managed suite passed 195/195. Verify and install the signed Mac player after the native comparison.

## Reserved returns in Chicago time

| Earliest | Participant | What to resume | Instructions before any frame |
|---|---|---|---|
| 3:45 a.m. | Birch | 137, turn 410, original campfire-137 in provision-replay | Free continuation. No recap or memory question. |
| 4:05 a.m. | Rowan | 84, turn 820, Tavvit in overland-replay | Record open recall before frames or notes. Then free first action. If needed, separately ask for a return to any previously learned ground place. |
| 4:45 a.m. | Willow | 137, turn 570, elder-137 in home-replay | Record open recall before frames or notes. Use the original buyer, never the copied comparison shop. |
| 5:45 a.m. | Hazel | 84, turn 900, campfire-84 in provision-replay | Record open recall before frames or notes. Then free play. |
| 6:00 a.m. | Maple | 84, turn 1160, smith-84 in home-replay | No recap or memory prompt. Observe whether their delivered ore affects their next decision. |

The times are earliest openings; let a participant finish their current outing. The earlier extended Alder return is complete. After 63 minutes they revisited the ford by chart on the way to Gantry and bartered real gear, seeds and cash for a spike. [Actual return](TOWNS.md) · [Other destination decisions](IN-TOWN.md)

## Morning ownership

The sole builder uses `/tmp/coo-spread-pilot`, local branch `codex/spread-terrain-pilot`, push destination `lab/designer-capability-2026-12-01`. The marked verification Editor is `/tmp/coo-spread-verify`. Standalone and Editor station records live under `/tmp/coo-overnight-native` and `/tmp/coo-overnight-editor`. Native batch tests and Mac builds have independent designated clones. The frozen Outing 50 and paused companion have separate originals.

The same-chat `caves-of-ooo-builder` heartbeat is active every 20 minutes. Its prior paused companion configuration and preserved replay saves are in `~/Documents/Caves of Ooo Playtests/DL-025 overnight/`. The independent reviewer has its own task. From 7:30 a.m., prepare the final report and remain available until 8. Restore the original private standalone profile, marked Editor’s private bridge from `/tmp/coo-overnight-editor/bridge-before-seed1.txt` and original Game view preset. Verify both frozen hashes and the published remote head. Restore the paused companion automation with the Automations action, verify its actual state, and release only the builder’s lock. Record the actual state at the boundary.
