# Combat Momentum verification

See the [design and balance table](../../COMBAT-MOMENTUM.md) and [short gameplay video](Momentum.mp4). Captures use the normal desktop zoom in the isolated Mac player. The video crops the same frames for phones, holds some frames and places parts of the existing sidebar below the action. The two encounters come from separate copies of seed 65.

## One dagger on the Old Road

The Pursuit test save opened on the bridge at (43,18) with an adjacent sari-snake, 18 HP and no Momentum. A dagger hit dealt 7 and drew blood. Throwing the same dagger dealt another 5. Bleeding finished the snake. After saving at tick 39,960 and choosing Continue, Melee and Ranged each had 10, with 10 in each of their separate Short blades tracks. Magic was untouched. All 2,090 visible survey rows matched. The action footage predates the reader layout revision and the unarmed classification fix. The restored screen uses the revised reader.

![The two dagger tracks after Continue](TwoTracks.png)

## Learning and decay

The flat version 8 test save at (55,10) in the Grovelands received two spells through the skill system in a separate copy. The player began with zero Momentum. The test placed a sleeping troll three cells south. Ground Surge hit it, a second request while cooling down was refused and Arc Bolt landed. The two accepted casts totalled 20 Magic and 20 Galvanism. The test enabled damage immunity for the subsequent melee exchange and switched it off before saving. No Momentum was supplied.

![Arc Bolt in the rain](ArcBolt.png)

The troll died from bleeding after nine Short blades swings. Against a second staged target, a sari-snake, the next dagger attack took Short blades and Melee to level 1. The accompanying punch added 10 Unarmed points. Throwing the dagger missed and still trained Ranged. Another paid Arc Bolt intercepted the troll's corpse for zero damage and took Magic to 30. A tree strike added no Melee practice.

After returning to (55,10) the game saved at tick 19,390. Continue matched 1,524 visible rows and the same Momentum values. The isolated check enabled damage immunity again while waiting, then turned it off. The player took no offensive actions during these waits.

| Track | Continue | 40 waits | 90 waits |
| --- | ---: | ---: | ---: |
| Melee | 110 | 107 | 100 |
| Melee / Short blades | 100 | 100 | 100 |
| Melee / Unarmed | 10 | 7 | 0 |
| Ranged and its Short blades | 10 | 7 | 0 |
| Magic and Galvanism | 30 | 27 | 17 |

![Earned levels after Continue](Earned.png)

![Both permanent levels remain after 90 waits](Floor.png)

![What the reader explains on Tab](Details.png)

## Checks

- The broader Unity EditMode run passed 1,055 checks after correcting two issues. First-use wording conflicted with Charging Strike's distinct momentum damage message. The Lunge test expected a named attack while its source was concealed. Its setup now exposes the attacker and retains the original assertion.
- 55 checks passed after the two-page reader change. After identifying the fist classification in play, 217 focused cases passed, including all 25 CombatMomentumTests. The sets overlap.
- Direct checks cover penetration and miss recovery boundaries, independent clocks, permanent thresholds, hidden contacts, non-player actions, real throws, guaranteed strikes, bleeding, confusion, poison, refused commands, routed spell recovery and saved fractional turns. A 30-turn Ground Surge with 200 prior Magic points committed 27 turns while keeping its maximum at 30. The in-game spell shots start at zero. They show how progress is earned.
- The F3 overview, Tab details and return to play stayed at tick 39,960. The return and following 120 idle frames recorded zero world paints and zero fog uploads. A separate movement sample still checked 2,000 cells. These counts support the idle check only. No timing improvement is claimed.
- The isolated player still reported its existing ComputeBuffer cleanup warning on exit. The numbers are a first balance pass. The payoff over a full campaign needs playtesting.
