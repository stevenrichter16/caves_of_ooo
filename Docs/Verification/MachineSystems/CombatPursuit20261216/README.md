# Who can you see in a chase?

At the dispatch yard a marlback scrabbler “loses sight of you and searches its last position.” Whose position? When the traveler watches a creature chase someone else, should a sighting that only the creature made appear in the log?

## Decision

Tell a traveler trying cover when they have lost a pursuer and when it detects them again. Announce a third party only if the traveler can currently see both creatures. A visible part of a large body counts. Even an anonymous message about an unseen target would give away a change in its location or detection. A pursuer can stop for treatment or run away, so the message makes no promise of a search step. An active hearing override uses “can no longer hear” and “hears … again.”

Keep the actor’s own perception and the developer events independent of the traveler’s view. Never sample perception a second time for a sentence. The design fails if hiding an actor changes where the hunter goes, if an ongoing search repeats the alert, or if a visible participant gets no cue.

## Private Mac player

I took hold of the beam east of the traveler, pulled it west and north, let go, stepped southeast and went east. The scrabbler lost sight at 487 and saw the traveler again at 497. It occupied the gap in these runs. Combat rolls were independent. The revised run resumed at 497 with the traveler at 24 HP. Old messages already in saved history remain intact.

For the other comparisons the private driver assigned a pursuit and called the yard soursprayer Copperstripe. I waited one turn from 497. Only its visibility changed between the two reacquisition cases.

| What the traveler could see | Before | After | What the scrabbler did in both |
| --- | --- | --- | --- |
| The target was beyond cover at 70,14 | Lost sight of Copperstripe | No disclosure | Remembered 65,16 and spent one of five remaining search actions |
| The target at 66,16 was concealed from the traveler | Saw Copperstripe again | No disclosure | Remembered 66,16 and reset to six |
| Both were visible | Both names appeared | Both names appeared | Remembered 66,16 and reset to six |

At 507 the hunter was at 64,16 in all three branches. After Continue in the lost-target branch it reached 65,16 at 517, with three search actions left. The target had moved to 68,13. It continued toward the remembered position.

![The scrabbler loses sight of the traveler at the gap.](1-cross.png)
![Before, a concealed target is named in the last line.](2-waited.png)
![After, the hidden encounter adds no pursuit line.](3-waited.png)
![The visible encounter identifies Copperstripe.](4-waited.png)
![A controlled sound hunter loses the stationary traveler.](5-still.png)

## Hearing and limits

A controlled comparison gave the scrabbler the sound-hunting capability. Waiting now produces “can no longer hear you.” A northwest step stamped noise at 507 but did not cause reacquisition by 517. The next check must examine turn timing with the authored pale stalker and matriarch. The direct tests exercised both creatures quiet and noisy behind cover. These tests alone cannot establish the timing of a scheduled encounter.

The old runtime failed 12 of 45 cases. The revised focused run passed 609 of 609. Tests included hidden and unexplored cells, concealed creatures, visible edges, interrupted pursuit, repeated search, both actual sound hunters and precedence of a different perception override. Five fresh Continue branches preserved the relevant actor positions and HP, inventory, equipment, player time and checked pursuit memory. A separate copy of the traveler kept 11/43 HP, 32 pack entries and all three effects on item 2075 at 24337. Four original hashes matched.

Independent source and recorded-play review found no blocker for these pursuit messages. A later ordinary hit at 517 did name the still-concealed Copperstripe. This is a separate combat reporting defect. Investigate that hit and reaction messages with the same disclosure test. Keep the direct player's own feedback and avoid exposing a hidden third party through a later outcome.

Apple M5 private player. No full regression, Intel run, public package or benchmark. Local evidence lives in ~/coo-verification/runs/CombatPursuit20261216, including red.xml, green.xml, beam.log, prev.log, fixed.log, checked-sound.log, comparisons.json and isolated.log.
