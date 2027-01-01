# The Grovelands as the first complete region

## What someone should remember

“I went west for a rope mender. The flowers turned their teeth up. I got the ore out, but I needed it more than he did.”

That sentence is a proposed playtest outcome. The test is whether someone can tell a different, equally specific story on their next visit using the same rules. Give the player something to **carry, risk, spend or walk away from**. Keep every errand personal. Companions help in combat. The player chooses the route, carries the goods, makes the thing and deals with the consequences. Prices and stock can inform a decision at hand without demanding a survey of shortages before leaving town.

This is a production plan. The named systems below exist at the Grovelands lighting revision `919208854`. The walks, presentation changes and acceptance tests are proposed. Freeze new systems while working through them. Keep the standard start at Sill. A regional playtest may start locally.

## First playable journey

Start **in Morrowfast at 3,6** with ordinary sight and an ordinary pack. Look for a job or leave immediately. Orrit Coilstitch needs one unit of choir-iron. The suggested source is **1,5**. Travel west through **2,6** and **1,6**, then north. Check the current path, occupants and harvest requirements in play. Do this on foot in a continuous save. A succession of fresh zone loads can hide a broken edge, a lost follower or a missing return route.

| Beat | What to make clear in play | What to resist |
| --- | --- | --- |
| In town | A person, a visible task, an exact quantity and a return destination. Check the work offer when already carrying iron. | Requiring a conversation before an ore can count. |
| Under the canopy | One stretch to simply walk. Let a bend or break in the trees reveal where the next safe footing lies. | A road to every object or an encounter at every boundary. |
| At the source | A real working side, a way back and the consequence of digging. A player who can afford to buy or bring iron can respect the grove. | Labelling every ore deposit a mandatory objective. |
| On the way back | Pass something changed by the outward walk. A broken shelf, a spent vein or a quieted Bell Tree is enough. | Respawning a threat or replacing a collected item for effect. |
| With ore in hand | Keep it, sell it, satisfy an open order, or work it into a suitable weapon at a usable forge. | Implying the same unit can fund two outcomes. |

The [work definitions](../Assets/Scripts/Gameplay/World/RegionalSituations.cs) set one ore for 24 drams and one fire clay. [One recorded visit](Verification/MachineSystems/MorrowfastCarriedOre20261126/README.md) got an ordinary trade offer of six drams for that same item. Use the live quote. Six is an observation from that visit. The job pays differently because a particular person needs the material for a particular repair. If everyone always takes the order, test the usefulness and visibility of keeping iron before adjusting payouts.

## Work in this order

### 1. Find where a player loses the thread

Walk the route once without accepting work, once from an empty pack with a request, and once already holding ore from Cinderhold at **6,6**. Give another player only the goal of coming home with something useful. Record where they stop, miss an action, mistake a solid face for a door, or have to read an external guide. Mark any assisted or self-directed test. Check the [existing travel notes](REGIONAL-GUIDANCE.md) in Q and Tab, Look with L, the action list, inventory and work receipt. Travel notes refer to the point of departure. Keep location and bearing honest.

Fix the first broken link in that order. A useful fix could be the speaker's working posture, the approach tile, a missing action condition or a consequence that was buried in a log. Start with spatial cues. Use the existing focused panel for the exact cost or requirement. Keep distant, unrevealed entities out of the HUD. Clear a stale hint as soon as the owner, offer, floor or visibility changes.

**Exit check.** A fresh player can find a useful action, explain its cost before committing and return without coaching. A returning player with the item can complete the exchange straight away. Save, quit and Continue preserve the exact payment, inventory and receipt. Declining or cancelling does nothing.

### 2. Make the decision travel with the player

Trace one ore by identity from the vein or a shop. Bring it to both recipients on separate saves. Check buying with a light purse, refusing to dig, using the last ore, closing the menu mid-selection, and returning to an empty vein. Check tools and a full inventory before consuming a turn or taking payment. Keep the player free to visit Cinderhold, head home or use what they found on the spot if the real prerequisites are met.

