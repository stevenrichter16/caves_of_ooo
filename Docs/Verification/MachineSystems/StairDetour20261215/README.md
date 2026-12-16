# Walking past the Ginmere nest

## The choice

From the bend in Ginmere, will asking for the stairs take the bypass the traveler just walked, or step into the hollow that Examine warns about? The earlier [walk around the nest](../NestReturn20261215/README.md) showed a two-step way past it. Without a change, the same traveler asking for the stairs went straight into the nest. Stopping before every trigger would also block harmless greetings and previously spent hazards. The useful distinction is whether a visible step can still cause trouble for this traveler.

From the saved approach at (55,19) in Overworld.2.7.2 at tick 2690, Shift-comma previously took one step west. At 2700 nest 20675 had awakened 16 pricklebrows at (54,19) and the walk stopped. See `~/coo-verification/runs/EmptyCache20261215/stairs-west.log`. The destination was the up stair at (40,12), 15 cells away by the shortest possible set of steps.

## Matched private Mac play

From that same saved approach in the new build, Shift-comma reached (40,12) on Overworld.2.7.1 at 2850 with 40/40 HP. That is 15 walking steps and one level change. A fresh Continue kept the landing. Descending again at 2860 confirmed the original nest was still untouched and no pricklebrows were present.

A separate run interrupted the walk with a virtual controller shoulder press at (53,18) at 2710. The game said “You stop.” The controller prompts were visible, so the keyboard-only menu picker stopped after capturing C. The private save had already been recorded. After a fresh Continue there, Examine still showed the undisturbed nest. Asking for the stairs again reached exactly the same landing at 2850.

On a third branch a deliberate step west at 2690 still roused all 16 at 2700. Examine reported the nest had already been disturbed. No items, terrain or actor states were supplied for these branches. The starting point was the earlier earned Ginmere approach. Screenshots show the menu layer. The private logs and serialized positions establish the route outcomes.


![The nest warns anyone who steps on it.](1-before-actions.png)
![After stopping and reloading, the nest is still undisturbed.](2-bypassed.png)
![The shortcut reaches the floor above. C offers the way back.](3-landing-actions.png)
![Walking straight west by hand still wakes the nest.](4-disturbed.png)

## Rules and coverage

Stair travel checks each candidate placement, including the destination and every occupied foot, then checks the next step again before moving. It can choose a different reachable stair. When the only route crosses a visible, active step hazard, travel stops without spending a turn and explains why. The traveler can still move manually. The filter is optional for other path searches. Existing terrain costs, hostile interruptions and ordinary movement remain in place. This check covers visible step triggers. Other dangers can still interrupt or hurt the traveler.

The data cases cover the nest, greatdew, wine-leaf sundew, spike and fire traps, pressure plates, bear traps, three rune types and a loaded spring trap. The tripwire case uses its runtime trigger on a visible ground object. Controls include faction exemptions, jammed mechanisms, disabled snares, spent nests and traps, invisible owners, fog, a wide traveler, a newly visible obstacle, a second staircase and a blocked destination. A quest marker and a friendly threshold are safe. Controller travel retains its prior conservative policy for undisclosed triggers. Only disclosed state can relax that rule for a spent nest.

Initially 19 new cases failed alongside 170 passing controls. The first fix exposed a mistaken faction in the test fixture. Player-tagged actors belong to Player even when another tag says Villagers. Both factions are now checked. Independent source review also found that the controller could infer a change in an unseen nest. Both new counterexamples failed before the correction and passed afterward. Follow-up review found no remaining blocker.

The final EditMode run on clone4 passed 533 of 536. All 22 stair, 79 controller, 91 world-input and 10 pathfinding cases passed. Three generated-store cases failed with identical full names, messages and stacks in the [prior combined run](../UnderfootGather20261215/README.md). They remain open. The older Stump layout failure was outside this selection.

The private Mac GameBootstrap build finished with four warnings on Apple silicon. On an isolated copy, Continue and a fresh save preserved tick 24337, location, 11/43 HP, 705 drams, 32 carried entries and the three tracked effects. The four original file hashes matched. Independent review covered the source and recorded gameplay. No physical controller, Intel execution, performance measurement, public Mac refresh or full regression. The blocked-only route was a native case. The real trip had a bypass.

Evidence including the test comparison, isolated saves and turn records is in `~/coo-verification/runs/StairDetour20261215`. Sheet 99 shows two new views. The earlier nest warning and untouched Examine images matched the new captures byte for byte and the gallery omitted the duplicates.

## Lesson

Check what a convenience command actually steps on. The dangerous and harmless versions of the same object can warrant different paths, but only once the traveler can distinguish them. If a hidden state alone changes a stair route, or an ordinary visible greeting becomes a roadblock, this rule needs revisiting.
