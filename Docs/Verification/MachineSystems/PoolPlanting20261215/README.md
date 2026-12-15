# Plant on the bank

## Can I plant here?

A traveler standing in a visible pool could plant through it if the terrain underneath was grass. Emberwheat and gladroot need no hoe, so they skipped the check used by the other 38 seeds. Tightening the hoe requirement would take away an easy first crop. Hiding Plant would leave the player to guess. Point to the bank once, keep the seeds, and let the player step onto soil. Losing a seed on refusal or blocking damp soil would defeat that purpose.

## What happened in play

Used the carried seeds and bank from the earlier private Workshop rinse comparison. That branch has supplied gear and high health. No new materials or relocation were needed. From separate loads of the same save at (49,17) and tick 2760, C created emberwheat 2756 from seed 2132 (two to one) or gladroot 2763 from seed 2131 (four to three). Pool 2397 still held 60 acid.

With the change, C offered a single unavailable Plant row. It and the emberwheat seed in the pack both said “This spot is flooded. Plant on the bank.” Trying each left both stacks, the pool and time intact. A step east cost 10 ticks. On grass at (50,17), both choices returned. Planting spent one emberwheat and no extra time. Fresh Continue kept the crop and both counts. Separate loads preserved both earlier pool crops too. No migration or growth claim.

## Bounds

The shared placement check runs again before commit. Five failing and two passing controls preceded the change. All 561 focused cases passed afterwards. Coverage includes all 40 seed definitions, each ordinary seed against 30 liquid IDs, late flooding, a wet traveler and damp tile. The existing prepared-bed rule treats a physical pool owner as occupied even when empty. Tile moisture alone does not block planting. Distinguish the need for exposed soil from the need for a hoe.

Independent design, source and recorded-play review complete. Private Apple M5 Mac player, Unity 6000.3.4f1. A separate copy of the traveler’s save kept tick 24337, health, position, money, 32 inventory entries and the three recorded effects through Continue and resave. Four original file hashes matched. No public build, timing benchmark or full regression in this pass. Local run folder is ~/coo-verification/runs/PoolPlanting20261215.

[Before · emberwheat in a pool of acid](earlier.png) · [One explanation for every seed in C](pool.png) · [The seed in your pack points to the bank](seed.png) · [One step east · the crop survives Continue](bank.png)
