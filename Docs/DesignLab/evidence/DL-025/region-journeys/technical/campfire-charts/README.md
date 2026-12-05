# The same two campfires, before and after

These are designer checks. Each pair begins from the same saved character at the Cinderhold fire, with the same Unity Game view (1366 × 768). Continue, open the regional sheet with **Shift+,**, then press **Shift+V**. Both screens used for each comparison have the same world tick. The cursor was still at Cinderhold and the traveler had spent no movement turn.

| Returned-from place | Earlier world sheet, `0b07fb57a` | Revised world sheet, `0aff9d993` |
| --- | --- | --- |
| 84 · lakeshore southeast of town · save at 640 | [Whole screen](0b07fb57a/seed-84/world.png) | [Whole screen](0aff9d993/seed-84/world.png) · [Look over the lake](0aff9d993/seed-84/remembered-cell.png) · [Enlarged comparison](84-comparison.png) |
| 137 · field south of town · save at 610 | [Whole screen](0b07fb57a/seed-137/world.png) | [Whole screen](0aff9d993/seed-137/world.png) · [Look over the field](0aff9d993/seed-137/remembered-cell.png) · [Enlarged comparison](137-comparison.png) |

Each comparison enlarges a 50 × 31 interior from the world sheet fivefold, with nearest-neighbor scaling. Window coordinates begin at the top left. For 84 the sampled rectangle begins at [369,231] and 1,368 pixels changed. For 137 it begins at [318,231] and 1,330 pixels changed. The fixed marks survive. The ground behind them now shows a curve by the lake on 84 and rows beside a road on 137. The larger crops help a reviewer compare the pixels. Unfamiliar participants receive the original game-size frames.

An already cached surface contributes a drawing only where its cells carry explored ground. This is the area the character could see, including ground alongside their steps. The focused Unity case covers a surveyed farm, a cached but unseen lake, the edge of the Grovelands sheet, terrain after switching views, and cache size. The same broad gate returned 646 passes, the two baseline weaponsmith failures, and six allocation-counter inconclusives out of 654. [Native results](../unity-0aff9d993-clean.xml.gz)


For the separate wet-ground ink comparison, the campfire stop, camera, full world chart, signs and starting photograph were identical on the two cards. Only the permanent wetland’s source ink changed between `0aff9d993` and `7f05c6d5a`. Each simulated reader saw the full game frames in one of the two orders. [Earlier chart](0aff9d993/seed-84/world.png) · [Deeper ink](7f05c6d5a/seed-84/world.png) · [Reviewer enlargement of the same 50 × 31 rectangle](84-wet-ground-ink.png) · [Decisions recorded before the other card](../../INK-CHECK.txt).
