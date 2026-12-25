# Checked adventure recordings

Every row is one closed game process. An in-progress session stays off this table until a full [offline audit](Protocol.md#rechecking-a-recording) passes. Earlier segments of the same life can overlap in places visited and images. Do not sum those columns. All four invitations used independent characters. Informed investigator games stay in [Checks](Checks.md).

| Life · segment | Game | Elapsed | Play estimate | Key requests | Multi-key requests | Taps | Advanced time | Zones | Views | Image pairs | Captures | Final save |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| A · 1 | [6f9349af2](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) | 04:40:10 | 02:11:22 | 2,455 | 2,004 | 10,015 | 4,011 | 29 | 2,492 | 9,391 | 10,032 | Matched |
| A · 2 | [6f9349af2](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) | 04:16:37 | 01:57:38 | 1,990 | 1,653 | 8,899 | 3,514 | 27 | 2,002 | 8,411 | 8,911 | Matched |
| A · 3 | [6f9349af2](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) | 02:21:03 | 00:59:30 | 1,016 | 842 | 4,695 | 1,975 | 21 | 1,020 | 4,432 | 4,700 | Matched |
| A · 4 | [6f9349af2](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) | 02:49:03 | 01:16:23 | 1,235 | 1,030 | 5,600 | 1,931 | 45 | 1,240 | 5,311 | 5,605 | Matched |
| A · 5 | [6f9349af2](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) | 02:48:52 | 01:18:09 | 1,380 | 1,138 | 6,373 | 2,342 | 18 | 1,390 | 6,046 | 6,383 | Matched |
| A · 6 | [6f9349af2](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) | 00:11:58 | 00:04:46 | 68 | 54 | 341 | 112 | 2 | 69 | 337 | 343 | Unmatched |
| A · 7 | [6f9349af2](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) | 01:43:32 | 00:47:04 | 782 | 640 | 3,654 | 1,393 | 23 | 786 | 3,456 | 3,658 | Matched |
| A · 8 | [6f9349af2](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) | 01:27:20 | 00:40:40 | 658 | 551 | 3,229 | 995 | 13 | 660 | 3,044 | 3,232 | Matched |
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

## A · Short sixth segment, 25 December

The 341 taps in this process passed the image and input audit. Two zones, one repeat view and no requested break. The recording had 692.999 seconds between the first request and the end, of which 286.059 counted toward the estimate. There were 41.617 seconds of short intervals carrying notes, 181.175 seconds of request processing and no gap of over a minute followed by a key request. The final idle gap is outside the estimate.

**Interrupted.** While a long Unity test batch ran in a separate project, free space fell below the recorder's 32 GiB reserve. I asked for an early checkpoint. There was no further input before the recorder stopped. The game exited cleanly from the pickup panel, with the world unchanged across shutdown at 169120. No final save matched. The last returned view was 342. The earlier save does not include this ending.

**At the crossing.** One Left took A from (0,8) in the old area at 169020 to (79,8) in the adjacent area at 169030 (328–329). The existing autosave had the arrival area at 169020. That combination appears on neither settled frame. The [controller](https://github.com/stevenrichter16/caves_of_ooo/blob/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8/Assets/Scripts/Presentation/Input/InputHandler.cs#L1272-L1278) calls [the arrival handler](https://github.com/stevenrichter16/caves_of_ooo/blob/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8/Assets/Scripts/Presentation/Input/InputHandler.cs#L1435-L1449) before charging the turn. Both backup files matched the fifth segment's snapshot byte for byte. The last two requests after arrival cost 13 inputs in all.

The six rows amount to 7 hours, 47 minutes and 50 seconds of estimated play. For a continuation, exclude the whole crossing request plus both later requests from that total. Up through frame 326 in this segment there were 325 taps and 270.608 estimated seconds, giving **7 hours, 47 minutes and 35 seconds** in the retained history. The player may remember the lost steps. There is no exact end-to-start match here.

**A separately verified rollback.** The West crossing autosave was still the ordinary Continue choice. During recovery I kept the sixth recording and its failed checkpoint unchanged. The original [save reader](https://github.com/stevenrichter16/caves_of_ooo/blob/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8/Assets/Scripts/Gameplay/Save/SaveSystem.cs#L915-L930) loaded an isolated copy. The reader matched 11 values for identity, location, time and character state plus all 52 inventory entries. The private validation record holds the actual save tree and its digest, the native check and a link to the interrupted segment. It records no play. No editing the game clock or replaying the lost inputs.

The seventh process ran the same product after the storage margin returned. A selected Continue and stopped for a check. Frame 2 was (79,8) in the new zone at 169020. These twelve fields matched the loaded copy. Settings and the last game matched the previous session. I then released A to play from this earlier point. This is evidence for one recovery with a known loss of time and position.

## A · Seventh segment, 25 December

23 zones, one break and six repeat views. Of 6,197.134 seconds of client activity, the estimate counted 2,824.552. Service took 1,893.447 seconds, short note intervals 310.546. The offline audit checked all 3,658 batches, including the first view and shutdown, against the launch, observer and input records. Including only the retained part of the sixth segment, A had **8 hours, 34 minutes and 39 seconds** of estimated play through this save (30,879.635 seconds and 39,561 key taps). Neither the three other lives nor any investigator checks count toward that time.

A saved with 54/54 HP in the Grovelands at (70,4) on frame 3657, tick 183905. The save matched shutdown. The eighth segment's Continue action returned to that square at that tick, with all 14 checks matching at frame 2.

## A · Eighth segment, 25 December

13 zones, one break and six repeat views. Of 5,214.977 seconds of client activity the estimate counted 2,440.654. Service took 1,619.926 and short note intervals 189.624. The audit covered all 3,232 captures. Through this segment the retained estimate reached **9 hours, 15 minutes and 20 seconds**, excluding the part of segment six lost at recovery.

A saved at (34,16) inside Seventh Supper on frame 3231 with 54/54 HP, no drams, tick 194122. The save matched shutdown. In the ninth process A chose Continue. Frame 2 returned to the same tile and tick with all 14 checks matching.

## B · 24 December

22 zones. Final save requested at 8106 and verified at clean shutdown. The session included 17 repeat views and three breaks including the final one. The measured interval between first and last client activity was 12,512.442 seconds. The play estimate was 5,828.387 seconds. Among the excluded intervals were 1,211.712 seconds on short requests accompanied by notes, 422.687 seconds on gaps above one minute and 4,232.644 seconds of service. The remaining time includes other requests and transitions. This is a finished shorter investigation with an intact character and open interests.

## C · 24–25 December

32 zones. Four breaks, 43 requests for another look at a previous view. C saved at 10518, tick 58660. The last checkpoint matched at shutdown. Of 16,278.780 seconds from first to last client activity, the estimate includes 7,355.300. Exclusions included 1,503.402 on short intervals with notes, 78.063 across a longer gap and 5,703.423 of service. This shorter investigation finished with the character at full health, a lost right arm and a new equipment set.

## D · 24–25 December

28 zones. Four breaks and 20 repeat views. Saved in Sill at 9922, tick 34784. The last checkpoint matched at shutdown. From 15,867.679 seconds of client activity the estimate includes 7,164.833. The exclusions include 1,961.952 on short intervals with notes, 155.407 on gaps over a minute and 5,257.239 of service. D stopped with a companion equipped for a proposed hunt. No observation of the weapon in the companion's hands in combat.

## Eighth segment · space for recording

On 25 December at 14:30 UTC, seven inactive staging projects shared identical local copies of 109 large Unity help illustrations using filesystem copy on write. Checked private allocation, ownership, modes, flags, extended attributes, modification times and exact bytes. A first temporary copy inherited its folder group. I restored the original group on the temporary before exchange and checked again. The 654 replacements shared 1,047,797,760 bytes. Manifest digest `f6b168961828e8994e4b2e1907700260141b4bea61bed89632100bbcb2dcd012`, exchange log `ee2b42542dfb84aa6c5fa51b8ca792849b5e219d9cc222307141630b04571c58`. No changes to package code, products, global caches, active projects, recordings, saves or the 32 GiB reserve.

## Ninth segment · space for recording

At 16:21 UTC on 25 December I let 468 identical PNG and JPEG copies of Unity example art share storage across seven of my inactive staging projects. Each of 78 groups passed byte, owner, group, mode, flags, attributes, modification time, allocation and idle checks. The filesystem now shares 1,278,369,792 bytes. Verified each replacement against the private manifest `66912a1f72f16e454b443b2c42fa7d25269af335755254ed987ffd169beea0e2` and log `04f051f0abbb2ebe5be66e8e2f056fb74536fe9a100c7916e80b2c7ffcfc955d`. Only the ignored sample folders in those project caches changed storage. Products, code, player and investigator records, project inputs and the 32 GiB reserve stayed in place.
