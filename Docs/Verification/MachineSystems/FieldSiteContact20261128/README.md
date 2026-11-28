# One admitted strike at the Stump fishing site

The first defense trial compared the ordinary strike and the protected resolution of one contact attack. This builds on the [verified trap and box placement](../SecureStumpPlay20261128/README.md). The site-wide coverage calculation and player enrollment remain design work.

The experiment used a private fork of the seed 65 GameBootstrap save at tick 8460 in `Overworld.2.5.0`. The original CampBox `71584` stood at `(45,13)` with 14 HP. The harness supplied LakePerch `71585`, placed a test response on CampBench `71588` at `(43,13)`, assigned them to the encounter, and moved the player to an observation point at `(47,19)`. It cleared the exact existing sari-snake `urqu:-1:s0` of its previous pursuit goal and assigned it to this box. The other creatures remained in play. An ordinary CampBench has no defense rating.

| GameBootstrap comparison | Tick 8470, first wait | Tick 8480, second wait |
| --- | --- | --- |
| Response strength 5 | The snake moved from the pool at `(43,11)` to the ledge at `(44,12)`. The box stayed at 14 HP. | The snake struck the box for one point of structural damage. Box 13 HP, exact perch retained, snake alive. |
| Response strength 6 | The snake reached the same ledge and the box stayed at 14 HP. | The box stayed at 14 HP with the exact perch. The native death path left one corpse, `71590`, on the ledge and the log reported the interception. Player XP stayed at 28. |

The strength 6 branch loaded the saved prepared encounter, matched the recorded starting fields, then changed only the assigned strength. The response ran on the enemy's ordinary turn and the engine returned control to the player. F5 and a fresh title-screen Continue retained box health, exact contents, the resolved encounter and the same one corpse. When the player waited again, a separate sky-sari killed the player. The box, perch and existing corpse still matched. The saved encounter test separately exercised the replay guard. Actual corpse pickup and processing remain unverified.

Seven new Edit Mode cases initially failed against the missing implementation. The completed run selected 167 cases, with 166 passes, zero failures and one explicitly ignored save-contract generator. The eight dedicated cases include an unscheduled callback, a different snake, a scheduled approach, moving or reinstalling the target, and a save round trip. Independent review covered source, archive hashes and the matched play receipts. The saved corpse carried a native venom-gland harvest entry. Loot acquisition and line of sight across sealed corners were outside this run. After closing the private session, all 880 ordinary Quick files, 87 pre-existing tracked edits and two preference files matched their starting bytes. The current Mac app remains `c216af284`.

[Intercepted strike screenshot](protected-contact.png) · [Recorded state and test results](observations.json) · [Coverage design](../../../SECURE-FIELD-SITES-AND-COLLECTION.md#how-secure-is-calculated)
