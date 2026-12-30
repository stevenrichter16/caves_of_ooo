# Earlier field trials · CR3 and CR4

These runs used CR3 `20430c825` and CR4 `e90751036`. The featured animals attacked in 14 of 30 encounters. In 3 of those attacks the renderer submitted no strike drawing. The [1× samples](Prior-Other-attacks.png) follow the rows here. Column two marks each attack. [Frame data](Prior-Other-attacks.csv) gives exact sample times.

| Row | Build | Encounter | Animal result | Strike samples | Final traveler HP |
| --- | --- | --- | --- | --- | --- |
| 1 | CR3 | billfight | damage | 20 | 39 |
| 2 | CR3 | billfight-3 | armor stop | 0 | 40 |
| 3 | CR3 | billfight-4 | miss | 22 | 40 |
| 4 | CR3 | billfight-6 | damage | 18 | 39 |
| 5 | CR3 | billfight-7 | damage | 19 | 39 |
| 6 | CR3 | slope | damage | 22 | 8 |
| 7 | CR3 | slope-3 | miss | 18 | 2 |
| 8 | CR3 | slope-4 | miss | 0 | 0 |
| 9 | CR3 | sting | damage | 28 | 34 |
| 10 | CR3 | viper | damage | 17 | 36 |
| 11 | CR4 | billfight | miss | 0 | 40 |
| 12 | CR4 | slope | damage | 21 | 11 |
| 13 | CR4 | sting | damage | 24 | 37 |
| 14 | CR4 | viper | damage | 17 | 36 |

## Interruptions

- In CR3 `billfight-3` the punch takes 1 HP from Magpie. The bird attacks on sample 43. Armor stops the blow. The held contact surface remains through sample 50. Sample 51 restores the ordinary bird.
- In CR3 `slope-4` Sari Snake misses as Sky Sari kills the traveler on sample 119. The camera changes from 21.25 to 25.5. The sheet keeps the original crop.
- In CR4 `billfight` the first hand lands and the second misses. The bird misses on sample 51 while the held contact is still visible.

## The frog after stun

[Reedfrog at 1×](Frog.png) · [3× inspection](Frog-close.png) · [Color and ownership](Frog.csv)

The first CR4 `reedfight` records rain with no Wet flag on Reedfrog 63748. The punch deals 2 HP on sample 10. The animal keeps its body after the held contact ends at sample 49. The log reports the end of stun on sample 64. The cyan color remains for 24 further samples, about 433 ms including sample 64. Ordinary color returns as the frog moves on sample 88. The frog never strikes.

The table counts pixels below 16 red, above 76 green and above 61 blue on a 0–255 scale in the animal’s 16 × 24 cell with the recorded offset. Samples 49–87 each have at least 21 such pixels. Samples 88–91 have fewer than five. These thresholds describe this scene.

[Messages and events](Prior-events.csv) cover this stun and the interruptions. [All animal attacks](Prior-Alternate.csv) and [openings without a reply](Prior-Openings.csv) identify each run and its source hash. Each run has independent rolls.
