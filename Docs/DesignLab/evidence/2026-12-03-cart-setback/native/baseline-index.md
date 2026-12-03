# The seed-65 cart before the wheel experiment

These five Unity Editor replays used the original seed-65 traveler and ordinary keyboard actions. Cold branches continued at tick 2470 with 27 HP, a 12-HP cart, the original dagger, the lit torch and bought raw meat. Recovery branches continued at tick 2490 with 15 HP, poison, 17 drams, two dried meat and the charred, doused cart. The original strongbox remained locked. Each run directory contains its complete native report, every named screenshot and each saved checkpoint pair. Its manifest records checksums for the original report and saved files. [Source saves](../starting-save-manifest.json)

| Run | Observed outcome |
| --- | --- |
| [Interrupted cut-first trial](first-interruption/manifest.json) | Cutting yielded the saved offcut at tick 2480. Lighting and cooking then left both the offcut and one cooked meat in the pack at tick 2500, with 3 HP. The traveler died while dousing and the recorder raised a null-reference error. |
| [Matched cut and burn](cut-and-burn/manifest.json) | Cut first banked the offcut at 19 HP, then the traveler died during the cooking action. Burn first made the original harness unavailable, cooked the meal at 9 HP and ended in death during dousing. The 6/6 report includes both casualties. |
| [Sill leather purchase](leather-shop/manifest.json) | The wounded traveler paid 10 of 17 drams for one of the smith's two offcuts and saved it in Sill at tick 2840 with 10 HP. The ready binding recipe appeared. The recorder missed its receipt-bearing command and made no binding. |
| [Buying and cutting a binding](leather-craft/manifest.json) | The traveler returned to the smith, paid 10 for one offcut, selected the knife’s binding recipe in the inventory and saved the resulting binding. At tick 2850 they had 9 HP and seven drams. The original cart remained burned. |
| [Food and retreat](food-and-retreat/manifest.json) | Unlocking without an iron key left the box shut at tick 2490 with its original contents. Retreat first reached Sill at 10 HP with both meals. Eating there ended at 24 HP with poison cleared. Eating both under attack brought the traveler from 15 to 11 to 12 HP before retreat. That traveler reached Sill at 5 HP with one poison turn remaining. Both policies finished tick 2550 with 17 drams and zero dried meat. |

The independent managed replay exercises the binding recipe and physically walks the north border. Its movement comparison holds hostile turns still. The field reports above provide the live health and poison outcomes. [Managed controls](../managed/cart-fallback.md)
