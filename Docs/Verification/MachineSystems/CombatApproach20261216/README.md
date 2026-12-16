# Charging Strike in the rental yard and North Works

## The choice

When I pick a direction to move, who am I agreeing to hit? Darret stands two cells west of the traveler in the rental yard. Ordinary movement already suggests asking him to step aside. Charging west used to take a step and hit him immediately. At North Works the same command hit “something,” killed an unseen sari-snake and awarded 42 XP.

Requiring a target would lose the three-cell move on clear ground. Asking after moving would spend the turn before the player could refuse. The skill now checks the first visible contact along the known path and asks before committing to a nonhostile strike. A visible enemy still needs only the directional input. If an undisclosed body stops the actual move, the game neither names it nor attacks it. An empty path never grants permission to strike a newcomer.

The test of this choice was whether a traveler could decline, use the ordinary interaction and keep the skill ready. A warning that named a hidden creature, charged for declining or silently switched targets would fail that test.

## What happened in play

| Starting situation | Input and result |
| --- | --- |
| Darret at (55,18), traveler at (57,18), tick 5530 | Before the change, charging west dealt 4 plus 2 and left Darret at 24/30 HP. Afterward, the player saw his name before moving. Esc and simulated gamepad B kept both positions, tick 5530 and zero cooldown. |
| Same start, explicit approval | In the first accepted run the traveler took one step to (56,18). A hit for 10 and momentum for 5 left Darret at 15/30 HP. The clock advanced to 5540 and cooldown showed 29. A later approved swing missed and still cost one turn. |
| Darret placed one cell west | Decline, interact west and ask him to step aside. Darret moved from (56,18) to (55,18), kept 30 HP and the traveler spent an ordinary turn with the skill still ready. This checked the request, not a later walk through the gap. |
| Darret moved, was concealed or the cudgel was removed during the question | Answering yes no longer authorized that action. The traveler stayed put and spent nothing. Starting with no matching equipment explained what to equip. |
| Clear line or hidden blocker two cells away | On a clear line the traveler covered all three cells. With the hidden blocker the traveler stopped after one step with no strike, spent one turn and had 29 cooldown left. |
| North Works at tick 3820 | A concealed adjacent snake remained at 14 HP. The traveler stayed at (40,12) with no time or cooldown charged. The log only said “You cannot charge that way.” Disclosing the same snake allowed an ordinary attack without a warning. A miss still spent the turn. |

## Scope and verification

The private Mac player used GameBootstrap and ordinary menu, direction and confirmation inputs. Yard skill points and the cudgel were supplied, then the skill was purchased normally. The checks used saved encounters with controlled placement, disclosure and interruptions. They do not measure balance, hardware controller behavior or a complete progression run.

The initial native runs exposed 34 failures in 105 checks for contact, two in 145 for interrupted skill recovery and a failing skill description check. One later wide-body test had no attack observer attached. Moving that observer into setup fixed the test. The final focused run passed 1,302 checks with no failures and skipped only the opt-in save contract writer. Another 30 throwing comparison cases passed in the earlier wider run. No full regression or public package was attempted.

The equipment check derived all eight carriers from loaded blueprints. It covered Mace, Cudgel, Warhammer, OldWorldPipe, ThunderHammer, DissolutionMaul, CounterweightMaul and CurationSaltRake. Other checks covered eight directions, reach, wide travelers and targets, held movement, obscured paths, a changed relationship, replacement equipment and interruption. This consent rule applies to player-directed charges. It does not add a question to ordinary AI actions.

## Interrupted skill recovery

A second mistake appeared when a skill was removed during its own movement event. Its replacement or stored record kept the pre-action cooldown. After a paid action the same skill now retains its recovery wherever it is registered. A longer recovery is preserved. Throwing keeps its own rules.

For this adversarial check a controlled callback removed the skill on the step from (57,18) to (56,18). Both runs stopped before attacking, left Darret at 30 HP and advanced to tick 5540. One kept the skill absent through Continue and restored it afterward. The other restored it during the movement callback. Both retained the same ability identifier, displayed hotbar slot 4 and 29 turns of cooldown. No item that grants Charging Strike is implied by that check.

## Continue and review

Seven fresh loads matched the saved encounter checks for canceling, approving, a changed contact, open ground, a hidden blocker after a step and the concealed and visible snake. The comparisons included position, time, HP, equipment, pack, skill and cooldown. The two grant-loss reloads above were separate. An isolated copy of the traveler retained turn 24,337, 11/43 HP, 705 drams, 32 pack entries and the three effects on the tempered short sword. All four original save and backup files retained their SHA-256 hashes.

Independent review covered the first contact rule, interrupted cooldowns, gameplay records and simulated restoration. The useful distinction for other movement skills is whether a step already happened. Refusing before that step and being interrupted after it have different costs. The skill list itself still has crowded row text in this resolution. The selected description is a separate panel.

## Screenshots

Before the fix a concealed creature could die and award XP.

![North Works before the fix](1-unseen-before.png)

Choosing west now asks about Darret before the first step.

![Confirmation in the rental yard](2-confirm.png)

After declining, the traveler can use the nearby interaction.

![Ask Darret to move](3-ask.png)

A hidden creature immediately west no longer gives away its identity, loses HP or grants a reward.

![Blocked direction with no strike](4-unseen-after.png)

The field manual describes the same rule before purchase and after learning. A last text-only edit separated the visibility rule from the damage bonus and removed a redundant cooldown from the paragraph. The follow-up run passed 223 focused checks, including both skill readers. The shortened description was then checked in the private player.

![Charging Strike in the field manual](5-skill.png)
