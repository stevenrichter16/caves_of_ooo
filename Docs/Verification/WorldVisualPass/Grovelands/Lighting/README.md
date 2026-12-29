# Light in the Grovelands

[Watch the 30-second Unity capture](Grovelands.mp4) · [View all six comparisons at full size](Comparison.png)

![Original and revised light at the shore and among the columns](Grovelands.png)

The upper-left light follows the highlights on the bark. Wind breaks up the shafts and moves small flecks of light across the ground. Rain cools the openings and softens their edges. Twilight follows the same twenty steps as the terrain palette, with a warmer sunset and a paler dawn.

At night, look at the ground below the violet forks. A living mycelial column casts a green-white pool that pulses with the vein in its stem. The pool follows lamp intensity and reaches up to three cells, as described in [Choir country](../../../../FELLING-WORLD-DESIGN.md#34-the-grovelands--choir-country-tier-24). Neighboring sources share the ground without piling up brightness.

The effect is active in the surface Grovelands in the flat 16×24 view. Both art settings use it. Only visible, explored, exposed ground receives the effect. Hidden, badly split, burning or extinguished columns stop contributing on the next world redraw. The shader animates the existing visibility texture using presentation time. It leaves visibility, targeting, weather, saves and turn timing alone.

## Capture marks

These silent Play Mode shots use seed 65 and the existing traveler. Each lasts five seconds at a fixed world tick. The two columns in the still comparisons use the same position, tick and art setting. Independent weather, foliage and creature animation can land on different frames.

| Start | Scene | Zone | Player | Tick | Art |
| --- | --- | --- | --- | --- | --- |
| 0:00 | Sun through the canopy | 0.8.0 | 32, 17 | 3010 | Standard |
| 0:05 | Rain on the floodplain | 0.8.0 | 32, 17 | 5410 | Standard |
| 0:10 | Sunlit shelves | 0.8.0 | 32, 17 | 3010 | Polished |
| 0:15 | Last light | 6.5.0 | 37, 9 | 6010 | Standard |
| 0:20 | The living pillars | 6.5.0 | 37, 9 | 9010 | Standard |
| 0:25 | Moonlit clearing | 6.5.0 | 37, 9 | 9320 | Polished |
