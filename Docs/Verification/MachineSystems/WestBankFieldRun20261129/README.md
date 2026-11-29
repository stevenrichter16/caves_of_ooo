# A western allotment delivery across the Morrowfast edge

November 29, 2026, America/Chicago. Native GameBootstrap play in Unity
6000.3.4f1 on Apple silicon.

Nell Barrow takes one raw hearthbulb from the player at the western
allotment. She walks to the east edge carrying that unit. Once she is
ready, cross east one square south of her. She takes the parallel lane
and walks to Pell’s counter. Pell pays eight drams for the bulb once.
Hand delivery and Mira’s town service fill the same offer. Before it is
filled, the seller can ask the current carrier for the bulb back.

## Open and blocked crossings

1. The seed 65 playtest opened an older route-journal save with two
   earned raw bulbs and one seed. Ordinary travel back to the field
   found Nell at (62,10) beside the allotment notice. At tick 1450 she
   took one real bulb from the pack. The player kept the other bulb,
   the seed and 50 drams.
2. Nell reached (79,21) on her own turns. At tick 1760 the player stood
   beside her at (79,22). Fresh Continue restored the source state
   exactly, including the loaded actor and the eight reserved drams.
3. One ordinary eastward step put the player at (0,22) and Nell at
   (0,21) in Morrowfast. The crossing autosave resumed at tick 1760
   with both arrivals and the exact bulb in Nell’s pack. In live play
   her next turn had already taken her to (0,20).
4. The player walked to the counter and let Nell finish her route. At
   tick 2090 the counter held the exact bulb, Nell’s pack was empty
   and the purse held 58 drams. Fresh Continue preserved the receipt
   and the remaining produce and seed.
5. A separate branch started from the same source-ready save and
   supplied a solid wall at Nell’s exact town landing for the control.
   The player still entered Morrowfast. Nell remained at (79,21) with
   the same reserved bulb and took no turns while the field was
   inactive. The crossing autosave preserved that result and the
   purse stayed at 50.

## Verification and scope

Both new baseline cases failed because the field porter was absent.
The final Unity run passed 164 cases and skipped one explicit
save-contract generator. The tests cover the exact crossing, a wrong
direction, an occupied landing, registration and real save restoration.
Independent review checked source, raw play snapshots, archive hashes
and the four screenshots.

This is one escorted boundary and one funded delivery. Nell uses the
existing local pathfinder on both legs. Playing back a selected journal
walk, recurring shipments and the kitchen’s use of the received crop
need separate trials. The dispatch screenshot shows the inherited
`28/999` health label for a carrier who starts at full 28 HP. The
player retained 40 HP in this playtest. No standalone package was built.
The editor returned to Edit Mode and all 884 normal quick-save files and
87 unrelated tracked changes matched their starting hashes.

- [Nell’s dispatch offer](01-field-dispatch.png)
- [Arrival with the bulb](02-loaded-crossing.png)
- [Pell’s receipt and payment](03-packed-receipt.png)
- [Matched blocked landing](04-blocked-landing-control.png)
- [Native observations and save pins](observations.json)
