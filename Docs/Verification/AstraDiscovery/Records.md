# Checked adventure recordings

Every row is one closed game process. An in-progress session stays off this table until a full [offline audit](Protocol.md#rechecking-a-recording) passes. Earlier segments of the same life can overlap in places visited and images. Do not sum those columns. All four invitations used independent characters. Informed investigator games stay in [Checks](Checks.md).

| Life · segment | Game | Elapsed | Play estimate | Key requests | Multi-key requests | Taps | Advanced time | Zones | Views | Image pairs | Captures | Final save |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| A · 1 | [6f9349af2](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) | 04:40:10 | 02:11:22 | 2,455 | 2,004 | 10,015 | 4,011 | 29 | 2,492 | 9,391 | 10,032 | Matched |
| A · 2 | [6f9349af2](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) | 04:16:37 | 01:57:38 | 1,990 | 1,653 | 8,899 | 3,514 | 27 | 2,002 | 8,411 | 8,911 | Matched |
| A · 3 | [6f9349af2](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) | 02:21:03 | 00:59:30 | 1,016 | 842 | 4,695 | 1,975 | 21 | 1,020 | 4,432 | 4,700 | Matched |
| A · 4 | [6f9349af2](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) | 02:49:03 | 01:16:23 | 1,235 | 1,030 | 5,600 | 1,931 | 45 | 1,240 | 5,311 | 5,605 | Matched |
| A · 5 | [6f9349af2](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) | 02:48:52 | 01:18:09 | 1,380 | 1,138 | 6,373 | 2,342 | 18 | 1,390 | 6,046 | 6,383 | Matched |
| B · 1 | [6f9349af2](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) | 03:29:19 | 01:37:08 | 1,926 | 1,535 | 8,102 | 3,059 | 22 | 1,934 | 7,495 | 8,107 | Matched |
| C · 1 | [9bcd48563](https://github.com/stevenrichter16/caves_of_ooo/commit/9bcd48563b042677e6f7131478a821fce69890f8) | 04:32:10 | 02:02:35 | 2,409 | 1,985 | 10,501 | 4,245 | 32 | 2,440 | 9,919 | 10,519 | Matched |
| D · 1 | [6ccaff529](https://github.com/stevenrichter16/caves_of_ooo/commit/6ccaff529eeace03e6b56210526cff11b72a038a) | 04:25:37 | 01:59:24 | 2,460 | 1,992 | 9,907 | 3,300 | 28 | 2,477 | 9,152 | 9,923 | Matched |

Times are hours, minutes and seconds, truncated per segment. Elapsed includes the running game, service and pauses. The estimate includes only intervals up to 60 seconds from a returned view to the next unannotated input request. It can exclude real exploration and include latency. A multi-key request is one choice to issue several taps before receiving another view. Advanced time counts taps that made the game clock rise, irrespective of amount. Views count distinct published frame numbers. Image pairs count unique combinations of captured and rendered image hashes. Captures include intermediate views, non-input requests and shutdown. A match at shutdown does not establish a successful reload.

## A · First segment, 24 December

29 zones. Four breaks, 48 requests for a repeat view. At frame 10031 A saved in Sill. Shutdown matched the checkpoint. The client span was 16,758.935 seconds. The estimate was 7,882.903 seconds. Exclusions included 1,448.878 seconds with notes, 172.329 on a longer interval and 5,394.660 seconds of service.

A cold start of the same product followed verification. In segment two, the first returned game after Continue (frame 2) matched all 14 saved fields at tick 42000, (30,18). These include the game and character identifiers, build, seed, zone and position, clock, inventory, currency, HP, settings and save selection. This is a checkpoint comparison, not a complete equality test of every NPC or world property.

There was one unsuccessful attempt to open a previous view with the closed segment's client. No input was delivered. Old published views remain readable as images. Directly consulting an already issued image creates no new entry in the service count and may fall within the next timed interval.

## A · Second segment, 24–25 December

27 zones, two breaks and 17 repeat views. From 15,375.054 seconds of client activity, 7,058.454 counted toward the estimate. The short annotated intervals took 792.762 seconds and service took 4,686.323. No interval from an issued frame to an unannotated key request exceeded a minute. The first two segments together account for 18,914 taps and an estimated 4 hours, 9 minutes and 1 second of active exploration.

Saved at frame 8910 in the Drowned Ledger, after placing two conflicting accounts on opposite sides of a survey. Tick 85829 at (37,13). The save matched shutdown. A continued on the same game revision in a new process and all 14 recorded checkpoint fields matched again on the first returned game view (third segment frame 2).

## A · Third segment, 25 December

21 zones, one break and 13 repeat views. Of 8,440.861 seconds of client activity, 3,570.298 counted toward the estimate. Short annotated intervals took 440.735 seconds, long gaps 355.129 and service 2,382.137. Across three segments A used 23,609 taps in an estimated 5 hours, 8 minutes and 31 seconds of active exploration.

Saved at Quiet’s Door, frame 4699, tick 121920 at (28,6). The save matched shutdown. All 14 checkpoint fields matched on the first game view after Continue (fourth segment frame 2).

## A · Fourth segment, 25 December

45 zones, one break and 11 repeat views. From 10,122.299 seconds of client activity, 4,583.102 counted toward the estimate. Short intervals carrying notes took 470.233 seconds and service took 2,952.472. No interval to the next key request exceeded a minute. Across four segments A issued 29,209 taps in an estimated 6 hours, 24 minutes and 54 seconds.

Saved at the Felling Site, frame 5604, tick 142270 at (40,18). The save matched shutdown. Continue in the fifth process matched all 14 fields on the first game view at frame 2.

## A · Fifth segment, 25 December

18 zones, one break and 20 repeat views. From 10,107.865 seconds of client activity, 4,689.718 counted toward the estimate. Short intervals carrying notes took 479.944 seconds and service took 3,310.548. No interval to the next key request exceeded a minute. Through five segments of the same character, 35,582 taps advanced time on 13,773 occasions in an estimated 7 hours, 43 minutes and 4 seconds.

Saved at dawn in Brinna’s Haven, frame 6382, tick 168000. The save matched shutdown. The first game view of the sixth segment, frame 2, matched all 14 fields on Continue.

## B · 24 December

22 zones. Final save requested at 8106 and verified at clean shutdown. The session included 17 repeat views and three breaks including the final one. The measured interval between first and last client activity was 12,512.442 seconds. The play estimate was 5,828.387 seconds. Among the excluded intervals were 1,211.712 seconds on short requests accompanied by notes, 422.687 seconds on gaps above one minute and 4,232.644 seconds of service. The remaining time includes other requests and transitions. This is a finished shorter investigation with an intact character and open interests.

## C · 24–25 December

32 zones. Four breaks, 43 requests for another look at a previous view. C saved at 10518, tick 58660. The last checkpoint matched at shutdown. Of 16,278.780 seconds from first to last client activity, the estimate includes 7,355.300. Exclusions included 1,503.402 on short intervals with notes, 78.063 across a longer gap and 5,703.423 of service. This shorter investigation finished with the character at full health, a lost right arm and a new equipment set.

## D · 24–25 December

28 zones. Four breaks and 20 repeat views. Saved in Sill at 9922, tick 34784. The last checkpoint matched at shutdown. From 15,867.679 seconds of client activity the estimate includes 7,164.833. The exclusions include 1,961.952 on short intervals with notes, 155.407 on gaps over a minute and 5,257.239 of service. D stopped with a companion equipped for a proposed hunt. No observation of the weapon in the companion's hands in combat.
