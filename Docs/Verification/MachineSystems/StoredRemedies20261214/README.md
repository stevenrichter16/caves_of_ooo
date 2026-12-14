# Treat gas poisoning from a carried satchel

A traveler who can reach a remedy inside their pack can apply or drink one dose there. Open the carried container, select the remedy, and choose its ordinary action. The highlighted action says what the item treats. A bottled antidote or panacea returns a flask. A dressing or plant pulp does not. The ordinary rules for spending a dose also apply when the traveler has no matching ailment.

## Matched trips

The saved traveler had grown one sumpsieve pad with water from the camp still. At Brine Camp a burning mire had released marsh gas. The traveler made it out of the cloud and onto the world map at (45, 11), tick 7160, with 11/42 HP, nine turns of gas poisoning and one turn of burning. We reused that earned injury and pad. Private setup supplied only an ordinary field satchel with two knitmoss pads. Packing the sumpsieve pad and opening the inventory used the normal controls.

On the previous Mac player, selecting the stored sumpsieve pad offered Take to pack, Label item and Back. Taking it out and using Apply did cure the poison. On the corrected player, both alternatives started from the same saved injury with that exact pad inside satchel 23321.

| Action | Result at tick 7170 |
| --- | --- |
| Take pad 23316 to the loose pack and apply it | 11/42 HP, gas poisoning cleared, pad spent, no flask |
| Apply pad 23316 directly inside the satchel | 11/42 HP, gas poisoning cleared, pad spent, no flask |

The menu stayed open. In both branches the last ordinary turn of burning ended and left the traveler charred. The two knitmoss pads (23322), the bag and the three drams stayed with the traveler. After a fresh Continue and resave, the gas was still gone, the charred condition remained, and the spent pad had not come back. The earlier matched Wait control at the same injury took two damage and kept the pad. [Original gas exposure and Wait comparison](../SumpsieveGasPad20261127/README.md)

![Earlier actions for the pad inside the satchel](before-options.png)
![Applying the pad directly from the bag with its cure explained](pad-offer.png)

## Category and limits

Native checks exercised all ten authored cures. Antidote and sumpsieve pad clear poison including lingering gas poisoning. Knotflax bandage, claspbean pulp and margincress ribbon stop bleeding. Burn salve and sootroot pulp extinguish burning and cool the patient. Absentmint leaf clears confusion. Brinebutton paste treats fungal infection. Panacea clears negative conditions and preserves beneficial effects. The game uses the same effect code for loose and stored medicine.

Twelve initial menu checks failed on the old rule. The final 464 focused checks passed, including working and mismatched remedies, retained stacks, exact one-time payment, two bottled returns, topicals, protected storage, mixed or invalid payloads and changes before the action commits. Changing a cure, replacing its Part or changing a returned bottle cancels the stored transaction before treatment. Mixed brews and prepared food retain their other actions. The private native playtest used the sumpsieve pad. The other remedies were exercised in native tests.

A separate copy of the current traveler continued and resaved at tick 24337 with 11/43 HP, 705 drams, the same 32 carried entries and Electrified, Poison and Wet on sword 2075. The four original files matched their starting hashes. This change adds no persistent fields.
