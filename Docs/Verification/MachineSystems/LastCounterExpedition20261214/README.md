# Approaching the first abandoned counter

Darret now names the wares that clearing the abandoned post opens for purchase. The same terms are readable before accepting and while the job is underway. The ledger and 150-dram underwriting outcomes have separate [matched receipts](../LastCounterTerms20261214/README.md).

## A physical problem at the destination

The previous encounter reflected the traveler’s entry coordinates to decide where the quest foes were waiting. Entering from the atlas put the traveler in the middle. Its reflection was one tile away. At (40,12), two tagged foes were already adjacent. The brittle hound landed a five-damage hit before the first local input. In separate attempts the natural sky-sari killed the recovering traveler. Sidestepping its visible shadow avoided its stoop but left its ordinary melee attack available.

The first placement of a confrontation now favors a connected, open site with nine tiles of approach. Subsequent foes prefer the first foe’s position so the group stays together where space permits. An edge arrival still favors the opposite side. A cramped room uses its available legal squares. If other bodies temporarily enclose the traveler, valid ground beyond them still takes priority over counting a missing foe as slain. The rule runs once per encounter and gives no general protection from the region’s own wildlife.

A first candidate kept the foes apart from the traveler but put group members on three sides. The Mac run caught this at (31,13), (39,3) and (40,20). A regression reproduced the split. On the final candidate, the two lurkers were at (39,2) and (39,3). The hound had already approached to (39,4). The traveler still stood at (40,12), at 43/43 HP, and could choose how to approach. The naturally present sky-sari was still seven tiles away.

## What the expedition supplied

On the prepared branch, one poison-gas grenade reached the group while the traveler still had room to move. They fought with the spear, used Arc Bolt, spent healing supplies and rose from 6 HP during the fight to 37/45 by the time the third marked foe fell. The death of the hound and both lurkers left the clearing condition on the saved world. Returning to the post put physical panacea 95217 and warded cloak 95218 in Darret’s inventory before the report.

On the first return walk a sky-sari killed the traveler inside the Last Counter. The purchase branch resumed the earned return checkpoint with the eastern fight already complete. This time the player threw a sleep-gas grenade on the approach and reached Darret with 37 HP. Clearing the job changed his stock. The rest of the district still had its own wildlife.

At 42% trade performance, Darret offered his one panacea for 227 drams and his one warded cloak for 91. The traveler bought the cloak, dropping from 669 to 578 drams, and chose to replace the plain cloak on their back. The panacea remained for sale. Reporting afterward paid 60 drams, bringing the purse to 638. The merchant’s purse rose from 336 to 427 on the sale.

The equipment screen showed 7 armor and 9 dodge with the ordinary cloak. The warded cloak put those totals at 6 armor and 10 dodge. After a fresh Continue at tick 27867 the traveler still wore cloak 95218, carried the old cloak 2710, had 37/45 HP and 638 drams, and Darret still held panacea 95217. These readings establish the equipment tradeoff. The run did not test a subsequent attack against the new dodge value or consume the panacea.

## Setup and checks

A private branch of the existing traveler slept at the founding plume after their previously earned gift. That restored 33 HP, from 10 to 43. They climbed two levels, crossed the atlas, spoke to Darret and took the job. Another branch bought Darret’s ordinary healing tonic for 36 drams and equipped the spear already in the pack. No kill commands, gifts of money, health overrides or inserted consumables were used. A read-only save reader located actors and inspected their state. Actions used normal GameBootstrap keyboard controls on a private native Mac player.

The original expedition was resumed independently. Its already-placed quest foes kept their same three identities and locations. Fresh encounters use the new placement. The targeted final selection passed 240 of 240 Unity EditMode checks. Earlier red checks reproduced the missing stock cue, adjacent atlas spawn, disconnected spawn, false slain credit in an enclosed-entry case, and the split group.

A separate copy of the production traveler loaded and resaved with the final build at tick 24337, 11/43 HP, 705 drams, the same 32 inventory entries and the same storm-quenched sword with all three effects. All four normal save files matched their hashes before and after. The playtest was on Apple Silicon. Independent review checked the selector, the recorded play, both cash balances, item identities and the armor comparison. The focused checks do not cover the whole game. Private logs, save checkpoints and the final compatibility receipt are in `~/coo-verification/runs/LastCounterExpedition20261214`. Native test XML is in the sibling `SumpholdPeatFuel20261213` directory under `expedition-*`.

[Darret’s offer](darrets-offer.png) · [Buying the cloak](cloak-price.png) · [Plain cloak equipped](plain-cloak.png) · [Warded cloak after Continue](after-continue.png)
