# Can a grip come back after a shove?

December 16, 2026 · Sill · Private Mac GameBootstrap

A traveler at 11 HP had already been seized. Trying to walk away risked a failed Strength check. Fighting in place left the traveler exposed to another squeeze. Would spending a spell to force the creature off actually buy a turn to get away?

The old game looked at the distance again at the start of the victim's turn. A strangler could walk back into contact and continue squeezing without a new grab. Even the message that it was stunned and unable to act could be followed immediately by a squeeze.

## What changed

A grip ends when contact breaks, the holder dies or the holder loses the ability to act. Losing movement alone leaves the grip intact. Walking back into reach cannot revive a released grip. A new grab still requires a qualifying hit. Repeated attempts to walk free during one tick get a single Strength check. A failed attempt preserves the turn and explains what to try next.

A Riverwarden hauling a victim makes two moves. Keep them together through the short gap between those moves. Check that the first arrival actually happened, both bodies are still in play and the next space is still open. If a hazard interrupts the haul, keep the movement that already happened. When backing into water, the warden can now vacate its own square. A wall or another creature still blocks it.

A squeeze and drowning now report the HP actually lost. Hidden holders stay anonymous. Unseen victims cannot be identified by these messages.

## Play comparison

The original Sill save came from [the burning neighbor comparison](../CombatDouse20261216/README.md). In a private copy we supplied Jet Blast, Arc Bolt and an attacking canopy strangler beside the traveler. Wait let the creature attack with its ordinary chance to grab. The third wait ended at tick 2290 with the traveler at (37,9), the strangler at (38,9), and 11 of 40 HP remaining. The following branches use that same saved hold. They do not establish a natural strangler spawn in Sill.

### A stunned creature can no longer squeeze

Arc Bolt stunned the strangler in both versions. Previously the report said the creature could not act, then the traveler lost 4 HP to its grip. Now the report ends with “You are free of the grip.” The traveler still had 11 HP at tick 2300 and could move southwest after Continue. The bolt rolled different damage in the two runs. Only the effect of the confirmed stun is at issue here.

![Before, the stunned strangler still squeezed the traveler.](1-before.png)

![After, the traveler is free when the strangler loses its action.](2-stun.png)

### Give the holder room to move

Jet Blast forced the same creature from (38,9) to (39,9). It walked back to (38,9) before the player could act. The earlier version kept the grip and left 7 HP. Now the traveler kept 11 HP. The strangler was still next to the traveler and could threaten another grab.

To isolate contact from ordinary attacks, we also told the creature to wait. With room behind it, the blast left the creature at (39,9) and the traveler free at 11 HP. With a stone wall at (39,9), Jet Blast drenched it and left it holding on. Waiting without casting gave the same outcome. Each turn showed one 4 HP loss from constriction and left 7 HP. Canceling the aimed cast preserved the hold, 11 HP and tick 2290. The older “squeezes you” text in the saved history came from before the comparison.

![With a wall behind the strangler, Jet Blast drenches it and the traveler still loses 4 HP.](3-blocked.png)

### Escape on foot

Two attempts from the saved grip used the same open southwest destination. Losing the Strength contest left the traveler at (37,9), still at tick 2290 with 11 HP. Pressing the direction again gave no second roll or repeated warning, even after Continue. Winning the contest moved the traveler to (36,10) at tick 2300 with 11 HP. The strangler followed to (37,10) without recovering its grip.

West was a useful exception. Kesset Lowbank was standing there. Winning the contest freed the traveler, but Kesset still blocked the step. A loss still counted as that tick's attempt. Consider whether aiming into a visibly occupied space should test Strength at all. No change to that rule here.

### A Riverwarden can pull someone into water

For a separate check we supplied a Riverwarden, its initial grip and three water puddles at (39–41,9). Starting at tick 2260 we waited four times. The warden backed up twice, from (38,9) to (40,9), pulling the traveler from (37,9) to (39,9). Both were still connected. The traveler had 40 HP at tick 2290 and 36 at 2300. The report showed 4 drowning damage before a missed attack. This was a controlled haul. Finding the creature and getting grabbed in the wild were outside the comparison.

![The Riverwarden held the traveler in water. The report separates drowning damage from a missed bite.](4-water.png)

### What survived Continue

Eleven fresh launches loaded the saved outcomes. They covered the returning and stationary shoves, two loads of the stun, the blocked shove, cancellation, waiting, the haul, two failed escape directions and the successful southwest step. In each case the recorded grip, positions, HP, tick and visible actors matched. The pack and equipped items matched after saving again. The independent gameplay review confirmed the first ten comparisons. We added the stationary open shove to hold the creature's decisions constant across the wall comparison. The comparison reads actual state and equipment, despite a generic success message left over from the Calm check.

An isolated copy of the existing traveler loaded at tick 24337 with 11/43 HP, 705 drams, 32 pack entries, all seven equipped items and the same three effects on the short sword. All four original save files matched their starting hashes.

An initial uncontrolled blocked run lost the traveler and exposed a missing-cell error in the private observer. That run was excluded. The observer now tolerates an absent actor. A test-count check that grouped two fixtures by a shared name was replaced by an exact name comparison of all 118 selected cases.

The useful clue was the space behind the holder. If a blocked push or a creature walking back restored a grip without a fresh grab, the apparent choice would disappear. Check actual movement between turns as well as the final positions.

## Coverage and limits

Tests first showed 36 failures with 75 controls passing. Extending the checks to interrupted landings and lethal damage produced 39 failures with 75 passes. The comparison then uncovered the warden blocking its own retreat. The first correction also read the old coordinates from the wrong event field. We corrected that and isolated the death test from the extra HP earned on level-up. A separate review led to checks for blockers entering either vacated square.

In the final focused run, 1,223 tests passed and the optional reference-file generator stayed skipped. The cases include all three shipped holders, all five full action blockers, roots, a second holder, diagonal contact, both haul orders, interrupted landings, hidden participants, lethal damage, escape rolls and saved state. Only the named play branches above were played. The hidden, lethal, Old Riverwarden and full matrix of disable cases have native test coverage.

The new movement checks use the existing movement events and the previous body footprint. No save fields were added. The brief exception for moving as a pair exists only during that specific haul. Outside event-driven movement, the ordinary live check still catches missing or distant holders at turn start or before a movement attempt. Arbitrary direct relocation away and back without movement events was not tested.

Independent design and source review checked the cost of a failed attempt, the one-turn disable, visibility, returning contact and both arrival orders. Unity 6000.3.4f1 on Apple silicon. Evidence is in `~/coo-verification/runs/CombatGrip20261216`. No public app, full regression, frame-time measurement, Intel or Steam Deck run.
