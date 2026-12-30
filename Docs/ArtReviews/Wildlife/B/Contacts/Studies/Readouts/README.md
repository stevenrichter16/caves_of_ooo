# The steward’s bill and the spider’s poison

[Real-time gameplay](Replay.mp4) · [1× crops](AtScale.png) · [4× details](Detail.png) · [Repeat and moth](Repeat.png) · [Spider HUD](Readouts.png)

At normal zoom the player needs to see **who missed, who landed a blow and who took poison**. In both BR8 resident exchanges I could follow the bill to the traveler. The short dash could pass for a foot shadow. The directed eastward bite left the resting spider clear. This was an informed review. Blind recognition remains untested.

## The traveler missed and the steward hit back

A queued fist attack missed the resident at (48,4) on tick 3610. The steward hit west at 3618 on the same Unity frame. The bird kept all 22 HP. Each turn cost ten ticks. The game rolled damage independently.

| Input take | Marker on steward | Samples | First clear | First Hurt | HP lost |
|---|---|---:|---:|---:|---:|
| BR7 · 143423cd2 | 16×4 over bill | 14–24 | 158.3 ms | 66.6 ms | 1 |
| BR8 · 030df1808 | 8×2 underfoot | 8–12 | 158.3 ms | 91.6 ms | 6 |
| BR8 repeat | 8×2 underfoot | 13–23 | 150.5 ms | 67.2 ms | 5 |

The bar’s top left moved from (478,146) to (482,158). HP fell immediately. The first BR8 take went 91.6 ms between the first two counter frames. The red selection outline still crosses the opening pose.

## Poison belongs to the traveler

Directed 10E held tick 3610. One bite took 4 HP, leaving 20. Poisoned and Paralyzed appeared over the traveler. BR7 drew a ring on the **resting spider** at (440,460) from +407.9 to +466.9 ms, then a two-pixel dot at +1000.2 and +1041.9 ms. Both disappeared in BR8. In 10W the same cell relative to the traveler was empty ground and both effects survived.

| Take | Rings on spider | Elsewhere, rings / samples | Elsewhere after rest, rings / samples |
|---|---:|---:|---:|
| BR7 east | 1 | 3 / 13 | 2 / 8 |
| BR8 east | 0 | 3 / 13 | 2 / 9 |
| BR7 west | 0 | 3 / 14 | 2 / 9 |
| BR8 west | 0 | 4 / 13 | 3 / 8 |
| BR8 resident west | 0 | 3 / 16 | 2 / 11 |

BR7 west ended at +1192.5 ms. BR8 caught its fourth ring only at +1216.6 ms, the last sample.

**Resident control.** One wait in BR8 produced one attack with two fang hits (1 and 2), then 2 poison damage. Three floating slots showed 1, Poisoned and 2. The log supplied the other 2 and Confused. BR7 lost 5 from two attacks (1 and 4) with paralysis and no poison. Both showed one westward lunge. Eastward clipping still needs resident input coverage.

## What remains

- Five directed westward misses per build kept the 16×4 traveler marker. Both BR8 directed moth armor stops showed contact cels 0, 2, 3, 4 without a miss bar, Hurt or damage.
- BR8 paid-check-3 used two inputs against a staged moth. The fist missed. A wait allowed the moth to miss 433.3 ms later. The traveler still displayed Attack. Only 25–33 of 64 return-bar pixels matched gray across ten samples. Neither side lost HP.
- The compact renderer moves the stationary gray dash when the marked creature is visibly striking. It clips free poison particles over another disclosed actor. Vertical counters, moving neighbors, fog changes and audio remain unverified.

## Evidence

[Cases](Cases.csv) · [Events](Events.csv) · [Dashes](Dashes.csv) · [Poison](Poison.csv) · [Moth](Moth.csv) · [Crop coordinates](Samples.csv)

All 23 RGB streams matched SHA-256. Both owner flags held across 2,002 samples. Seed 65, Flat16x24, 1280×800. Input used staged travel and queued controls. Directed takes used fixed resolver rolls. Zero is the wildlife attack. Pixels start at top left. IDs are local to a take. Sum only `player_hp_loss` in Events.

Count one ring per consecutive run of the 80-pixel pattern in a neighboring cell. Green ≥130 and ≥120 above red and blue. Dot checks cover directed takes. Gray tolerance is six levels per channel against each terrain’s bar color.

The silent film preserves 737 Unity timestamps within takes. Steward starts at 0, 1.083 and 2.150 s, directed east at 3.233 and 4.883 s, west at 6.508 s, resident spiders at 8.016 and 9.083 s, and the moth at 10.140 s.
