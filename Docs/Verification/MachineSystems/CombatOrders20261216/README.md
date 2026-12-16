# Stay during a fight

December 16, 2026 · Private Mac player · GameBootstrap

## What would a traveler expect?

If I ask an injured recruit to stay, can I leave them out of my fight without asking them to take a beating? A new traveler can leave someone at the edge of danger. A returning traveler can protect a retreat without turning a recruit into a free sentry. A traveler going light can still reverse the order beside the recruit. The decision is whether to let the recruit join a pursuit.

## What failed

Kesset Lowbank, scribe (10070) joined at 2270 with 13/20 HP. In the original running game an Arc Bolt sent the recruit east from (37,8) to (38,9). I gave Stay there at 2280. The log promised the recruit would stay. Two ordinary waits took Kesset to (39,9) and (40,9), next to the snake at (41,9). Giving the same order before casting kept the recruit at (37,8).

In a separate run I asked Kesset to stay before an adjacent snake attacked. Kesset went from 13 HP to 9, 8 and 1, then died without trying to defend. The snake kept all 14 HP. See `base-chase`, `base-before` and `base-self` in the run folder.

## What changed

Stay ends an active hunt before it can search, reposition or pursue. It does not remove unrelated duties or undo a paid action. It remains possible to move a companion by force or explicitly ask them to step aside. There is no saved anchor or automatic return.

A waiting recruit who actually loses HP to a perceived hostile in contact can answer that same attacker on their next scheduled opportunity. The most recent eligible attacker occupies a single saved reference on the recruitment. Contact, perception, allegiance, peace and life are checked again. A different occupant cannot inherit the response. The usual combat rules and any required windup still apply. Interruption, a changed order, leaving reach or missing that opportunity cannot bank another action. The original owner can be elsewhere for local defense. Calling other party members still requires the player in the same zone.

## What I played

The private player loaded an existing encounter at (37,9) in Overworld.10.10.0 at 2260. The verification setup provided Recruit, Arc Bolt and 40 Ego. I used hotbar 4 and north through normal controls, then saved the actual successful recruitment. That save predates the change. Kesset had no injected goal. A second, controlled sari-snake (12619) supplied the same starting geometry in each run. The distant snake waited six actions to isolate pursuit. The adjacent one chose its own actions. Damage rolls varied. These are controlled encounters.

After casting, the same saved chase at 2280 fed both the order and cancellation trials. Stay took no time or supplies. I saved again before the next action with the old hunt still on the stack. Continue preserved that state and Kesset remained at (38,9) through 2300. The gamepad selected Follow at 2300. Three ordinary westward steps put the player at (34,9) and Kesset at (36,9) at 2330.

Canceling the order with the gamepad let the recruit advance to (39,9) at 2290. I also moved the target out of sight to (62,9) in two controlled copies before choosing. After Stay there was no search and Kesset stayed at (38,9). Cancel instead left an actual last-seen search at (39,9). Ordering Stay with the mouse before casting held the original (37,8) through 2300.

With a free snake at (37,7), an actual bite left Kesset at 12 HP at 2290. I saved before the next opportunity. On Continue the same recruit responded without moving at 2300. The left hand missed, the right failed to penetrate and the snake bit Kesset again, leaving 11 HP and bleeding. That is one ordinary action with the usual hand attempts. There is no guaranteed hit or safety. From the same bite I moved the attacker to (41,9) before advancing the turn. Kesset stayed at (37,8) with 12 HP and no queued response. The snake moved to (40,8).

![Before the change, Kesset has walked right up to the snake after promising to stay.](1-turn2.png)
![Stay keeps Kesset beside the traveler for both waits.](2-held.png)
![After Follow, Kesset walks west with the traveler.](3-walking.png)
![Kesset defends on the same tile after Continue. The snake can still bite again.](4-answer.png)
![From the same saved bite, the attacker moves away and Kesset holds position.](5-answer.png)

## Verification and limits

Before implementation, 30 of 37 order tests passed. The seven failures covered active pursuit, search and five contact cases. An intermediate 568-test run passed, then three extra controls failed against that version. Those exposed a dependence on the leader's zone and on the age of the follow goal. Expiry now follows the recruit’s own end of turn, including a skipped action. The final focused run passed 586 of 586 including 43 order cases. Look in `~/coo-verification/runs/CombatOrders20261216` for `red.xml`, `green.xml`, `edge.xml`, `proof.xml`, the branch logs and private save comparisons.

The ten successful comparisons in `stay`, `held`, `cancel`, `lost-hold`, `lost-cancel`, `defend`, `gone`, `after`, `check-early` and `check-follow` compared tick, positions, HP, visible roster, order, goal and target, pending response, carried items and equipped identities on fresh Continue. An earlier capture named `issued` reused a diagnostic filename and was repeated as `stay`. The normal traveler was copied separately. After Continue and save the measured zone, position, tick 24337, HP 11/43, drams, 32 inventory entries and the three effects on item 2075 matched. All four production save hashes matched.

Independent design, source and recorded play review found no remaining blocker in this scope. The extra departure and stun tests exercise active turns only. No guarantee of survival, identical rolls, automatic return, forced displacement immunity, full regression or Intel execution. Apple M5 private Mac player with Unity 6000.3.4f1, four build warnings, no frame-time benchmark. Public Mac unchanged at d77ca9942.

**Lesson.** Test an order at the point where the player changes their mind, then repeat after a real interruption. Checking only the idle recruit would have missed both failures.
