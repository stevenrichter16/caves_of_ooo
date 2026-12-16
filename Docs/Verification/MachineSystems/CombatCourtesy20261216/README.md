# Reconsider an attack without losing the turn

At Sill, the traveler sold a healing tonic and bought one gladroot seed. Dovrin Ternfold was still standing one step east. In the previous build, pressing 2 and east immediately resolved Flurry, killed him and hurt village reputation. The player had no chance to check the name.

## What changes

The existing attack question names the selected skill and its visible recipient. Nine direct equipment skills and Frostbind use it. Shank, Flurry, Backstab, Follow Through, Hook and Drag, Rend Armor, Conk, Slam, Disarm and Frostbind share one rule. The original action still owns equipment requirements, costs, effects, provocation and cooldown. An unarmed target keeps the ordinary Disarm refusal. Choosing an empty or concealed contact spends nothing and gives the same feedback.

A warning in the log would arrive too late for a single direction. Asking for every adjacent action would interrupt a rescue, Tumble or a routine attack on an enemy. The game checks the chosen person both when answering and inside the command event, where an earlier Part could have changed the situation. The pending choice lasts only while the question is open.

## Private Mac play

| Branch | Observed result |
| --- | --- |
| Sill, Escape | Tick 2490, 40 HP, four drams, Dovrin 20/20, both abilities ready. Continue retained the scene. Shank and N also left it unchanged. |
| Sill, ability manager | After Continue, choosing Flurry through the manager asked again. Declining left the farmer allied. Chat opened Trade at 2490, including the last purchase and five gladroot seeds in the pack. |
| Sill, Y | One Flurry, tick 2500, cooldown 34. Dovrin died, nine XP appeared once in the combat log and reputation changed. Continue kept the outcome. |
| Sill, simulated controller | After keyboard slot selection, stick east and A opened the question. B declined Shank. In a separate run A accepted Flurry. Dovrin survived at 3/20. Combat rolls vary across launches. |
| Tally | An ordinary southwest step explained how to ask Darret to move. The traveler aimed Follow Through, declined and chose Ask to step aside. Only the request advanced 5520 to 5530. After Continue a southwest step reached his former square at 5540. |
| Morrowfast | Flurry immediately struck the hostile southern snake. Combat advanced 3610 to 3620. Continue retained 17/44 HP, the other snake at 7/14 and cooldown 34. |

![At Sill, the question names Flurry and Dovrin Ternfold before anything happens.](1-question.png)
![After cancelling and using Continue, Dovrin still trades. His last receipt is for one gladroot seed.](2-trade.png)
![The simulated controller offers B to cancel and A to commit Shank.](3-question.png)
![The Tally traveler cancels Follow Through, then asks Darret to step aside.](4-after.png)
![Against the hostile southern snake, Flurry acts immediately and the other snake responds.](5-end.png)

## Checks and limits

The corrected baseline had 25 failures among 46 checks. One assertion initially expected the wrong capitalization in a pre-existing refusal. Four further tests failed against the first implementation when an earlier Part replaced or concealed the target, replaced an enemy with a bystander or supplied missing equipment during dispatch. All now refuse without spending a turn.

The first broader run passed 902 of 903. The Slam assertion also failed on untouched source at 923871595 (72 of 73 passed). Its unseen NPC correctly lost the action without a public message. The corrected test checks both visible and unseen landing cells, with one message only for the visible case. The final focused selection passed 1,019 of 1,019, including 38 direct confirmation tests. Counts overlap. Source and recorded gameplay were independently reviewed.

Private Unity 6000.3.4f1 GameBootstrap player on Apple silicon. The build reported four warnings, including an existing unused Backstab field. Separate traveler-copy Continue and resave preserved tick 24337, location, 11/43 HP, 705 drams, 32 inventory records and the three temper effects. Four original save and backup hashes matched. No save schema change, public package, physical controller, Deck or full regression. Party membership, stale changes and wider bodies are native-test coverage. Live evidence covers named residents and an enemy. Area spells, secondary hits and line attacks need their own contact rules.

The separate Lunge trial at Tally hit Darret for four and drew an eleven-damage reply. This is the next check. Local evidence is in ~/coo-verification/runs/CombatCourtesy20261216.
