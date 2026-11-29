# A saved walk guides Nell’s shipment

November 29, 2026, America/Chicago. Native GameBootstrap play in Unity
6000.3.4f1 on Apple silicon.

At the western allotment, Nell can take the ordinary route or follow a
compatible saved walk. Select **Send one hearthbulb with Nell via west bank**
to use the route from the journal. Pell offers eight drams on delivery.
The booking copies the route and keeps it even if the journal entry is
later deleted. Each marked stop must be visited in order.

## Native play

The older seed-65 save held the earned allotment bulbs and the named
44-point route. Both booking choices appeared together. At tick 1450
a normal interaction put one raw bulb in Nell’s pack. The traveler
kept the other bulb, the seed and 50 drams.

At tick 1580 Nell stood on the actual required field square (71,12)
with the reserved bulb. Crossing used the same two parallel lanes.
The autosave kept the actual shipment and the saved route’s progress
through Continue.

Mira occupied one recorded town square. At tick 2010 Nell was one
square north of Mira with two steps left to rejoin. Continue restored
that exact state. Nell reached the recorded route at (17,14) at tick
2030 with the same bulb. Pell’s counter received it at tick 2080
and paid eight drams once. A separate wall control at the crossing
kept the same unpaid bulb with Nell in the field through Continue.

## Verification and scope

The baseline kept both existing crossing controls and failed the nine
cases for the missing named-route feature. The final Unity run passed
174 cases and skipped one explicit save-contract generator. Controls
cover repeated required visits, a blocked required square, displaced
final arrival, incompatible recorded crossings, and removal of the
source journal entry after booking. The recorded gameplay and save
archives were independently reviewed.

This pass covers one escorted route. The rejoin can take up to four
ordinary steps and stays within the agreed approach and visits. The
traveler took 27 damage from a field mosshulk on approach. Nell’s
inherited menu label reads `28/999` with her normal 28 starting HP.
The test used an isolated copy of the old save and a separate, clearly
marked wall control. The Editor returned to Edit Mode, and 884 normal
quick-save files and 87 unrelated tracked changes matched. No standalone
package was built for this slice.

- [Select the saved walk](01-field-dispatch.png)
- [Field visit](02-required-stop.png)
- [Detour around Mira](03-detour-around-mira.png)
- [Pell’s receipt](04-paid-receipt.png)
- [Matched blocked crossing](05-blocked-landing-control.png)
- [Native observations and archive pins](observations.json)
