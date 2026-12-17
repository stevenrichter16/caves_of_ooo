# Can the porter leave my door shut?

Yes, if the shipment is outside. In this controlled trial I moved one stocked camp box three squares from inside the workshop to the left of the doorstep. The smith offered the same seven drams for three fire-moss. His porter walked a shorter route and never had to enter. The other box stayed indoors with my perch.

This tests the existing pickup behavior on the [actual two-box workshop](../HousingSketch20261217/README.md). **It does not add a merchant to this clearing.** A private GameBootstrap setup added a weaponsmith with 100 drams at (25,16), the Cinderhold workshop porter at (26,16), their local collection roles and three fire-moss. I placed that stack into the empty west box using the regular storage menu and saved at tick 5860. All three branches began there. The player walked out, went to the counter and asked for a one-time pickup. The carrier and cargo followed the game’s ordinary movement and transfer rules.

| Where I left the box | Door when booking | What happened |
| --- | --- | --- |
| Inside at (33,13) | Shut | Unavailable. “The porter needs a clear walk to the box.” No money committed. |
| Inside at (33,13) | Open | Quoted 10 steps out and 10 back. The buyer reserved 7 drams plus a 4-dram fare. |
| Outside at (33,16) | Shut | Quoted and walked 6 steps each way. The buyer reserved 7 drams plus a 3-dram fare. |

![The porter beside the outside box, west of the closed doorway](porch.png)

Outside, box 17671 stayed put. After six moves the porter reached (32,16) and took stack 17685 at tick 6100. Fresh Continue put the same three units in his custody. He returned to (26,16) by 6160. The smith received the stack at 6170, and the carrier received 3 drams. I collected the 7 drams, moving from 306 to 313. Continue kept 313 and the action was gone.

## What if I shut the door behind him?

I tried the inside box again. The first time the smith walked away before I got to the counter. I discarded that comparison and repeated from the same save. On the repeat the smith stayed at the same counter. The porter crossed the open threshold at 6100. He reached the inside loading square at (34,14) at 6110. I shut the door before he loaded. At 6160 he was still inside, empty-handed, and the buyer’s 11 drams were held.

From this checkpoint I tried the same three turns in two fresh runs. I stepped to the door, either waited or opened it, then stepped back to (34,17).

| Tick 6190 | Carrier at (34,14) | Fire-moss | Payment available |
| --- | --- | --- | --- |
| Stayed shut | Waiting | Three in the original box | 0 |
| Reopened | Loaded | Three on the porter | 0 |

![The porter leaves through the reopened door with the fire-moss](threshold.png)

In the second branch he crossed the threshold at 6200. He delivered at 6300 and received 4 drams. A fresh Continue kept the buyer’s stack and the unclaimed 7 drams. The same perch stayed inside box 17656 in every save checked. An open door offered usable access in this arrangement. There is no automatic right to open a closed door. This was a collection from one box. It does not prove an exclusive room permit, delivery while away, an overnight benefit or security against other visitors.

## What to try next

Before adding a permit, try the same distinction at Peat Works with Ressa. Check legitimate building ground, water and passage around the southern shelf, actual still range and the agreed loading square. Replan after moving any part. A personal pickup by Ressa can establish buyer access. It still leaves the separate carrier case open. Town counter pickups have their own loading sites. Keep them and public walking routes intact.

The controlled test used runtime 67262b779, Apple M5, keyboard movement, C and Continue. No new runtime code or public app. The initial porch and inside branches received an independent review. A further matched wait confirmed the difference at 6190. The saved item check covered 12 checkpoints in ~/coo-verification/runs/HousingPorch20261217 using ownership.py, order logs and menu records. Four protected save files matched. No performance or hardware generalization.
