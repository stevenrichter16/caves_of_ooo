# A clay pickup behind a closed door

December 17, 2026. Private Mac GameBootstrap sessions with the existing Peat Works cutter, Ressa. She collects in person. The previous [workshop doorstep trial](../HousingPorch20261217/README.md) used supplied roles. This one uses no added buyer, artificial permit, altered land rights or changed carry limit.

## What the player can do

Put the loading square **one step inside** your own hinged timber door, facing the clear step outside. Use the pickup plan on your camp still. Leave one eligible measure in its box. Speak to Ressa next to the rig. When her ordinary route is blocked by that door, the sale itself asks to let her use it. Leave without choosing it to keep the room private. You can also use an outdoor stop, open the door yourself or cancel a booking before pickup.

![One sale names Ressa and shows the door, steps, two actions and price](offer.png)

The permission covers this order and this placement. It gives no authority to open another door or use unrelated stock. An open passage can admit others. A brace, lock, unsafe path or other obstruction still matters. If you pick up and replace the door, the old permission cannot open the replacement. A new loading square requires cancelling the door visit first.

## What changed in play

Would a player leave a workshop open just to sell its output? Someone carrying little gear could put the box outside. Someone returning to their own room might prefer to allow one pickup without making another trip to shut the door. The test would fail if we had to escort Ressa, if she helped herself to private supplies, or if cancellation trapped her. We kept the shorter ordinary interaction whenever she could already walk the route.

Continued a private copy of the older stocked clay run at tick 5150. This was the wild surface at Overworld.17.7.0. The driver supplied 15 panels, a door and two drawings. The box, clay, still, worker and 150 lb limit were already present. I took up the box and still, used the existing opening in the shed, set them back down on the south bank and replaced the pickup plan. I restarted from the saved load after trying a blocked path. The comparison starts from the undamaged approach.

The loading square was (57,13), the original box 17867 at (58,13), and still 17835 at (57,14). Eleven panels and door 17885 at (57,12) made a 4 by 4 room. Ressa 17836 started at (55,5). I shut the door in one branch and waited the same turn in the other. Both quotes started at tick 5620. Cancelled scouting runs and the separate walk alongside Ressa are excluded from the timed comparison.

| Same box and same landing | Out and back | What happened |
| --- | --- | --- |
| Door open | 12 steps each way | Standard sale. Returned at 5880. The door stayed open. |
| Door shut before the change | No offer | A clear route was required. |
| Door shut with explicit consent | 12 steps each way | Ressa opened it at 5730, picked up at 5760, closed it at 5790, returned at 5900. |
| Cancel before entry | No pickup | She returned to the rig. The original clay stayed in the box. All 16 drams remained in her budget. |

The two extra actions cost 20 ticks in the matched case. Both sales paid the same 16 drams. A light traveler still has good reason to use the yard. The workshop saves a trip to close up if you want to leave the door shut. It gives no price bonus.

![From the duckboards, Ressa crosses the threshold she just opened](enter.png)

## Interruptions and payment

I walked beside her in a separate branch. She took a slightly different path around me. At 5770 she stood on the inside square. From the same save I either waited or closed the door behind her as she loaded. Both saves at 5780 put clay 17868 in her pack. Fresh Continue with the door shut let her reopen it at 5790, cross normally, and close it again at 5820. At 5930 she reached the rig with payment still unclaimed. A loose item on the threshold prevents closure. She leaves it in place and continues home.

![After Continue, Ressa is outside the shut door with the clay](exit.png)

On the direct trip I took the money from Ressa. After Continue her menu said payment collected and offered no second payment. She handed over the purchased measure and her own 17888. After another Continue I used both on the broken rig. At 5920 a fresh Continue offered the working rig menu. Neither measure remained in the pack. I did not forge a new item there.

![Ressa offers both measures for the rig after the one payment](paid.png)

![The repaired rig offers work after Continue](rig.png)

## Checks and limits

The quote checks both legs without operating the door. The order records the physical placement rather than granting general door use. A separate exit step retains the old doorway after cancellation, expiry or cargo loss. Collection and payment use the existing transaction. The door must still be usable. Blocked or replaced doors can require help. Consent lasts for the pickup and the exit. A blocked return can require opening the door again.

Companion review caught an endless failed close over a dropped object, movement before the loaded weight check, a dependency on the seller being able to act after booking, and unseen door messages. A later check caught an obstacle warning leaking a hidden cell. Local advice now uses observable evidence. Checks also cover cancellation inside, expiry, a loaded resumption, unrelated goods, lost cargo, incorrect orientation, a changed placement, locks, braces and a door the player opened. The first six cases failed before implementation. The dropped item, weight and hidden obstacle cases also failed before their fixes.

All 61 tests in the two Peat Works recovery and route supply suites passed, including 21 new cases. The wider focused run passed 1,677 of 1,684. Seven failures remained on both passes. I reran the affected checks on unchanged 20465b4c7 in the verification clone. Four also failed in isolation. They check enemy pursuit around a barrier, two damaged gate repair menu entries, and missing district art for the rig and still case.

The three mire generation checks passed by themselves on 20465b4c7. On that same baseline I called the original check with and without the liquid definitions. Seeds 1, 64 and 1729 passed without the definitions and failed with them. TileStateSourcePart.EffectiveCoating returns water in the first case and bog-mire in the second. The old assertion demands literal water. The private diagnostic only changed the registry setup and ran in the isolated clone. These tests and their expected results were left alone. The overall regression remains open.

Private Apple silicon runs used ordinary keyboard actions and actual GameBootstrap turns. Controls supplied construction stock and recorded state. Checked 15 archived checkpoints for identity, location, custody, door state and money. The last runtime repeated the sale, receipt and closed-door Continue. A separate copy of the current traveler continued and resaved at tick 24337 with the same location, inventory, gear, health, money and tempered sword effects. The four original save hashes matched. See `~/coo-verification/runs/HousingPeat20261217` for the logs, custody.txt, raw saves and test results. No public package, full regression, Intel, away simulation or hardware controller claim.

A deeper room, multiple doors, general porter passage, meals for Ressa, beds, overnight benefits and commissioned work remain separate. I also put dried meat 2707 beside the clay. There was no food offer at the box or when booking. Across four additional saves the meat stayed in 17867 as the clay changed hands. After Continue I went back and opened the box. It held only the dried meat. Ressa was healthy. Next compare the same arrival with an injury and one expressly offered serving.
