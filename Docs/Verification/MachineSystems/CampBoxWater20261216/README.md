# Fill a carried vessel from the camp box

December 16, 2026 · Private Mac player · Sill field camp

The traveler is leaving camp with an empty flask. Water is in a second flask inside their own camp box. Can they take just the water, even with a full pack?

## What the player can do

Stand next to your installed camp box. Press **C** toward it and choose **fill**, or open the receiving vessel in your pack and choose the stored source. One turn transfers as much fresh water as will fit. Both vessels stay where they are. The box's Open screen still handles moving physical items.

The two entry points make sense at different moments. On arrival the box is the obvious thing to open. When packing to leave, the empty vessel is already in hand. A traveler carrying both can keep using the original transfer action. Drawing automatically from storage would take away control of tomorrow's supply.

Each choice identifies the vessels, the source box and the amount. The preview gives both resulting levels. A full transfer leaves an empty, reusable vessel. A partial fill leaves the unused water in that particular vessel. Identical choices have numbers. Player marks remain visible. After review, the message reports the chosen donor's remaining water. A different flask in that box may still be full.

## What changed in play

The matched starting point was the Sill field camp at (40,12), tick 4290. A lit hearth was to the east. The player had an earned 12/12 water flask. With a supplied empty flask, transferring all 12 between carried vessels took one turn. Putting the same donor in the west box removed the transfer from both menus. A full pack then blocked taking the flask out.

| Moment | Observed result |
| --- | --- |
| [Choose at the box](01-at-box.png) | With the private weight limit set to 20/20 lb, the action offered all 12 water alongside Cook. Back kept the stock and tick at 4290. Selecting again and confirming cost one turn. |
| [Choose from the pack](02-from-pack.png) | From the same saved camp at 20/150 lb, the empty flask offered the west box. Enter moved 12 water at tick 4300. |
| [Full draw after Continue](03-empty.png) | The original box still held the empty donor and both raw perch. The carried flask held 12/12. The weight warning concerns taking the physical flask out. |
| [Top up with the mouse](04-top-up.png) | With a controlled 10/12 receiver and full pack the same donor offered just two water. |
| [Top-up after Continue](05-remaining.png) | The original donor held 10/12 in the box. The carried vessel held 12/12. Both IDs and both holders matched. |

Both reloads used fresh processes. GameBootstrap processed the turn normally, including the nearby snakes. The full draw cost the traveler four HP from enemy attacks in that branch. The weight cap and partial starting fill were controlled. The box, perch and extra flask came from the private setup. The original 12 water was earned. No live save was used for play.

## Scope and evidence

The same carried vessel supplies the action in both menus. Existing water compatibility, visible box access and the inventory transaction apply. Only the direct contents of an accessible personal camp box are eligible. Locked, hidden, loaned, reserved, conflicting and out-of-reach supplies are excluded. Stale selections cannot switch sources. The actual transfer waits until events have had a chance to interrupt it. A failed settlement only returns water still present that fits back into the original vessel. No saved data format changed.

All 110 original new cases failed before implementation. Follow-up tests caught two competing writes and an ambiguous remaining-water message. Final focused result was **1,254 passed** in 47.56 seconds. One opt-in saved contract generator was skipped. All 115 new cases passed, including all 81 pairings of the four water carriers and five liquid vessels with water-compatible contents. A writing ink vial containing ink is ineligible. This action never mixes liquids. Non-water transfers, nested stores and physically stacked vessels are outside this check.

Independent design, source and gameplay review completed. Tests and the rebuilt private player used an isolated copy of main plus the listed changes, excluding unrelated One/All cooking edits. Apple M5, Unity 6000.3.4f1, private Mac build succeeded with four warnings and zero errors. The player logged a graphics buffer disposal warning on shutdown. Keyboard, mouse and gamepad inputs were virtual. Hardware gamepad, Intel, frame times, full regression and public rebuild remain untested here.

A separate traveler copy continued at tick 24337 with 11/43 HP, 32 inventory entries, equipped gear and the short sword's temper effects intact after saving. All four original file hashes matched. Private records in `~/coo-verification/runs/CampBoxWater20261216` include play-summary, water-play.py, kitchen.xml, the adversarial runs and live-traveler-save-compatibility.json. The previous paired controls are in `../CampChestCooking20261216/next-water.md`.
