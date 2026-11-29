# Mira’s delivery to the west-bank produce counter

November 29, 2026, America/Chicago. Native GameBootstrap play in Unity
6000.3.4f1 on Apple silicon.

A traveler carrying a raw hearthbulb can ask Mira Reed to deliver one or
walk it to Pell’s Morrowfast counter. Pell offers eight drams for that one
bulb. Mira uses her own pack and ordinary movement. Both paths settle
the same offer. Before delivery, the traveler can take the bulb back
without a fee.

## What happened in play

- Continue opened the seed 65 route-journal save at tick 1010. It held
  two raw bulbs and one seed earned by working the western allotment.
  The ordinary interaction menu quoted a five-step walk and payment on
  delivery. By tick 1060 Mira carried one unit. The traveler kept the
  other bulb and seed, with 50 drams in the purse.
- The traveler stood on the receiving square. Mira walked to (19,14)
  and waited. At tick 1120 the counter showed that the approach was
  blocked and offered no competing sale. A fresh Continue preserved her
  position, the exact bulb in her pack and all eight reserved drams.
- The traveler stepped north, then waited. By tick 1160 the same bulb
  was in the counter and the purse held 58 drams. A second Continue
  preserved the filled order. At tick 1180 the counter still held one
  bulb and the purse still held 58 drams.
- A separate branch took the bulb back through Mira’s menu. At tick 1070
  the traveler held the exact unit again, along with the other bulb and
  seed. The purse still held 50 drams and the order still had eight.

## Verification and scope

The baseline had 18 passes and three expected failures because Mira was
absent. The final native regression run passed 151 cases with one
explicit save-contract generator skipped. The focused coverage includes
a live carrier outside Morrowfast, ordinary death dropping the exact
bulb, stale actions, custody through save and load, and a single payout.
Independent review checked the source, native snapshots, archive hashes,
and the three screens. The menu displays Mira’s inherited 999-point stat
cap as the HP denominator. She entered the test with her full 28 HP.

This is a town-only delivery with ordinary local pathfinding. The
recorded trail, an independent crossing by the carrier, and kitchen use
need separate trials. All 884 normal quick-save files and 87 unrelated
tracked changes matched their starting hashes. The Editor returned to
Edit Mode and released its private save root. No new standalone build
was made for this slice.

- [Send one hearthbulb](01-send-one-hearthbulb.png)
- [Mira waits at the blocked approach](02-blocked-counter.png)
- [Pell’s order is filled and the purse reads 58](03-paid-and-filled.png)
- [Native observations](observations.json)