Bring the same ore to a [forge](../Assets/Scripts/Gameplay/Preparation/MineralPreparationPart.cs) in a third save. Show a compatible unequipped weapon, its free enhancement slot and the actual one-unit cost. Check that the changed weapon can be equipped. [Choir-iron](../Assets/Scripts/Gameplay/Items/EnhancementChoirIron.cs) checks the defender's material tags. The `SporeShambler` blueprint has fungal material. The ordinary `Shambler` with the tendril lash inherits flesh. Never promise extra damage just because the drawing looks fungal. Test a hit against each and make the combat receipt explain the difference.

The Choir offers the strongest counterpoint to coin. A [stocked speaker](../Assets/Scripts/Gameplay/Economy/ChoirOffering.cs) can give what it holds for blood. Check cost against maximum health, refusal at low health, an empty shelf, a full pack, offering once, and returning. Check the hand and portrait agree with the actual shelf. [Grove law](../Assets/Scripts/Gameplay/Factions/GroveLaw.cs) already makes digging and player-caused ignition consequential. Make it possible to understand the risk before acting. Keep the response tied to the act. A wildfire spreading beyond the original ignition should never produce a flurry of identical player charges.

**Exit check.** Each successful route changes the next few minutes in a way the player can name. They have the paid goods, the weapon, the intact ore or the gift and health cost. Verify a cancellation and a reload at each transfer. No second deposit, payment, bonus or standing change after loading.

### 3. Give a familiar attack several good answers

