# Archway • the first playable upper floor

[Watch the crossing, the snake below and the stocked crate breaking](OldRoad.mp4)

The 16-second movie comes from a separate seed 65 replay in the isolated foreground player. We staged daylight and the approach at (43,15). The character walked both routes with directional inputs. At tick 39840 the snake and the player shared (43,18) on different levels. We put two pieces of dried meat in the eastern crate, hit it six times, picked up both pieces on the paving and walked down the east steps. The movie samples gameplay at 24 fps, trims input and menu waits, and enlarges the crate sequence. No interpolated game frames or audio.

## The Old Road at (8,7)

A traveler comes south through the arch, turns west, climbs the steps and crosses back over the road. The narrow path down the middle remains three stones wide. The dark marks by the eastern steps are from the earlier fight.

![Continuous walk under the arch, over the bridge and down the opposite stairs](Passage.gif)

One consecutive 21-step walk in the foreground Mac test player after removing the eastern crate. One screenshot per step, shown at four steps per second with a brief hold. All images are actual game crops enlarged with nearest-neighbor scaling. The world seed, initial arrival and clock were controlled. The snake moved on its own.

## The same road before and after

Wink above and Archway below. Seed 65, fresh (8,7), local (40,12), tick 39660. All 2,054 original visible survey rows matched, with three new empty crates in the second capture. The bridge uses the existing south street. Nothing was placed across the main east–west route.

![Matched arrival before and after the bridge](OldRoad.png)

## Passing each other

In the first walk the player was staged on the approach at (43,15). After three south steps the traveler occupies (43,18) on the lower road. Only the span fades.

![Lower walk with a cutaway](Below.png)

After climbing the western stairs, the player and a sari-snake share (43,18) at tick 39840. The player stands above. The snake remains on the road. Both are alive. The player has taken no damage.

![Two live bodies in the same column](Above.png)

## Breaking a stocked crate after Continue

At (47,18), face east with Interact, open the wooden crate and store two dried meat. Save and reload on the raised court at tick 39880. All 2,092 visible rows matched. The first implementation tried to spill into solid ground and the first display fix missed portable objects. We repeated the test on the same stocked save after correcting both.

![Intact crate, three damage stages, food on the pavement, cleared spot](Storage.png)

The final replay shows 10, 8, 5 and 2 HP, the spilled stack and the cleared paving. A second hit with the same artwork at 7 HP is omitted. Stepping east and picking up returned both pieces. After descending we fought the same snake on foot. Two dagger hits dealt 5 and 8 damage, bleeding took the last point and the player gained 42 XP. Saving again at the foot of the eastern stair at tick 40380 and using Continue matched all 2,093 visible rows. Surveys record occupants and positions. Automated tests separately assert cell identity, level and inventory ownership.

After an earlier combat replay, a controlled clock advance to 45650 showed the arch in night rain. Rain cover beneath the bridge needs separate testing.

![Night rain and stairs after the fight](Rain.png)

## Desktop observations

The arrival and three westward steps used the same staged world, clock, camera and commands. The same 327 changed fog cells were uploaded in three batches. Small samples include timing noise.

| Sample | Wink | Archway |
| --- | --- | --- |
| Fresh arrival | 6,251 writes in 7.36 ms | 6,353 writes in 10.17 ms |
| Idle after arrival | 249 frames, no map passes or fog uploads | 252 frames, no map passes or fog uploads |
| Three steps west, per pass | 244 writes, 3.24 ms | 251 writes, 3.68 ms |
| Five steps under the span, per pass | 191 writes, 3.10 ms | 228 writes, 3.07 ms |

The approach after relocation had different creature positions. The timing there is indicative only. Each of five crate hits on the final replay caused a single incremental pass with 81–87 cells checked and 55–61 writes. None uploaded fog. The post-combat 21-step walk averaged 220 writes and 2.77 ms per pass with 20 fog uploads. Another 155 idle frames had no passes. The storage menu and return had no map passes over 335 observed frames. Movement still scans 2,000 cells per step. A pre-existing ComputeBuffer disposal warning remains on quit.

## Limits

One fresh site, one orientation and two fixed stair connections. The immutable masonry cannot be demolished. Pursuit does not yet plan a route over stairs. The two surfaces share visibility and lighting inputs. Independent Look, ranged targeting, weather shelter, special actions, other view modes and long-term memory behavior need review. Version 8 remains the save format without an upper floor. Worlds containing one use version 9 and need Archway or later. No personal save was used.

[Upper floor design and remaining work](../../../WALKABLE-UPPER-LEVELS.md)

The Quick.json sidecar in the isolated raised saves still labels the data as version 8. The actual compressed payload carries version 9 in both headers. Continue uses that payload and passed the checks above. Synchronize the metadata in the next save pass.

## Automated verification

582 EditMode checks passed in the final isolated run with no skips or inconclusive results. These included both save versions, movement and targeting, multi-cell contacts, zone transitions, crate destruction, interaction menus and ordinary Old Road access. Across nine fixed seeds (1, 17, 64, 65, 777, 817, 1729, 3391 and 88041), only 64 and 65 placed the crossing at (8,7). Both had a clear lane centered on x=43. Every sampled (13,5) stayed flat. Foreground walks used seed 65 only.
