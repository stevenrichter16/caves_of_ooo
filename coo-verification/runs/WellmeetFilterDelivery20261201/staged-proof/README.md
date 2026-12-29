# Find the sealed filter sand and bring it to Parrit

An accepted regional request now shows which cargo to bring and what it
pays. Supply jobs count usable carried units. Recovery jobs require the
original sealed parcel. A missing input shows a disabled row and the
reason. An eligible delivery says what enters the merchant's stock.
Sumphold's three-dram bonus remains conditional on the marked bank.

## Standalone Mac playtest

The seed 65 comparison used the retained arrival in Wellmeet. In a
private copy, the traveler moved from `(39,11)` to Parrit's frontage
at `(35,5)`. Four hostiles near that starting spot were removed after
a first approach met a sari-snake. Time, Parrit, the field parcel,
starting inventory and prices stayed as they were. Travel, pickup,
combat, finding Parrit again, delivery and Continue used normal inputs.

| Checkpoint | Observed result |
| --- | --- |
| Matched start at 1720 | The old game offered an enabled generic delivery, then gave the missing-parcel reason after selection. The new menu named the sealed filter-sand consignment, `(8,17)`, 12 drams and one fire clay. Selecting the disabled row kept one dram, the original loose sand, the same request note and the same tick. |
| Bank at 1760 to 2130 | The traveler entered `(8,17)` through the atlas and walked from `(40,12)` to `(4,3)`. Ordinary Take collected the only parcel at `(3,3)`. Sari encounters lowered health from 29 to 24. The parcel and separate loose sand were both in the pack. |
| Return and handover by 2650 | Parrit moved during the trip. The traveler followed him to a tent and used the eastern approach when the north wall blocked the way. Health fell to 14 during the town return. The handover named the exact cargo and two silver sand. The same parcel was spent, 12 drams and fire clay `16954` were paid, and Parrit's silver-sand stack `14577` grew from one to three. |
| Fresh Continue at 2650 | The 13-dram purse, one fire clay, separate loose sand `12315`, three shop sand and settled request all survived. The read-only Field Notes view displayed the actual completed receipt. |

## Verification

Three new menu cases failed on the old source while six controls passed.
The final 167 focused tests passed. They cover real and wrong cargo,
partial supplies, the conditional Sumphold bonus, stale actions,
transaction rollback and native rendering. Independent source and
recorded-play reviews verified the exact cargo, stock, clock and pay.
The whole-game regression remains open.

The signed universal Mac app uses runtime `d315aaf0d`. The Apple M5 build
succeeded in 25.1 seconds with zero errors and four warnings. Private
runs verified 866 normal save files, both preference files, starting
archives and retained apps. Two helper retries closed the private game
safely when a key was unavailable or a modal blocked saving.

[Old delivery row](01-old-delivery.png) · [Missing cargo](02-missing-parcel.png) ·
[Field pickup](03-field-parcel.png) · [Ready terms](04-ready-delivery.png) ·
[Settled receipt after Continue](05-settled-receipt.png) · [Exact records](observations.json)
