# Clearcast • two lines of fire on the Old Road

December 19 · Seed 65 · The Spread (8,7) · [Gameplay video](Clearcast.mp4) · [World ledger](../../../WORLD-VISUAL-PASS.md)

## When the road and bridge overlap

Stand on the bridge at (43,18). The snake occupies that exact spot one floor down. Aim an equipped dagger four cells west, towards the west stairs.

![Aiming four spaces west, with the earlier game on the left and Clearcast on the right](Aim.png)

The earlier game offered the snake’s condition at the start of aim and predicted first contact with it at (43,18). The real throw rolled a miss against the snake and left the dagger on the road. Clearcast aims along the brick paving. The same throw now reaches the upper landing at (39,18). The yellow landing outline, cursor, path and moving projectile share the deck height.

## How to try it

Open the pack with **I**. Use **Tab** to reach inventory, select the dagger and choose **Throw**. Use the direction keys to aim, then **Enter** to release. Walk onto the destination and press **G** to pick up. **L**, then **Tab** where both surfaces are visible, inspects the other floor. Changing Look does not let you throw through the bridge.

## What happened in play

![The dagger on the court after Continue, then the wounded snake on the stairs](Court.png)

I reloaded on the bridge, walked west four steps, picked up the same dagger and automatically equipped it. By then the snake had climbed onto the west stair. A southward throw took it from 14 HP to 7 HP and confused it. Reloading kept the dagger beside the wounded snake on the step. In a follow-up fight the player recovered it there and killed the snake with a counterattack, then walked back down, up and down again.

![Look on the lower road and on the bridge above at the same map position](Road.png)

On a separate post-fight save, I went up and down the east stair, walked four spaces west on the lower lane and threw the dagger two spaces north to (43,18). Look showed it on the road. Tab showed limestone on top. After Continue, I walked under the arch, picked up the same unit, passed through and walked back to (43,20).

The 29.5 second video combines these two foreground playthroughs and the earlier aim comparison. It crops the normal 1440 × 900 game and moves the Focus panel underneath for phone viewing. Menus and loading are cut, with brief holds on the text. The captures use the saves’ own clock, daylight, health, pack and enemy positions. No items were supplied and no actors were moved by the harness.

## Saves and rendering

The older Archway save at tick 39840 had a version 8 title summary over a version 9 binary. Both the earlier and new runs showed 2,089 matching visible rows. All three new quick saves reported version 9. Comparing the sorted visible rows before and after Continue gave exact matches for the west landing (2,090), wounded snake (2,086), and road (2,092). Look and actual pickup also checked floor identity, which the coordinate dump alone cannot prove.

| Same move at (43,18) | Earlier build | Clearcast |
|---|---:|---:|
| Idle game frames | 169 | 167 |
| Idle map passes and fog uploads | 0 | 0 |
| Map passes for aim and release | 1 | 1 |
| Cells checked | 89 | 88 |
| Writes | 68 | 65 |
| Map time in ms | 2.06 | 1.98 |
| Fog uploads | 0 | 0 |

One throw has different consequences in the two versions. These observations do not establish a speedup. Walking still checks 2,000 cells per step. The four east stair steps averaged 184 writes, 2.98 ms and two total fog uploads. Six road steps averaged 217 writes, 2.89 ms and six total uploads. The next 156 idle frames had no map or fog work. The existing ComputeBuffer disposal warning appeared when the isolated player quit.

## Checks

The initial run caught the bridge choosing a creature underneath and letting a throw take an item off the road. One assertion in the ground control also overlooked a visible dagger at the thrower’s feet. That control now checks for the correct item. The extended suite caught an invalid test layout that tried to attach a stair directly to a suspended span. Giving the stair a solid landing preserved the gap in the test.

The final isolated Unity run passed 1,406 tests. Coverage includes independent contacts from both floors, actual release and pickup over stone, a gap with a reachable far side, obscured contacts, direct and reaching attacks, splash footprints and declining gas before payment. In a simulation test, the retriever starts directly beneath the landing. Its normal turns take it up the stair to collect the exact item and back down to the thrower.

The build keeps existing supports fixed. A throw cannot cross floors. Payloads needing gas, persistent liquid film, heat, cold or charge fields can be thrown from the ground. Upper launches of those payloads are declined before payment. Lighting and sight still share the column. The test suite covers line queries, and the foreground recording focuses on physical throws. Full elemental spell presentation, independent fields and every forced-movement interaction still need separate checks.
