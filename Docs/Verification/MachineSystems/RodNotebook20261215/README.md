# Reading the sounding rod in a cave

At (2,14) the rod pointed east. A step north, it pointed southeast. Could the traveler compare those reports without making another sound? **Read the survey log** used to return directly to the open pack. The messages appeared in the history underneath it.

Reading now opens the existing paged reader above the pack. The heading says when and where the traveler stood. Only the words saved at that time are shown. No new survey is taken. The history remains available too.

![Choose Read the survey log on the sounding rod in the pack.](1-offered.png)
![An earlier reading points east at (2,14). The others here point southeast.](2-first.png)
![The final three readings end where the traveler stood at (5,14).](3-p2.png)

## Matched play on shale

The earlier QuietWait checkpoint from [Sounding rod hearing](../SoundingRodHearing20261127/README.md) already had scenario rod 3457. From (20,11) in Overworld.10.11.5 at tick 340 the traveler walked west to (4,14) at tick 500. Seven C actions underfoot and one strike from the pack, with seven steps between readings, filled the log at tick 650. The last strike was at (5,14) at tick 640. A separate attempt on depth four was interrupted by a stormbinder. A supplied rod in a different, protected column was refused. Neither was used for the eight readings.

Before the change, selecting the eight readings left the inventory grid on screen. In a fresh private Mac player with the same saved rod, the first page showed five entries and the second showed three. Right and Left moved between pages. Returning to the first page reproduced its text. Escape restored the same selected rod, which could be opened immediately.

| Before and after reading | Traveler | Last strike | Last noise | Pale Stalker 18658 |
| --- | --- | --- | --- | --- |
| Tick 650 | (5,14), 40/40 HP | 640 | 640 | (28,18) |
| Fresh Continue and one step west, tick 660 | (4,14), 40/40 HP | 640 | 650 | (28,17) |

The step made noise. Rereading did not. An initial check incorrectly expected the step to be silent and stopped before reading. The corrected comparison took a fresh measurement after moving. Each read preserved those measurements and the eight saved entries. The second page still ended at (5,14) after the traveler moved.

## Verification boundaries

* The one shipped sounding rod was checked with an empty notebook, one entry, a full log, overflow, an invalid entry, a rolled-back action, old data and save round trips. Three new tests failed with 33 passing controls before the change. All 432 focused tests passed in 31.04 seconds afterward. Independent reviewers checked the design, code and play evidence.
* A separate copy of the traveler continued and saved at tick 24337 in Overworld.16.2.0 at (73,8), with 11/43 HP, 705 drams, the same 32 inventory entries and three tracked item effects. The four original file hashes matched. There is no save format change.
* The successful play check used an existing scenario item, ordinary movement and keyboard input. No natural acquisition, physical controller, crossing to a different zone with a full notebook or live ninth-entry test. Apple M5, Unity 6000.3.4f1, private Mac build with four warnings and a ComputeBuffer cleanup warning at shutdown. No public package, full regression, Intel run or performance measurement. Local evidence in `~/coo-verification/runs/RodNotebook20261215` includes `shale.log`, `depth.log`, `later.log`, `red.xml` and `verified.xml`.
