# What did I earn for defending a guest?

December 16, 2026 · South of the First Tent · Private Mac player

A guest pays 40 drams when the pursuit has ended and the other conditions hold. Tent-Right normally grants five standing. At the upper limit the old log promised an improvement even though the host stayed at 200. The same problem affected loss messages at the lower limit.

![Before the fix, a host already at maximum standing was told Tent-Right improved](01-before.png)

## What changed

The log gives the actual points gained or lost. If a faction is already at the limit, that line stays quiet. Crossing a threshold gets one separate line naming the new attitude. The gift still arrives even when none of the factions can change further. The internal record keeps both the intended reward and the actual credit.

![With only one point of room in either direction, each faction moved by one](02-partial.png)

![At the threshold the host reached Loved, the Villagers became Liked and the raiders became Hated](03-tier.png)

![All three factions were already at their limits. The guest still paid once](04-gift.png)

## How it was checked

The original controlled [defense](../CombatGuest20261216/README.md) and this replay used the same saved claim at tick 3990. The host’s initial standing had been supplied. We kept one pursuer, moved them near the guest, and removed other threats for the comparison. The player stepped west, responded through normal movement and waited when appropriate. Starting standings were supplied for the last three comparisons. The game resolved the combat, response and gift. The host’s injuries and time to win varied.

| Branch | Tent-Right | Raiders | Villagers | Payment |
| --- | --- | --- | --- | --- |
| Original host | 200 to 200 | −100 to −110 | 60 to 65 | 40 |
| Last point available | 199 to 200 | −199 to −200 | 199 to 200 | 40 |
| Tier changes | 149 to 154 | −149 to −159 | 49 to 54 | 40 |
| At all limits | 200 to 200 | −200 to −200 | 200 to 200 | 40 |

In a separate attempt the pursuer fled alive with 1 HP. At tick 4110 the guest was still unpaid and all three standings were unchanged. That attempt was retained. A separate attempt earned the one-point result.

All four completed outcomes and the revised tier wording were checked after fresh Continue and one more wait. The host kept the payment once and each final standing matched. A separate traveler copy continued and resaved at tick 24337 with 11/43 HP, all 32 inventory entries, gear and temper effects. Four original save hashes matched.

The first focused run had 12 failures. The tier wording had four further failing checks and now includes returns to Neutral. Final focused run had 351 passes and one skipped contract generator. Partial results, signed extremes, silent updates and receipts were checked in native tests. Independent design, source and play review identified the distinction between a completed rescue and the room left for standing. Unity 6000.3.4f1 on Apple M5. No claim of naturally reaching the limits, full regression or a new public app. Evidence is under ~/coo-verification/runs/CombatStanding20261216.
