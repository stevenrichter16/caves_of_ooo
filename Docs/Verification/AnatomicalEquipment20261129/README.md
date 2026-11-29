# Anatomical Equipment tab

The Equipment tab places actual slots around the body. The two hands
have their own cards. Feet, armor, back and accessories keep separate
slots, including extra parts when the character has them. The narrower
gear pane groups wearable or wieldable items into Weapons, Armor and
Equipment. The fit filter shows candidates for the selected body slot.
The comparison shows the candidate’s values and which pieces will come
off. An explicit action equips the item with the usual replacement
confirmation. Mouse hover selects a candidate inside Equipment.
The body map uses the space below its slots. Worn-item stats stay in the
gear pane, with Full details available from either pane.

## Native play

Unity 6000.3.4f1 opened the exact repaired Peat Works game at tick 5980.
The actual dagger `2703` was on left hand `7`, buckler `2704` was on
right hand `8`, and cloak `2705` was on back `9`. The private test added
one authored greatsword, leather armor and torch to show the gear choices.
The player selected the left hand and filtered the gear. The leather
armor stayed in the pack and left the filtered list.

A pointer moved onto the torch row with no button held. Equipment kept
focus and the torch comparison identified just the dagger. Hovering left
all worn items and the turn intact. Keyboard selection previewed the
greatsword and identified both the dagger and buckler. The player opened
the replacement confirmation, cancelled, and then confirmed a second
time. The exact greatsword `17880` occupied both hand slots. The original
dagger and buckler returned to the pack and the cloak stayed on the back.
Fresh Continue retained those exact owners.

[Equipment with spare gear](02-all-spare-gear.png) · [Hover stays on Equipment](03-pointer-keeps-equipment-and-previews-torch.png) · [Weapon comparison](04-two-handed-inline-comparison.png) · [Confirm both replacements](05-confirm-both-exact-replacements.png) · [Equipped greatsword](06-greatsword-equipped-on-both-hands.png)

## Focused checks

The focused run passed 459 cases. The icon catalogue check failed on
the same four missing entries on the preceding source and on this
change. The entries are CampGuard, CampPumpIntake, GleanersSaleBox and
GodRecipeBook. The passing tests cover real left and right hands,
duplicates, unusual anatomy, pointer focus on reopen, only equippable
gear, slot filtering and the existing equip and comparison commands.
Independent review checked the selected slots, exact owners and the
visible layout.

[Native observations](observations.json) · [Final Edit Mode report](native-tests.xml.gz) · [Preceding-source icon control](icon-control.xml.gz)
