# Before spending a dose

The traveler is bleeding, with two sari-snakes in reach. Can they tell what drinking now will change before the next bite? The earlier Drink row said nothing about healing. Examine gave the roll and an empty flask explanation. In the earlier comparison, one dose took the traveler from 18/44 to 30/44 after the other actions. Bleeding persisted. In a matched Wait branch the traveler reached 17/44. A later save against bleeding can end it independently of the tonic.

**Decision.** Use the existing action hint. Keep one button to drink or apply. Show the immediate range the selected dose can restore, capped against the actual HP stat. Copy the stat and apply each endpoint with the same operation used by payment. No random roll, extra action or change to the heal. Suppress unsupported rolls. Give explicit cures priority and flag additional effects on mixed brews. An inaccurate cap or a hint suggesting the final HP after enemy actions would make this presentation misleading.

## Played comparisons

- In Morrowfast, 18/44 HP caps 4d6+4 at 26. Drink showed 8–26 HP and the bleeding limit. Cancel preserved the exact stack and time. Drinking one of two at 3610 restored 18 HP. A separate recovery roll could end bleeding. The snake dealt seven, leaving 29/44 at 3620. Rejoinder accounted for the other snake’s death. An empty flask returned and the pack kept the remaining tonic selected. Continue retained the result. This log sequence exposed a follow-up issue. The plain “You stop bleeding” line alone cannot explain the cause.
- A separate private copy with a supplied satchel and two knitmoss pads at 11/43 showed 2–8 HP. Applying one gave four, spent one turn and kept one pad in the bag. Fresh Continue kept 15/43 and the same pad and flask counts.
- Outside the Brine Camp gas cloud the same traveler started both choices at 11/42 on 7160 with nine gas-poison turns, one burning turn, a grown sumpsieve pad and two supplied knitmoss pads. Knitmoss restored seven immediately, ending on 16/42 with eight gas-poison turns. Sumpsieve cleared gas poison and ended on 11/42. Both reached 7170 with Charred, so neither treatment earned credit for extinguishing the fire. Fresh Continue retained the two distinct results and the exact remaining supplies in each satchel.

Independent source and recording reviews checked the clarity and the chance of attributing a later recovery to the item. The second gas Continue finished after the initial recording review and was checked against the same inventory and effect assertions. Four original save hashes matched after play.

![The wounded traveler can gain 8 to 26 HP immediately](1-preview.png)
![The tonic restored 18 HP before the snake dealt seven](2-aftermath.png)
![Knitmoss shows the immediate HP range in a field satchel](3-choice.png)
![Sumpsieve names lingering gas poisoning in the same satchel](4-choice.png)

## Scope

Eight expected missing-hint failures and twenty controls on the baseline. Final reviewed suite of 387 EditMode cases included eleven preview cases, twelve stored cures, both shipped plain healing doses, a mixed brew, remaining health and modifier boundaries, canceled use, stored payment, and the prior pour cursor. No change to prepared food, allied treatment, throw outcomes or storage permissions. The native tests include situations beyond those reached in play.

A fresh private Continue used a copy of the protected traveler. The comparison included tick, location, health, currency, carried identities, counts and tracked equipment effects. Personal save files were never the active play slot. No performance benchmark, whole-suite or retail build claim. Local evidence is under ~/coo-verification/runs/CombatRecovery20261216 with the earlier matched movement and drinking checks in CombatTarget20261215 and PourCursor20261215.