Keep the [shambler's two-cell line](../Assets/Scripts/Gameplay/AI/CommittedMeleePart.cs) trustworthy through windup, strike and recovery. The first lesson is to step aside. Later fights test the price of that step.

| Real space | Decision to test | Failure to fix |
| --- | --- | --- |
| Open floor by the seep | Step sideways and close during recovery, or fall back beyond reach. | The tell is obscured by dapple or rain. |
| Shoulder of a shelf | Take the free shoulder now or back out toward a different approach. | A painted seam looks like a usable cell, or a hit reaches the wrong level. |
| A second visible enemy | Which side exposes the player to the other attacker? Can retreat separate the two? | A second strike is unreadable or both exits are sealed before the cue. |
| The return after giving blood | With less health, wait for an opening, avoid the fight or risk a fast counter. | Combat becomes a compulsory toll on every trip. |

Scout examples in generated terrain first. Use controlled tests for missing cases. Keep the exact tile cadence. Preserve the locked direction, the payment for the windup and the recovery window. Avoid random retargets, surprise splash damage and enemies spawned in response to a dodge. If one input still solves everything, change the starting geometry and spacing first.

**Exit check.** Replay each position twice with different legal choices. A player can predict which cells the strike threatens and explain why they changed tactics. A companion can help fight without taking over gathering, deliveries or purchases.

### 4. Give each formation a different reason to return

The [formation table](../Assets/Scripts/Gameplay/World/Generation/Formation.cs) has four entries in the Grovelands pool when duplicates are removed. The [regional atlas](../Assets/Scripts/Gameplay/World/Generation/GrovelandsAtlas.cs) has five geographic influences and twelve current layouts. These are different design tools. A basin and a corridor can both shelter a seep. The player should still be able to tell what they can do there.

| Formation | First read and useful choice | Return or refusal to verify |
| --- | --- | --- |
| Grove | See clean water in a recess and real red growth at the edge. Can I take water safely? What does the sign warn against? | Inspect the stock after drawing water. Leave the red growth alone on one run. A decorative berry must never look ready for harvest. |
| Tendril Fen | Read the living speaker against the water and the dry neck beside it. Which way can I approach without fighting? | Return after a gift. Contrast the empty hand with a live offer. Leave room to walk past. |
| Fruiting Wall | See a breach, a route around it and the cost of a shortcut. Which side of this shelf do I want to fight on? | Break a real section. Verify the opening, sight, shadows and return route after a load. Test an intact wall as a control. |
| Composting Field | Rows can lead the eye to a working patch. Does this pocket still have anything worth searching? | Inspect a real cache before and after trying it. A failed yield must remain distinguishable from a missed input. Keep ordinary rows visually quiet. |

Keep [quiet stretches](GROVELANDS-COMPOSITION.md) between decisions. Let the next view be an empty clearing sometimes. Walk the same formation as a wide approach and a tight bend. Watch a journey from both ends. A real [Bell Tree](GROVELANDS-LANDMARKS.md) warns of a hostile mosshulk close to the tree. Keep the source concealed until sight allows it. A quiet bell promises nothing about other enemies. Treat the other tree stories as concepts.

**Exit check.** On two different seeds, ask someone to identify all four kinds of place from short, unlabeled walks. Ask separately which actions were worth the detour. Rework a formation if it is memorable in a still but the player never chooses to stop there. An intentionally quiet approach can succeed by itself.

### 5. Join the region and test the second trip

Run the following as separate, continuous journeys, then combine them in a campaign. The coordinates are world addresses. Confirm current generation on each build. Use the debug start only for diagnosis.

| Walk | Look for |
| --- | --- |
| Morrowfast 3,6 west to 1,5 and back | Job, ore, standing, a real way out, and proof of settlement. Repeat with carried ore. |
| Morrowfast east toward Cinderhold 6,6 | An alternative place to use what you carried. Respect the intervening named sites and their existing generation. A second order cannot consume the first ore again. |
| 6,3 east to 7,3 and back, then south through 7,4 and 7,5 | Find the crossing in both directions. Compare the low and high approach, walk below a span and return in rain. Keep the next step readable in jade water. |
| Seed 65 at 0,5, 3,9 and 6,2, as individual regressions | Check the grove, breach and pocket under ordinary sight, twilight, darkness, return and reload. At 2,0 on seed 234 compare the warning with the actual mosshulk. |
| 7,3 east to 8,3, then back | Test the Spread edge as a seam. Keep the carried goods, travel note, companion, status, camera and footing. Avoid a jump in shade or a forest reflection on dry ground. |

Start one trip from the normal Sill campaign. One player should reach the region with goods, another without them. Do a return after an interruption, after losing sight and after F5, quit and F6. Check actor positions, ownership, health, reputation, stocks, completed work and visible changes. Keep a pre-change save. A known location must not regenerate to show new art. A future settlement gets a separate physical acceptance test and stays out of the economy tests until it has its own content.

### 6. Decide whether to move on

1. **Understandability.** In the next small playtest, give five people no instructions beyond coming back with something useful. Aim for four to complete a round trip without help. Record the first mistaken assumption and the first voluntary detour for each. Keep an informed developer run separate.
2. **Choice.** Observe at least two defensible uses for the same resource and two answers to the same attack. After a second trip, ask which decision the player would change. If the answer is always the same, repair the weakest alternative. Keep changes local until a repeat run shows why they worked.
3. **Art and control.** With normal fog, full HUD and the existing player, keep the hood, adjacent threat, next step and usable side of a station distinct at 1080p and 800p. Check keyboard and controller separately. Verify a quiet view, a crowded one and a fight in rain. Preserve the cell-by-cell rhythm.
4. **Correctness and speed.** Require clean transfers, reciprocal crossings and no new failures against the same baseline. Compare incremental draws to forced draws on the actual GPU. Repeat matched standalone routes. Split first entry, idle, all walk frames and paid movement. Publish p50, p95, p99, worst and counts past 16.67 and 33.33 ms. Aim for 60 fps on the reference Mac. Investigate recurring misses even if average throughput is high. Capture footage in a separate run. Measure on a real handheld before promising a handheld target.

**Order of investment.** Start with the one-ore journey. Fix the obstacles it exposes, repeat the trip, then tackle the four formation tests. Follow the first convincing playtest with a longer unassisted session. The next region should inherit one carried decision from the Grovelands and give the returning traveler a reason to see an old place differently. Pick the next seam from what people actually used.
