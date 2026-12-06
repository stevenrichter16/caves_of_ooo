# The trap Lark bought for armor money

Lark spent 35 of 51 drams at Orrit’s counter because the river was just west of the shop. The trial followed that purchase to Cinderhold, across the Sodden and back to a fishable pool. The trap’s description now names wild Stump fishing water while the buyer still has their money. A settlement explains why it refuses a trap. A wall-backed wild bank can explain why the player needs more room along that pool.

## The choices the change affected

| Situation | What the simulated traveler saw and chose | Evidence |
| --- | --- | --- |
| Searching after buying, installed DL-059 | Returning to their own T8160 save with no recap, Lark asked residents and read the chart. They went east to the Sodden, skimmed acid crust and filled a skin. At the Drowned Ledger docks the game again said nothing could be set down there. They saved with the unused trap. | [Journal](leaving-cinderhold-after-dark/PLAYER.txt) · [actual dock](leaving-cinderhold-after-dark/view-039.jpg) · [T9010 replay](leaving-cinderhold-after-dark/after-the-docks/) |
| Retrying that dock action, first candidate | “Now that I have a direction I want to go northwest to the Stump and look for fish rings.” Lark chose the route after one directed retry. The first ridge was dry. At the next cell they saw a blue ring and verified it by inspection. The first bank refused the trap. Already looking for “a broader shore with no wall at my back,” they were bitten, used Calm, returned to Morrowfast and drank a tonic. | [Journal](trying-from-the-docks/PLAYER.txt) · [first ring](trying-from-the-docks/view-008.jpg) · [inspection](trying-from-the-docks/view-010.jpg) · [unplaced trap after retreat](trying-from-the-docks/after-the-snake/) |
| Deciding before paying, first candidate | Kit was asked to consider fishing as an armor investment. The same trap would leave this shopper 7 drams. They kept all 42, scouted the Stump, retreated hurt and voluntarily accepted a 24-dram ore request. Kit had a different purse and a supplied purpose. They did not find a catch or earn the request reward in this outing. | [Journal](before-paying/PLAYER.txt) · [pre-purchase inspection](before-paying/view-008.jpg) · [request](before-paying/view-025.jpg) · [T8490 replay](before-paying/keeping-the-money/) |

## What the first catch actually bought

The builder used a separate T9320 copy of the first ring and knowledge of the bank, on signed source `87003c506`. Walking east along that same pool led to two legal placements. The trap went down on the bend. The traveler waited half a day on the world chart, descended, took one lake perch, and left the trap fishing. At Sella’s ordinary trade counter, the perch could be sold for **one dram** at 35% trade performance, or kept as food described as healing 2d4 HP. After the sale and a cold Continue, the player had 17 drams, Sella had the perch and the shop asked 15 to buy it back. That sale recovered one dram of the original 35. It leaves the longer-term return and the value of a catch elsewhere open. [Directed journal](where-the-ring-was/PLAYER.txt) · [working bank](where-the-ring-was/trap-on-the-bend.jpg) · [catch due](where-the-ring-was/when-the-catch-is-due.jpg) · [actual offer](where-the-ring-was/a-one-dram-perch.jpg) · [both inventories after Continue](where-the-ring-was/her-stock-after-continue.jpg) · [T10370 replay](where-the-ring-was/paid-for-the-perch/)

## What changed between builds

| Signed gameplay source | Change and check |
| --- | --- |
| `11d5bcffc56528198c6667735aed51dca49985ac` | Original purchase and town refusals. |
| `0d839a0c878631929438b5326e00a87f9db2d8f4` | The pack and the merchant’s item inspection share use instructions. Ineligible settlements and water give more specific reasons. Both routes above were played on this version after baseline. [258 focused checks](technical/release-0d839a0c8.xml.gz) |
| `87003c50679898d0a6fc58660bc32de197ba6909` | Shortened the dock refusal so the named basin fits at the ordinary window size. Checked at the same dock. This is the build on which the directed catch and sale occurred. [Earlier clipping](the-town-refusal/street-refusal.jpg) · [shorter readout](reading-the-refusal/complete-dock-readout.jpg) · [258 focused checks](technical/release-87003c506.xml.gz) |
| `2269da238bf13799bb25e94cbb2106aaa14a3776` | When every adjacent placement fails, the pack can identify a visible wall crowding an otherwise suitable bank beside visible fish activity. A legal direction takes priority. No new placement, hidden fish readout, stock, reward or save field. This changes the pack summary, not an aimed refusal. [271 focused native checks](technical/release-2269da238.xml.gz) |
