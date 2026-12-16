# Which wounds still matter?

At Gleaners a marlback scrabbler died and dropped its hatchet. The next line said it had just started bleeding. A traveler deciding whether to back away and wait for a wound to finish the fight needs to know who is still alive.

## Rule

Check the subject of a new condition report at the time the message would appear. Death must already have been handled for that subject. A low HP reading by itself is insufficient. Retain the original visibility rules, actual effect application, on-hit work, death events, equipment drops and other actors’ reactions. Silencing the entire exchange would have hidden a frightened witness. Stopping the final hit's effects could suppress a cloud or an effect on another actor.

## Private Mac play

- Starting from the previous saved approach at (40,16), take one step south. On the third replay, a 5 HP hit killed Perret Wethand. The dog looked shaken and Kesset continued fighting. No new bleeding line followed Perret’s death. A read-only comparison of effect instances on the original visible actors confirmed a fresh BleedingEffect on dead Perret and a fresh WitnessedEffect on the living dog. A quiet log alone would not prove this. Fresh Continue retained the exchange at tick 60. Walking back north reached tick 70.
- In a separate walk from the earlier approach, the same villager survived 7 damage with 13 HP. The log announced the wound and then 1 bleed damage. The villager kept fighting at 12/20. The outcomes varied naturally. The original victim was a scrabbler. These are examples of the same reporting rule, not a deterministic replay of the original hit.
- A separate 1 HP sari-snake took its final point of damage, died and awarded 21 XP. The traveler could move again. Saved XP was 405 before, 426 after and 426 after a fresh Continue and one wait. This checks the order and payment independently of the village encounter.

![The blow kills Perret. The dog reacts, and the surviving scrabbler is still in the fight.](1-outcome.png)
![Perret survives the hit with 13 HP and loses another point to bleeding.](2-living-wound.png)
![The last point of damage appears before the death and one award of 21 XP.](3-credit.png)

## Evidence and limits

The first compiled run had 46 failures in 140 cases. One expectation counted only one living shock cue, although shock also stuns. The corrected living case requires both reports. The other failures included the four fatal-hit cases and the new post-death condition checks. All 980 focused tests passed with no skips. The cases cover 38 announcing effects including coating and restraint, two repeated conditions, a breakable object, unrelated witnesses and the distinction between normal and observed messages. The deferred coating path shares the reporter but its delayed settlement was not replayed separately. No effect probabilities, time costs or save formats changed.

The private Mac build had four warnings and no errors. Source and gameplay received independent review. An isolated copy of the traveler’s save kept tick 24337, position, 11/43 HP, drams, 32 inventory records and the three existing temper effects through Continue and save. All four original file hashes matched. Local evidence is in `~/coo-verification/runs/CombatOnset20261216` under `baseline.xml`, `final.xml`, `exercise.log`, `extra.log`, the captured states and `onset-save-compatibility.json`. The earlier observation is in `../CombatSequence20261216/witness/exchange.txt`. Private play covers representative cases. No public rebuild, whole-suite or performance claim.

For the next check, verify the event itself as well as the message. Random outcomes can make missing feedback look correct when the event never happened.
