# C · The attack control

[Matched input table](Control.csv) · [See the opening frame](Control.png) · [Earlier field study](https://github.com/stevenrichter16/caves_of_ooo/blob/art/wildlife-pilot/Docs/ArtReviews/Wildlife/C/README.md)

At ordinary zoom, identify **who struck, which part reached the traveler and whether it connected**. The raised tail of the scorpion and the probing fork of the Viper already move at rest. Those movements must remain distinguishable from combat.

![Controlled contacts and misses in the Unity player](Control.png)

## What failed

All 95 actions kept the same attacker drawing across samples 17 and 18. The 50 damaging actions changed the traveler to a hurt pose. The 45 misses displayed a horizontal mark across the traveler. The ordinary scorpion tail can still move later in the shot. That movement gives no reliable account of a hit.

| Subject | Read first | Protect |
| --- | --- | --- |
| W11 Viper | Light, lifted head leads into the bite. The fork alone cannot identify the blow. | Upright throat, small tail end, field colors at night |
| W12 Sari Snake | Heavy skull surges from a much flatter coil. | Low wedge, banded counterpart in the fields |
| W13 Scorpion | Sting extends beyond the pincers. The front of the animal stays visible. | Low eyes, loaded claws, existing movement between attacks |
| W14 Magpie | Bill reaches first, tail counters behind planted feet. | Air between bill and claws, separate soaked wing |
| W15 Reedfrog | Wide lip advances from a low, front-facing crouch. | Paired eyes and compressed support, no invented projectile |

## Replay

The production baseline is `98f77bee1`. The private fixed-position player was built at `706c8a3c6`. Git reports no changes to Assets, Packages or ProjectSettings between those points. A second build at the production baseline records saves and the arrival encounter.

Controls use the Unity player at 1280 × 800, normal camera, world 65, with a live melee resolver and the traveler on an adjacent square. The CSV lists the cells, clock, roll seed, weapon and pre-hit health for every shot. Read each group of five from top to bottom. The traveler carries the preceding outcome into the next shot. Sample 18 is the combat event in each group of 92 frames. This test holds the turn still. The separate input tests let the scheduler, status effects and other animals act.

The four generated residents are the Viper, Scorpion, Magpie and Reedfrog. The Sari Snake appeared **during entry** to the slope. Checking for it before that step failed. The additional adjacent snake used for a fixed combat check is explicitly placed. A Reedfrog died on the first challenge. A second traveler missed the frog and lived to see its counterattack. Preserve both results.
