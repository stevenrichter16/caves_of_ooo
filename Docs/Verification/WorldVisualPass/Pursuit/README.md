# Pursuit on the Old Road

[Watch the chase, fight and return down the east stair](Pursuit.mp4)

In the Spread, go to Old Road (8,7) and look south of the main junction. At seed 65 the west stair starts at local (39,20), the east stair at (47,20). Newly generated roads need room for both courts. Earlier visits keep their existing layout.

## The snake finds the stairs

![Six turns in Archway and Pursuit, from the same save](SixTurns.png)

Same player, camera, seed, time and starting save. A sari-snake starts on the road under the player at (43,18). After six waits in Archway the snake is still there. It stayed below for all twelve waits. In Pursuit the snake leaves the arch, rounds the west wall and climbs on turn six. It reaches (42,18) on turn nine and attacks on turn ten. The player never moved. The stairs give a hunter a real route while the deck prevents melee through stone.

## Look above and below

![The player on the bridge and the snake underneath, both at the same coordinates](Look.png)

Press **L** to look. At a visible overlap, **Tab** switches between the two surfaces. The square moves with the selected floor. Pressing Enter on the other floor points to the stairs. No turn passes. A simulated controller's point-of-interest request also stopped while the enemy was visible. The automated routing tests cover clear travel to both floors and either stair with the other blocked. The live controller check covered the safety stop, direction previews and individual steps.

## A refused pickup stays put

![After loading, Look finds the corpse on the bridge and packed road below](StillAbove.png)

After the fight we climbed down and walked back under the corpse. The pickup command found nothing below. Walking around and up the west steps brought us to the body, which was too heavy. An earlier attempt moved it to the road on refusal. A regression test also found that a solid foundation could leave the item without a cell.

Rollback now uses the original position and floor. A pickup hook that moves the item between floors invalidates the transfer. The final refusal left all 2,089 survey rows unchanged. After F5 and Continue the same 2,089 rows matched, including the corpse on the bridge. Rows were compared after sorting because load can change enumeration order. Other wildlife took slightly different routes between the two playthroughs.

## Verification

- Ran 791 targeted Unity EditMode tests. All passed, including both new pickup regressions, a mid-pickup move between floors, gas costs on separate surfaces, a hidden Look target, a blocked stair on either side, no melee through the deck and remembered pursuit floors. The nine-seed placement check found the existing crossing on seeds 64 and 65. No change to generation.
- Used the isolated foreground Mac player at 1440 by 900 and normal zoom. The staged daylight save starts at tick 39840. The player waits with Period. The snake acts on its own. Screens use enlarged game crops with their original Focus panels. The 20-second movie is a separate replay from before the pickup correction. It contains no pickup attempt. It samples at 24 fps, trims waits and the level-up panel, enlarges the fight and adds captions. The final build reproduced all ten chase positions. Damage varied between fights.
- Loaded the older Archway file whose title said 8 while the file stored 9. After saving, the summary and both binary version fields all read 9. Flat saves remain version 8. Continue at tick 39940 restored all 2,089 survey rows, 18 HP, bleeding and the adjacent snake. The player killed it, walked east and used the controller to go down, up and down. The cues correctly pointed to (47,20) below and (47,19) above. The separate return from the road matched 2,094 rows.
- Render measurements below compare the first ten waits from the same save. This samples renderer work. It does not measure total turn time. The newer run draws a moving enemy and a combat result. Its cost increased.

| Ten waits | Archway | Pursuit |
|---|---:|---:|
| Mean cells checked per pass | 77.6 | 90.9 |
| Total tile writes | 528 | 645 |
| Mean render time | 1.56 ms | 1.80 ms |
| Fog uploads | 0 | 0 |

Neither run repainted the map or uploaded fog in the idle and Look checks. The final player also had zero passes in 240 idle frames on the road and 253 frames inspecting both levels. Four eastbound steps still checked 2,000 cells each, averaged 225.5 writes and 2.79 ms, and uploaded fog four times. The ten-step return to the body averaged 2.89 ms with one fog upload per step. No long-duration memory test. The existing ComputeBuffer disposal warning remains at player exit.

## Remaining limits

The pilot still shares column visibility and ground light. Separate projectile lines, weather shelter, equipment recovery and removable supports need their own tests. Mouse hit selection has code coverage gaps. Live play used the keyboard and simulated controller. No new surface type or region was added.
