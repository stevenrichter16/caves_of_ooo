# Stay clear until the dive ends

December 16, 2026 · Beating south of the First Tent · Private Mac player

**Move off the shadow and stay off it until the dive ends.** The mark stays where the sky-sari picked its target. Stepping away and immediately stepping back can still get you hit.

![The old Look view gave only thirst and a short log message](01-before.png)

## What a traveler can see

The host of a hunted wayfarer had 29 HP. The nearby snake and pursuers filled the log. A bird marked the traveler’s tile. The only text cue was “A shadow crosses you.” Looking down reported thirst while the sprite covered the warning on the sand.

The immediate message now says what to do. The shared warning in Look and Examine checks the current mark using the same cover rule as the dive. It appears ahead of ordinary conditions. The warning has no promised number of player turns, since the attacker advances the dive on its own actions. The mark is visible evidence even if its source is outside view. It gives away no hidden target or bird. The game still uses the original art.

![Continue with a live mark on the traveler. The warning is above HP and thirst](02-on-mark.png)

![After a step east the original square is still marked](03-stepped-off.png)

![The sand is clear again once the bird lands](04-clear.png)

## Matched branches

An earlier private trial supplied placement at the First Tent, standing, a sworn host and hotbar setup. The player walked south, returned across the edge and waited. The bird chose its own target. This test used the existing save at tick 4020 in Overworld.5.18.0. The player was at (18,0), the wayfarer and snake were nearby, and the dive was already in progress. Each comparison started in a fresh private player with ordinary keyboard input through GameBootstrap.

| Choice after Continue | Outcome |
| --- | --- |
| Look at your own position | The current danger was readable even with the original short log line retained from the save. Looking used no turn. |
| Step east, inspect the original tile, then step east again | The warning stayed on (18,0), then disappeared at resolution. The traveler reached (20,0) at 4040 with 29 HP. |
| Wait twice | The dive caught the traveler on the original square. The traveler died. |
| Step east and immediately step west | The bird still dived at the traveler. One run was fatal. On the final build the bird missed and the traveler answered with Rejoinder. |
| Start before the mark and wait | The new warning appeared as the bird chose the tile. |

![A new dive gives the instruction when it starts](05-new-mark.png)

A new traveler needs an instruction when the danger appears. A returning visitor needs to be able to check it after the log scrolls away. A lightweight traveler can respond with a step, without a special item. A blocking popup would interrupt other actions. Moving the mark with the victim would contradict the actual escape. The return branch showed the difference between avoiding the attack and surviving an attack roll. The health outcomes belong to this incident and can vary.

## Verification and limits

- The initial native run reproduced three warning or hidden-name failures. It also reproduced an older Look assertion that expected a live fire to show intensity. The corrected test checks intensity 2 in a preview and the actual 6 turns on that recipient. Fire behavior is unchanged.
- Follow-up checks distinguished a visible empty landing from an occupied tile and exposed a report about newly placed cover outside the player’s sight. A player who has moved beyond sight now gets only a generic end message. A bystander is never substituted for the selected traveler. A simultaneous prepared strike keeps its own warning.
- 320 focused Unity EditMode cases passed with one skipped opt-in contract generator. Both SkySari and OldSkySari were tested natively. The ordinary bird was played. The direct Look path was played. Examine uses the same warning in source. No new controller, elder bird, public build or full regression claim.
- A private Apple silicon build in Unity 6000.3.4f1 reported four warnings and no errors. A separate copy of the existing traveler continued and saved again at 24337. Location, 11/43 HP, 32 inventory entries, equipment, money and all three tempered effects matched. Four original file hashes stayed unchanged. No new saved fields or changes to damage, timing or movement.
- After the fatal wait, the private capture helper tried to read the dead traveler’s missing map cell. Its text dump reported a null reference after the death messages. The player log had no corresponding exception. The death screen and log confirm the outcome. No post-death map inspection or save was used.
- Independent review covered the design, source and recorded comparisons. Local evidence is in `~/coo-verification/runs/CombatShadow20261216`, with pre-change branches in `CombatGuest20261216/shadow-*`. No timing benchmark was attempted.

When the warning represents a location, inspect the location before moving, after moving and after resolution. A log-only check would have missed the hardest moment to read.
