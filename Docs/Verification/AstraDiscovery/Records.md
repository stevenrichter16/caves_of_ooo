# Checked adventure recordings

Every row is one closed game process. An in-progress session stays off this table until a full [offline audit](Protocol.md#rechecking-a-recording) passes. Earlier segments of the same life can overlap in places visited and images. Do not sum those columns. All four invitations used independent characters. Informed investigator games stay in [Checks](Checks.md).

| Life · segment | Game | Elapsed | Play estimate | Key requests | Multi-key requests | Taps | Advanced time | Zones | Views | Image pairs | Captures | Final save |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| B · 1 | [6f9349af2](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) | 03:29:19 | 01:37:08 | 1,926 | 1,535 | 8,102 | 3,059 | 22 | 1,934 | 7,495 | 8,107 | Matched |

Times are hours, minutes and seconds, truncated per segment. Elapsed includes the running game, service and pauses. The estimate includes only intervals up to 60 seconds from a returned view to the next unannotated input request. It can exclude real exploration and include latency. A multi-key request is one choice to issue several taps before receiving another view. Advanced time counts taps that made the game clock rise, irrespective of amount. Views count distinct published frame numbers. Image pairs count unique combinations of captured and rendered image hashes. Captures include intermediate views, non-input requests and shutdown. A match at shutdown does not establish a successful reload.

## B · 24 December

22 zones. Final save requested at 8106 and verified at clean shutdown. The session included 17 repeat views and three breaks including the final one. The measured interval between first and last client activity was 12,512.442 seconds. The play estimate was 5,828.387 seconds. Among the excluded intervals were 1,211.712 seconds on short requests accompanied by notes, 422.687 seconds on gaps above one minute and 4,232.644 seconds of service. The remaining time includes other requests and transitions. This is a finished shorter investigation with an intact character and open interests.
