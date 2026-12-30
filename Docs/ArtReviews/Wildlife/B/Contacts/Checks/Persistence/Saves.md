# B wildlife after loading

![Paid state and the same owners after loading](Loads.png)

[Slot checks](Checks.csv) · [Rendered frames](Frames.csv) · [Builds](Builds.json) · [Input, state and render traces](Evidence.zip)

All 10 source checkpoints reloaded in the player that made them. 10 followed an animal’s melee action. The animal still showed a contact pose in 5 of those checkpoints.

10 copies loaded across the two builds, in both directions. Every copy was saved and loaded again in the receiving build.

Across 30 loads and 1497 displayed frames, the restored owners showed their ordinary standing bodies or the Grove hover. The renderer had no active strike. There were no attack, damage, combat sound or wildlife attack callbacks during the holds. The world tick, health and energy stayed fixed until the end of every observation.

## Reading the pictures

Columns from left to right show the paid turn, first local frame, held local frame, first cross-build frame, held cross-build frame, first frame after resaving there and held again. Each crop keeps the native pixels from the 1280×800 Flat16x24 camera. Each hold covers at least 520 ms and eight consecutive displayed frames. Rows follow the table. HP and energy list the traveler first and the animal second.

| Source | Animal | Entry | Zone | Animal cell | Tick | HP | Energy | Outcome |
| --- | --- | --- | --- | --- | ---: | --- | --- | --- |
| BBaseS | BrittleHound | generated | 7.18.0 | (34, 13) | 3620 | 36 / 20 | 1000 / 200 | 3 direct damage, 4 total HP lost |
| BBaseS | SimaSteward | generated | 2.7.2 | (48, 4) | 3620 | 34 / 22 | 1000 / 250 | 6 direct damage, 6 total HP lost |
| BBaseS | GroveLanternMoth | placed | 6.5.0 | (38, 9) | 3630 | 40 / 3 | 1000 / 1000 | 0 direct damage, 0 total HP lost |
| BBaseS | CaveBat | placed | 2.3.0 | (20, 8) | 3620 | 37 / 6 | 1000 / 200 | 3 direct damage, 3 total HP lost |
| BBaseS | GiantSpider | generated | 8.11.0 | (74, 13) | 3620 | 38 / 12 | 1000 / 150 | 2 direct damage, 2 total HP lost |
| BR9 | BrittleHound | generated | 7.18.0 | (34, 13) | 3620 | 27 / 20 | 1000 / 200 | 11 direct damage, 13 total HP lost |
| BR9 | SimaSteward | generated | 2.7.2 | (48, 4) | 3620 | 40 / 22 | 1000 / 250 | 0 direct damage, 0 total HP lost |
| BR9 | GroveLanternMoth | placed | 6.5.0 | (38, 9) | 3630 | 40 / 3 | 1000 / 1000 | 0 direct damage, 0 total HP lost |
| BR9 | CaveBat | placed | 2.3.0 | (20, 8) | 3620 | 40 / 6 | 1000 / 200 | 0 direct damage, 0 total HP lost |
| BR9 | GiantSpider | generated | 8.11.0 | (74, 13) | 3620 | 40 / 12 | 1000 / 150 | 0 direct damage, 0 total HP lost |

The traveler killed 2 placed moths during setup. Each retry restored the separate pre-challenge checkpoint. The traces include those attempts. Their outcomes are excluded from the final checkpoint damage figures.

## Conditions and limits

The private player staged the traveler immediately west of each animal in seed 65 at tick 3610. The hound, steward and spider marks use generated residents. The bat and Grove moth marks use separately placed blueprints. The player waited with Period for hostile animals. A gamepad attack east with the left trigger and left shoulder provoked a defensive response. A surviving moth had one additional wait. Direct damage comes from weapon impact receipts. Total HP loss includes any subsequent damage in the turn.

Each local batch began with a private hero. Later encounters in the batch branched from the same pristine Primary checkpoint. A save required player control with no unsettled action, melee scope or walking cost. The probe called the ordinary QuickSave and QuickLoad services. Each import used a fresh copy in a separate private save root. The reader verified the paired hashes, metadata, session header and gzip integrity.

The comparison includes the active zone, world seed, tick, owner identities and positions, HP, energy, facing, speeds, current effects, hostility, target and goal memory. It checks live references on entry and after the hold. Every displayed frame must show the expected body without a residual attack offset, rotation or mirror. The check ends before another player input. It does not predict future rolls, compare every world object, test the boot menu or measure frame cost.

| Player | Commit |
| --- | --- |
| BBaseS | `fed1012d4c776d9c3f9798f773d49a6e82ad37e1` |
| BR9 | `706c8a3c6a0cc0163bc45cafabe9f02ab31a03f6` |
