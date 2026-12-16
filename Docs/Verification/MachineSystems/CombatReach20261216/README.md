# Who would Lunge actually hit?

At Tally, the traveler stood at (57,18) with a buckler. Darret Colwick stood one step southwest. In the previous private player, choosing Lunge southwest dealt four damage and drew a reply that cost eleven HP. The traveler had no chance to reconsider.

## Decision

Ask once for the first visible non-hostile person within reach. The same unit direction is used for the question and the action. If the first person, contact square, visibility or direction changes, the action stops for free. The game repeats its ordinary melee trace at dispatch. It never substitutes the person farther down the line. The two-square reach uses the same rule on diagonals. A loose item stays on the floor, while visible solid furniture can stop an attempt.

There is one current player skill with this exact reach rule. Charging Strike moves its user. Bursts and secondary effects can affect several people. They need their own checks. No faction, damage, cooldown or AI rules changed.

## Tally play


- **Keep the peace.** Escape at the named prompt left Darret at 30/30 and the traveler at 40/40. Lunge was ready and time stayed at 5520. After a fresh Continue the traveler asked him to step aside. That cost a turn. He moved to (55,18) with full health at 5530.
- **Commit at full reach.** From the equivalent earlier save with Darret two squares west, the question named him again. Accepting dealt four damage followed by two from bleeding. The traveler stayed put. Continue retained tick 5540, Darret at 24/30 and nine turns of cooldown.
- **Change the relationship.** From the nearer save the traveler confirmed Follow Through. Darret retaliated. The next southwest Lunge went straight through without another question. Continue kept the traveler at 29/40, Darret at 14/30 and the cooldown at nine.
- **Change the input.** After selecting the skill from the keyboard, aiming with a simulated stick and cancelling with B kept both characters healthy at 5530. A separate diagonal attempt confirmed with A took one turn and left Darret at 18/30. These trials cover the inputs only. The damage rolls varied.
- **Try empty ground.** Facing east gave “No visible target within 2 cells.” The clock stayed at 5520 and Lunge stayed ready.

![Lunge names the quartermaster before the traveler commits.](1-question.png)
![After Continue the traveler asks Darret to step aside.](2-aside.png)
![Two squares west, the controller prompt offers Attack and Cancel.](3-question.png)
![A deliberate two-square Lunge and the next bleed tick.](4-result.png)
![Now hostile, Darret can be targeted without a second warning.](5-second.png)

## Verification

Before the change 19 of 85 focused checks failed. The final focused selection includes all 38 earlier adjacent confirmation cases, 26 reach cases, the prior Lunge integration checks and related input, targeting and combat suites. All 1,105 passed. Native cases cover all eight directions, both distances, an intervening bystander, loose items and solid furniture, a hidden first occupant, a dark intermediate cell, a disclosed footprint edge, empty and out-of-range lines, missing equipment, and altered direction or occupancy inside the command event. The counts overlap with the preceding selection.

The private Unity 6000.3.4f1 GameBootstrap player was built on Apple silicon with four existing warnings. The controller trials used simulated inputs. This is focused verification. No public package, physical controller, Intel or Deck execution, or full regression. The local run is under ~/coo-verification/runs/CombatReach20261216. The prior unguarded contact is under CombatCourtesy20261216/next-reach.

Independent source and recorded play reviews found no blocker. The real encounter used one person in the line and acquired hostility through play. Intervening people and hidden contacts were covered in tests. The reload checks used the keyboard branches.

A separate copy of the traveler’s save continued at 24337 with 11/43 HP and 32 pack records. The short sword retained its three effects. All four protected save hashes matched after verification.

The useful distinction was being able to change one's mind while passage was still possible. The same attack remained immediate after Darret chose to fight. A question about the destination alone would miss a bystander closer to the traveler.
