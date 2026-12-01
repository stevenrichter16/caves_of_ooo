# A clear walk to The Second Bowl

Sella's pickup menu now says which leg of the trip needs a clear walk
when the player's eligible box already holds the goods. A working
one-off or daily quote takes precedence. The message names the leg
while keeping unseen obstructions undisclosed.

## Boxed perch

The signed Mac build from `f2132f85c` was played on Apple M5. The old
and new apps used the same Morrowfast campaign. The traveler had
previously brought an earned Stump catch to town, and set down a
supplied camp box at `(26,17)`. The current trial added no items or
terrain. The earlier trip to Morrowfast used ordinary world-map travel.
Mira's service runs inside the town.

| Tick | Observation |
| --- | --- |
| 9050 | At `(48,20)` the old app offered 12 steps to the box and 29 loaded, with one dram for the perch and a seven-dram fare paid by Sella. |
| 9060 | One step to `(48,19)` blocked the loaded approach. The old menu gave generic stocking instructions. The new menu said, “The porter needs a clear walk from your box to the buyer.” Pressing Enter on the unavailable row kept the game at 9060, with perch `71588` in the same box and no funds held. |
| 9070–9080 | One step back restored the same offer. Booking reserved the exact perch and held eight drams from Sella, including the fare. |
| 9220 | Mira carried the same perch. Fresh Continue resumed the delivery with the same cargo and escrow. |
| 9550 | Sella had received the fish and cooked one roasted serving `71591`. Mira received seven drams. Collecting the single dram raised the traveler's wallet from 15 to 16. Fresh Continue kept the serving, the wallet and the completed sale. |

The native checks also closed the bridge to distinguish a blocked walk
to the box. The actual Mac replay reports the blocked loaded leg. It
uses a real player obstruction and resolves it with ordinary movement.

[Blocked approach](01-blocked-approach.png) · [Reopened offer](02-reopened-offer.png) ·
[Paid sale after Continue](03-paid-sale.png)

## Empty tonic flasks

The route suite also found an existing stock mismatch. Sella's manual
opening stock included two tonic flasks. The normal shop table omitted
them. The table now supplies two empty tonic flasks per opening or
eligible low-stock roll.

A separate copy had Sella's shelf emptied at tick 9050 to exercise the
existing refill. The traveler went up to the world map and returned
through ordinary inputs. Sella restocked at 9060. The trade menu showed
two empty tonic flasks at nine drams each. The traveler bought flask
`71593`, leaving `71594` in Sella's stock. Fresh Continue kept both
owners and the traveler's six remaining drams. The boxed fish and its
unbooked state stayed intact. Native checks also cover a fresh shop
and same-tick refill limits.

[Two flasks on the shop shelf](04-tonic-flasks.png)

## Checks and scope

Two route checks first failed on the missing loaded-leg message. The
existing stock mismatch also reproduced on the preceding source. Two
cases then failed with the explicit two-flask expectation. All 147
focused native checks passed after the changes. Both changes received
independent source and recorded-play review.

The signed package contains Apple silicon and Intel executables.
Actual play ran on Apple M5. The tested copies preserved the source
checkpoints, 866 normal save files, both preference files and retained
apps. The local archive at
`/Users/steven/coo-verification/runs/SecondBowlPickupReader20261201`
holds screenshots, exact checkpoints, build pins and test results.
