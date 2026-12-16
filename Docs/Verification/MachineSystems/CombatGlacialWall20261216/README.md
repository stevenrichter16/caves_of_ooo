# Where will Glacial Wall leave a gap?

December 16, 2026 · Private Mac player · GameBootstrap

Aiming the spell used to leave Focus describing grass and the traveler. A failed cast gave no reason. Two pieces with a gap read as a wall two paces wide. The new preview shows the three places that could freeze, looking in the direction of each cast. Choose a different angle, step away or spend the spell. No extra confirmation or change in power.

## A gap can be useful

![East reads ice, gap, ice while the snake stands in the center.](01-east-gap.png)

The traveler at (40,12) faces east. There is water with an armed frost lichen trap one space ahead. A snake occupies the middle of the proposed wall two spaces ahead. Reading left to right, the north end and south end can freeze. The snake keeps the middle.

![Two sections form and the snake trips the frost trap.](02-sprung-trap.png)

The snake reached (41,12) through the gap. The trap fired and the snake slipped. It ended frozen at (41,11) with all 14 HP. The trap supplied the freeze. The wall itself left that snake unharmed. Continue kept both ice sections, the spent trap and the frozen snake.

## Why a stationary traveler could see through ice

![Before the visibility fix, both snakes still show through a full ice wall.](03-stale-sight.png)

The first reload check failed. Two snakes remained visible after the cast, after saving and waiting without taking a turn. They disappeared on Continue at the same tick, with the same positions and HP. The view had repainted the changed cells without recomputing sight for a traveler who stayed still.

![The same clear cast hides both snakes on the very next view.](04-blocked-sight.png)

A change in wall positions now prompts one visibility refresh on the next world frame. Multiple changes before that frame share a refresh. The traveler sees the same shadow before and after Continue. Moving west once brought the nearer snake back into view around the south end at (42,14). The wall bought separation, without guaranteeing a safe rest.

![In the separate thaw check, meltwater replaces the ice and both snakes are in view again.](05-thaw.png)

Here both snakes started farther away so we could wait. After a fresh Continue, the traveler stood still. At 3890 each ice section had one turn left. At 3900 the sections had gone and the two snakes at (43,12) and (43,13) were visible. The three new water films had three turns remaining, then one at 3920 and none at 3930. The game writes four turns of water and counts the melt turn immediately. The existing water at the trap is separate.

## Controls and comparisons

We used the earned ArmedWater checkpoint east of North Works, seed 65, at 3820 with 29/43 HP, an already loaded trap and two active sari-snakes. A private driver supplied the skill on key 3. The field case kept the original occupants. Other copies repositioned those same two actors and, for obstacle cases, placed a sandstone wall. We used ordinary direction, cancellation, movement, wait, save and Continue inputs. This did not exercise learning the spell.

| Situation | What happened |
| --- | --- |
| Original field | East read gap, ice, ice. Escape returned to movement with no cost. Pointing east with a virtual controller also kept the turn. Committing formed ice at (42,12) and (42,13). |
| Solid center or first diagonal step | Focus said Path blocked. Both attempts explained the need for a clear path two spaces ahead. The clock stayed at 3820 with no cooldown. |
| Side pillar | East read solid, ice, ice. The pillar stayed. Two new sections closed the rest. |
| Diagonal | Southeast placed ice at (43,13), (42,14) and (41,15). A creature one step from the caster did not stop the cast. |
| Cost | Successful casts went from 3820 to 3830. The first decision after casting showed 39 cooldown and seven turns of ice. Mouse selection of hotbar slot 3 and cancellation were free. |
| Clear path | Three sections blocked sight. At 3840, after one westward step, the traveler was at (39,12) and the near snake had gone around the end. |
| Walk away | From the same clear start, cancel and walk west twice. The traveler reached (38,12) at 3840 without spending the spell. The snake reached the existing trap and froze. |

## Scope and evidence

The preview and cast share the same path and slot checks. Preview uses visible, explored cells and disclosed occupants. A question mark means the slot is out of sight. Casting checks real occupancy again. A creature with ordinary movement collision can leave a gap, while a wall in the approach stops the whole spell. Neither this preview nor the outcome promises which way an enemy will move.

A transient zone counter tracks changes in the positions of entities tagged Wall, including placement, swaps, removal and changed footprints. Ordinary actors and off-zone changes did not trigger a fresh sight pass in the control. SetZone already forces a redraw. No save fields changed. Direct changes to tags, other sources of obscurity and synchronous messages during the action before the next render are outside this check.

* The first native run had 14 expected missing previews and 86 passing controls. The second had five expected stale views and four passing controls. The final combined run passed 708 of 708, including all eight directions, hidden occupants, a wide body, failed casts, routed costs, expiration, visibility, cursor and door checks. These are focused tests.
* A broader spell-effects selection passed 602 of 605. The three failures reproduced with identical messages in six tests on unchanged a57ce379d. Two catalogs expect 49 spells and find 51, and the showcase cannot execute Caustic Draw. They remain open.
* Six fresh encounter reloads matched time, location, HP, visible snakes, cooldown, exact ice and occupancy, carried item identities, stack counts and worn gear. Checkpoints covered the clear cast, thaw branch, center gap, unmodified enemy placements, stone refusal and diagonal. A pre-fix ice save also loaded with the snake at (43,13) hidden from Look. In the separate meltwater save, Look on (43,13) showed a 14/14 HP snake and the films expired again at 3930. The intervening fight can diverge. An isolated copy of the traveler at 24337 preserved the position, 11/43 HP, 705 drams, 32 carried entries, equipment and three recorded temper effects after Continue and saving. All four production hashes matched.
* Independent review challenged movement collision versus spell obstruction and the cost checks. Routed cases now check command acceptance, waiting for effects and payment. A second review checked wall placement, motion, reloading and ordinary incremental drawing. An independent gameplay reviewer confirmed the gap, blocked sight, time, cancellation and melt. Thaw is visible on the ground without an explicit melt message.
* Apple M5, Unity 6000.3.4f1, isolated private Mac player, scripted keyboard, pointer and gamepad input. Final private build succeeded with four warnings. No production launch, physical controller, Intel, performance benchmark or full regression. The public Mac still ends at fbe40f122.
* Run files are in ~/coo-verification/runs/CombatGlacialWall20261216. See question.txt, red.xml, sight-red.xml, complete.xml, wide.xml, previous.xml, records-live, the live captures, shadows.log and the isolated traveler comparison.

The useful comparison was taking two steps without casting. A trap already in the way made that a viable alternative. Checking the same view across Continue exposed a second bug that matching only position and HP would have missed.
