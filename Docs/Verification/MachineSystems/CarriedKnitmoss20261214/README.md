# Use one knitmoss pad from carried storage

An injured traveler can expand a field satchel, select its knitmoss pad, and apply one without moving the stack into the loose pack. The same rule covers a carried camp box and a carried base chest. It uses the item’s instant healing and its ordinary drink or apply action. A pad costs a turn and produces no flask. Drinking the bottled healing tonic still returns its empty flask.

## What happened in play

A verification-only setup supplied one field satchel (78577) containing two pads (stack 78578) on a private copy of the traveler. The original wound, 11/43 HP, 705 drams, and the existing flask came from the normal save. The older native player could see the pads and take them out, label them, or go back. It offered no way to apply one in place. On the corrected Mac player the same save offered the action directly. All menu input, healing and subsequent saving used ordinary controls.

![Apply one pad directly from the open satchel](apply-one-pad.png)

On the final run the traveler healed from 11 to 15/43 HP at the same cell. The clock advanced from 24337 to 24347. The inventory stayed open with the remaining pad selected. Fresh Continue preserved the remaining pad in satchel 78577, the 705 drams and the original flask. The earlier run rolled five HP instead of four.

## Coverage

The two shipped tonic payloads that grant immediate HP on their own are HealingTonic and KnitmossPad. One supplies an explicit Healing effect label and the other specifies its healing roll only. Loose use already honored both. The carried-storage rule now does the same. Native inventory controls cover the satchel, packed box and chest, stack and final-unit use, cancellation, keeping the selection, and the empty-flask distinction. The storage use still checks the exact item and holder at commit. Other consumables with cures, prepared food, brewed effects, or a stat boost have their own use rules. Direct use from storage for those remains a separate question.

On the previous rule three actual knitmoss menu cases failed and three healing-tonic controls passed. In the broader native inventory run 333 of 334 passed. The same lamp-oil category expectation failed with the original healing rule restored (33 of 34 category controls passed). The audit queue separately records the category discrepancy. All 17 final targeted healing and refusal checks passed after the action label was clarified to say “one”. No full-suite claim.

The private run folder is `~/coo-verification/runs/WellmeetKeeper20261214`. A separate copy of the unaltered traveler continued at tick 24337 with all 32 pack entries and the original three sword effects. The controlled pads establish ordinary use and save behavior. They do not establish a gathering route.
