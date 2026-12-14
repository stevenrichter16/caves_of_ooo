# Dry fuel at Sumphold’s peat cutters

Dovrin’s East Cut job now opens a small, physical fuel stock. Each local cutter can offer two dried peat bricks after the traveler clears the cut, or one when the Concord takes its share. Dovrin says where the immediate supply comes from. The new peat needs time to dry in the fiction. The bricks on sale come from existing west-bank stock. The game does not simulate drying racks.

## What the traveler did

| Private native Mac start | Action | Observed result |
| --- | --- | --- |
| Earlier traveler who had already cleared the cut and claimed the reward | Continued beside Dovrin, opened Trade and declined the first offer | Two bricks on the first visit. At 42% trade performance the pair cost 9 drams, one cost 5. Canceling left 36 drams, both bricks and the same turn. |
| Same traveler at the same counter | Bought one brick, built an unlit campfire beside the traveler, then fed it the brick | Purse fell to 31. The one-pound brick added 10 fuel to the empty fire. The flame had zero turns left. |
| Fresh Continue after feeding | Examined the campfire and returned to Trade | Fuel stayed at 10/30, the brick was spent, and Dovrin still held the exact remaining brick and the 5 drams. |
| Separate private traveler at the start of the job, with 30 drams | Hired the Concord, immediately reopened the dialogue, then waited once beside Dovrin | The payment reduced the purse to zero at tick 9770. Reopening showed the payment checked off. At 9780 Dovrin offered one brick for 5. Continue preserved that same unsold brick. A separate reading of the report showed the west-bank trade hint. |

The earlier test build required leaving town and returning before the saved traveler could buy peat. This comparison used the ordinary conversation, trade, campfire and Continue controls in GameBootstrap. The paid branch had no money left for a purchase. The earlier East Cut proof covers the actual fight and reward. Manual play covered the first sale and reload. Interval and capacity behavior were checked in native tests. No whole-game performance or regression claim follows from this run.

[Buy one brick](buy-one.png) · [Examine the fire after Continue](campfire-after-continue.png) · [Reopen the paid offer](concord-already-paid.png) · [See the Concord share](concord-stock.png)

## Design and verification

A traveler can keep the money, carry a one-pound reserve, or use another combustible such as lamp oil or pitchpod resin. A free reward would skip the buying decision. Refilling on every conversation would make the shelf unlimited. The first local issue and ordinary arrivals use the same saved stock record. Discovery in dialogue is read-only. Opening from a distance cannot issue a first lot. Once any part of a lot has been issued, selling it cannot issue the rest again at the counter.

Independent design and source review identified both a broke, empty-handed cutter and a cutter with room for only one of two bricks. The latter reproduced an unlimited partial refill before the fix. The focused native suite finished with 310 passes, including both resolutions of the job, the duplicate-payment attempt, the capacity case, ordinary merchants, rendering and fuel. Independent review also checked the native purchases, payment, first shelf and Continue recordings.

A private copy of the current traveler loaded and saved at tick 24337 with 11/43 HP, 705 drams, the same 32 carried entries with matching identities and counts, and the same tempered short sword with all three effects. Four production save files matched their pre-test hashes. The private Mac build used an isolated profile. The public journal/workbench package is a separate build.

[Save and stock observations](outcomes.json) · [Original East Cut playthrough](../SumpholdEastCut20261213/README.md)
