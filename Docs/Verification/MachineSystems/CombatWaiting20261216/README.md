# One more turn at Gleaners

## What the player needs to know

Can I watch one more exchange without agreeing to ten? Beside a scrabbler, the Wait menu advertised 10 and 100 turns as if they were available. Both were correctly refused but the generic travel warning hid the reason. Asking for points of interest could instead suggest there was nowhere worth going. In safety, **B** stopped a long wait and also tried to rest. In the first replay it reported full health at tick 270. A held movement trigger could move twice in the corresponding input test.

## Choice and implementation

A first visitor needs to see that only the long waits are blocked. Anyone returning to the fight can still decide to spend one turn. A lightly equipped traveler can back out for free. Hiding both choices would make them difficult to discover. A new confirmation would slow down a deliberate single turn.

One read-only decision covers both long waits, the point-of-interest map, automatic walking and exploration. Show an enemy warning for a rendered, visible threat. Keep the wording generic when the reason could identify hidden terrain or a source. A visible enemy gives the same cue even if a hidden hazard is also present. Keep the original passive, footprint, collision and known-ground rules. Ask again at commitment and before each automatic step, since the preview may be stale.

The first private replay also showed why the interrupting input needs its own turn-free handling. Returning immediately after a stop prevents the same press from becoming a rest, an attack or a menu choice. Ignore held pad controls until released. For keyboard movement and waiting, wait until the repeating keys are neutral, so releasing only Shift in a chord cannot start waiting again. A fresh press works normally. The tradeoff is that a command intended to replace automation needs a second press. A finished wait now has its own completion message.

## Ordinary controls in a private Mac build

- At the southern dispatch yard (62,16), **LT + B** showed the blocked long waits. Back, the two long choices, auto-explore and the point-of-interest shortcut all left the traveler at tick 497 with 40 HP. Both movement commands suggested a deliberate step. No hidden cause was named.
- Fresh Continue returned to that encounter. **Wait one turn** reached tick 507. The scrabbler had time to act and missed. In the earlier run it landed a hit from the same start. The next Continue retained that result.
- In safety at (40,24), ten turns ran from tick 130 to 230. B stopped the 100-turn option early at tick 270. Nothing else happened until a fresh press invoked the health check at that same tick. Separate long waits stopped with Period at 470 and a directional trigger at 500. Neither held state advanced again or changed the cell. A further Continue held position and time. Older lines in the quiet approach’s history came from its pre-fix checkpoint. The new wait messages begin below them.

![A long wait is blocked while an enemy is in sight. Waiting one turn is still available.](1-danger.png)
![The refusal tells the player how to wait one turn at a time.](2-ten.png)
![After Continue the scrabbler gets its turn when the traveler chooses to wait once.](3-one.png)
![An uninterrupted ten turns finish at the southern approach.](4-ten.png)
![A deliberate stop ends the long wait without a second action.](5-stop.png)

## Tests and limits

The initial 124-case run had 12 failures including a later health drop from 16 to 14 after a start at 10. That branch incorrectly advanced to tick 40 instead of stopping at 30. After the first fix 450 cases passed. The in-game stop exposed the second issue. Twelve of 54 tighter cases then failed, including three checks for explicit blocked labels. The final overlapping suite passed 464/464 with no skips. Do not add the suite counts together.

The health change is tested by setting HP between automatic steps. The comparison now catches a net loss since the previous step. It cannot detect a hit fully offset by healing in the same step. Threat changes during a menu, simultaneous unseen steam, an unrendered blocker, partial chord release, held repeats and disconnect were native tests. The Mac used a virtual pad and keyboard through the game’s input system. Native checks compare the exact turn before and after a keyboard stop. The in-game captures prove the stopped position and absence of further repeats. Only refusal of automatic movement was played here. The separate stair command, rest eligibility and non-automatic movement are unchanged.

Private build only. The traveler's isolated copy retained tick 24337, position, 11/43 HP, 705 drams, 32 inventory records and the three temper effects after Continue and save. All four original file hashes matched. Independent source and gameplay review. Local records under `~/coo-verification/runs/CombatWaiting20261216` include `first.log`, `gameplay.log`, `release.log`, `verified.xml` and `release-save-compatibility.json`. No full-suite, hardware controller, performance or public-package claim.

The useful follow-up for any “stop” action is to watch what the same input does on the next frame, including whether a new command starts as it ends.
