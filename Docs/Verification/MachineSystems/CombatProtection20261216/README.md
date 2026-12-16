# Which hand does the buckler protect?

A traveler in Gleaners’ dispatch yard opens Equipment beside a marlback scrabbler. F1 already explains where the buckler helps. The old header reported AV 1 in either hand and left the traveler to work out whether the next body hit would meet any armor.

Show the current armor next to each body part the game can hit. Leave dodge and the two hands’ attack roles visible. Use the lowest and highest values across all eligible locations in the header, sidebar and F2 status. Equal values collapse to one number. A position the player cannot currently equip still counts if it can be hit. Back and trinket slots on this traveler cannot be hit, so they have no AV label.

## What changed on screen

![Before the change the total read AV 1. The card showed where the buckler was worn.](1-before.png)

![The left hand now shows AV 1. The body and right hand show AV 0. Dodge is 8.](2-left.png)

![After Continue, the sidebar shows AV 0–1 and DV 8. The hit to the left hand left 37 HP.](3-left-hit.png)

![The same buckler on the right leaves the left hand at AV 0. Dodge is still 8.](4-right.png)

![The matching hit to the exposed left hand dealt 4, leaving 36 HP.](5-right-hit.png)

## Controlled comparison

The private GameBootstrap player used the yard from [the equipment check](../CombatGear20261216/README.md). We supplied one stock buckler, saved and used the same item in each branch. At tick 497 the traveler had 40 HP at (62,16) and a scrabbler at (63,16). We opened F1, then used Equipment and the manual placement menu in separate attempts. The right-hand torso comparison used a virtual controller for the final confirmation. Escape from the picker kept both hands free and spent no time.

We set the scrabbler’s random seed before waiting one turn. The normal enemy turn at 500 chose the location, accuracy, penetration and damage. We chose seed 364 to check a roll close enough for the armor to matter. In both runs the dagger rolled 18, adjusted to 17 against DV 8. The additional claw attempt in the covered branch missed. The unequipped traveler had DV 7. Either placement gave DV 8.

| Seed | Buckler | Location hit | Local AV | Penetrations | HP left at 507 |
| --- | --- | --- | ---: | ---: | ---: |
| 364 | Left | Left hand | 1 | 1 | 37 |
| 364 | Right | Left hand | 0 | 2 | 36 |
| 6 | Left or right | Left hand | 1 or 0 | 3 | 32 |
| 8 | Left or right | Body | 0 | 3 | 33 |
| 8 | Unequipped | Body | 0 | 3 | 33 |

The old and new players matched on the four hand comparisons and the left-equipped torso hit, including the combat log, hit rolls, penetration, time and remaining HP. A point of AV does not guarantee one less damage. The range is neither a probability nor a prediction about which part will be hit. This change does not give the player control of hit location.

## Verification and limits

- Five new checks initially failed with eleven passing controls. The final EditMode run passed 1,238 checks. The opt-in saved-part contract generator was skipped. We updated a previous expectation for leather armor to check both its unchanged fallback total of 3 and its displayed range of 0–3.
- Content checks exercised 22 armor definitions across 25 valid player placements, three outside normal hit locations. Tests also covered hidden locations, bodies without an eligible part, two-digit natural AV, Shatter Armor, removing gear, display fit and both hand roles. No save format or damage rule changed.
- Fresh processes continued both outcomes for seed 364, one torso hit, the unequipped control and the cancelled picker. The observed tick, HP, position, nearby actors, equipment, pack and swing roles matched. A separate copy of the current traveler continued and saved again at tick 24337 with 32 pack entries and seven worn items. The four original save and backup hashes matched.
- Independent design review asked for a matched hit and a torso control. Source review checked hidden slots and the common combat rule. Recorded play review checked the hand labels and logs. Keep comparisons tied to the part the game actually hit, even when damage happens to match.
- Private Apple silicon Mac player only. The prior public app remains unchanged. No full regression, Intel run, physical controller or performance benchmark. These labels describe ordinary location-based armor and make no promises about attacks that bypass it.
