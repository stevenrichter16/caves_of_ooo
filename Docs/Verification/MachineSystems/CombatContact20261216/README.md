# Where did the blow land?

At Gleaners’ dispatch yard two attacks landed “in the handwear.” The scrabbler had a dagger and no gloves. Would a player looking at this line reasonably infer that it had armor? Could we keep the location useful without inspecting its gear?

## Decision

Keep the actual rolled body part for armor and reactions. In the hit message, describe the hands covered by the shared slot. Say “hand” when one remains and omit the location if none remain. A particular hand keeps its side. A foot with one side and one fore, middle or hind position is singular. Preserve authored names, ambiguous positions and concealed targets. The change covers ordinary damage, absorption and blocks at the same reporting point.

Removing these locations entirely would lose feedback about the body. Looking up a glove would disclose more than a hit should. The test for the wording is whether a traveler can read it without deducing clothing or a missing limb. A change in first impact, armor resolution or an unrelated location would refute the design.

## Before and after in a private Mac player

| Starting situation | Input | Recorded first result in both runs |
| --- | --- | --- |
| Yard at 62,16, automatic equipment branch | East on keypad | Marlback scrabbler 9 to 8 HP, time 497 to 507 |
| Same place, cancelled selection branch | East on virtual controller | Scrabbler 9 to 8 HP, 497 to 507 |
| Same place, manual selection branch | East on keypad | Scrabbler 9 to 1 HP on the left hand, 497 to 507 |
| Marsh at 66,15 | East on keypad | Helmwood frog 12 to 11 HP, 24407 to 24417 |

![Before, the scrabbler is hit in the handwear.](1-result.png)
![The same first hit lands on the hands and leaves 8 HP.](2-result.png)
![Before, a single foot is called fore-right feet.](3-result.png)
![The frog takes 1 damage on the fore-right foot.](4-result.png)
![A hit on the left hand still names the side and deals 8.](5-result.png)

The original yard encounters were ordinary attacks. For the paired comparisons the private driver held the first attack roll fixed, with seed 4 for hands and foot and 6 for the left hand. The game resolved each real input. Enemy replies rolled separately and differed. In the marsh the driver moved the original reedfrog and placed an authored helmwood frog on the east tile. This checks the new message on a frog body under controlled conditions. The encounter does not establish ordinary spawn frequency.

Four fresh Continue sessions kept the positions, time, HP, gear, carried items and checked effects of their respective saves. Electrified and Stunned remained on the helmwood frog. An independent copy of the traveler continued at 24337 with 11/43 HP, 32 pack entries and three effects on item 2075. Four original save hashes matched.

## Coverage and limits

The first test probe itself caused a follow-up defeat. After isolating its observation, 12 of 35 cases failed on the old code. The focused run passed 612 of 612. Cases included hidden targets, blocked hits, absorption, equipment, missing hands, ambiguous and named parts, 37 targetable locations in six body factories and 137 authored bodies with 122 shared slots and 44 individual feet. These are test counts. Four representative branches were played. Independent source and recorded-play review found no blocker.

Some older frogs inherit a humanoid body. The reedfrog can still report a fist. This requires separate review of authored body choices, existing saves, attack behavior and item custody. Changing words alone would misrepresent that body. The lesson for pursuit is to check which facts the observer can know before displaying an internal name.

Local evidence lives in ~/coo-verification/runs/CombatContact20261216, including repeat.xml, green.xml, old.log, final-play.log, reload.log and per-branch comparisons. Apple M5, private Apple silicon player. No full regression, Intel run, new public package or performance benchmark.
