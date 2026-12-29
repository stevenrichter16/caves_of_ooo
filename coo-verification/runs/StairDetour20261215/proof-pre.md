# Walking past the Ginmere nest

## The choice

From the bend in Ginmere, will asking for the stairs take the bypass the traveler just walked, or step into the hollow that Examine warns about? The earlier [walk around the nest](../NestReturn20261215/README.md) showed a two-step way past it. Without a change, the same traveler asking for the stairs went straight into the nest. Stopping before every trigger would also block harmless greetings and previously spent hazards. The useful distinction is whether a visible step can still cause trouble for this traveler.

From the saved approach at (55,19) in Overworld.2.7.2 at tick 2690, Shift-comma previously took one step west. At 2700 nest 20675 had awakened 16 pricklebrows at (54,19) and the walk stopped. See `~/coo-verification/runs/EmptyCache20261215/stairs-west.log`. The destination was the up stair at (40,12), 15 cells away by the shortest possible set of steps.

## Matched private Mac play

PLAY

PHOTOS

## Rules and coverage

Stair travel checks each candidate placement, including the destination and every occupied foot, then checks the next step again before moving. It can choose a different reachable stair. When the only route crosses a visible, active step hazard, travel stops without spending a turn and explains why. The traveler can still move manually. The filter is optional for other path searches. Existing terrain costs, hostile interruptions and ordinary movement remain in place. This is a check on visible step triggers, not a guarantee against every danger.

The data cases cover the nest, greatdew, wine-leaf sundew, spike and fire traps, pressure plates, bear traps, three rune types and a loaded spring trap. The tripwire case uses its runtime trigger on a visible ground object. Controls include faction exemptions, jammed mechanisms, disabled snares, spent nests and traps, invisible owners, fog, a wide traveler, a newly visible obstacle, a second staircase and a blocked destination. A quest marker and a friendly threshold are safe. Controller travel retains its prior conservative policy for undisclosed triggers. Only disclosed state can relax that rule for a spent nest.

Initially 19 new cases failed alongside 170 passing controls. The first fix exposed a mistaken faction in the test fixture. Player-tagged actors belong to Player even when another tag says Villagers. Both factions are now checked. Independent source review also found that the controller could infer a change in an unseen nest. Both new counterexamples failed before the correction and passed afterward. Follow-up review found no remaining blocker.

The final EditMode run on clone4 passed 533 of 536. All 22 stair, 79 controller, 91 world-input and 10 pathfinding cases passed. Three generated-store cases failed with identical full names, messages and stacks in the [prior combined run](../UnderfootGather20261215/README.md). They remain open. The older Stump layout failure was outside this selection.

LIMITS

## Lesson

Check what a convenience command actually steps on. The dangerous and harmless versions of the same object can warrant different paths, but only once the traveler can distinguish them. If a hidden state alone changes a stair route, or an ordinary visible greeting becomes a roadblock, this rule needs revisiting.
