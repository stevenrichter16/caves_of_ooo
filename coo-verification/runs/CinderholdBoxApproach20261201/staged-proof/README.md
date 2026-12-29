# A second loading approach in Cinderhold

A porter can try another reachable square around an authorized camp box
if the first square leaves no valid loaded walk. The one-off limit is
still 32 steps per leg. The daily quote checks its own longer loaded
allowance. Both legs are checked again before cargo and payment are
reserved. A public handoff uses its existing approach.

## Standalone Mac playtest

The seed 65 checkpoint came from the earlier ordinary placement of box
`33206` at Cinderhold's marked verge `(34,15)`. It already held two
units of the earlier harvested fire-moss. In the private comparison copy,
Brinna moved from `(55,7)` to `(8,21)` and the traveler was placed beside
her. This created the route-limit case on the existing terrain. The setup
kept the worker, box, cargo, purses and clock. All later movement,
waiting, pickup booking, payment and Continue used ordinary inputs.

| Checkpoint | Observed result |
| --- | --- |
| Baseline at 9390 | The old app refused the box. The surveyed first square `(35,14)` was 27 steps away and left 33 steps to the buyer. The next reachable square `(35,15)` was 28 steps away and left 32. |
| Quoted and booked by 9400 | Brinna offered five drams for the exact two-unit stack and paid the porter’s nine-dram fare. The new order held 14 drams and the moss stayed in the box. |
| Loaded and Continued at 9680 | Porter `33122` took the same moss from `(35,15)`. Fresh Continue preserved the stack, the installed empty box, the porter position and all 14 held drams. |
| Received by 10040 | Brinna had walked back to her workshop. The porter handed her the exact stack, received nine drams, and released five for the seller. The 32-step quote used Brinna’s position at booking. The actual loaded step count was outside this recording. |
| Collected and Continued at 10630 | The traveler walked to the workshop and took the five drams. Fresh Continue kept the 12-dram purse, closed payout and exact shop stock. |

## Verification

Three new expectations failed on the old runtime and both controls
passed. All 180 focused EditMode checks passed. The Morrowfast cases
cover an alternate approach when the seller stands in the northern lane,
a fully blocked bridge where the carrier cannot start a trip, and the
existing public loading-post service. The Cinderhold tests exercise both
limits, the exact load and buyer receipt, and waits after interruption.
The whole-game regression remains open.

The signed universal package uses runtime `2834e3201`. It built in 22.2
seconds with zero errors and four warnings. Both private runs used an
Apple M5 and verified all 866 normal save files, both preference files,
the starting archives and retained packages. Independent review checked
the route source and the recorded standalone play.

[Old refusal](01-old-counter.png) · [Alternate loading quote](02-new-offer.png) ·
[Payment ready](03-payout-ready.png) · [Paid after Continue](04-paid-continued.png) ·
[Exact route, custody and balance records](observations.json)
