# Payment in goods for recurring merchant pickups

**Steven’s request · December 19, 2026 · Design proposal**

When a merchant sends a porter to collect resources for the shop, let the player choose goods from that merchant’s stock in place of money. Show the player which town tasks can change what that shop stocks, and tell them the outcome before they commit. For example, a player should be able to plan for timber walls, complete the work that gets them stocked, then receive those walls through an ordinary recurring pickup of the player’s resources.

**The player’s goal is the whole loop.** “I built the loading ramp so this merchant would carry timber walls. Now I leave goods in my box and get the walls I need to finish my camp.” A project that only changes a dialogue line, an item visible only in a shop list, or a porter who still credits cash cannot meet this goal.

[Player walkthrough](#player-walkthrough) · [What exists](#what-exists) · [How the pieces connect](#how-the-pieces-connect) · [Release test](#release-test)

## Player walkthrough

The following **proposed** example uses the caravan merchant at Gantry. The job, pickup service there and quantities are design choices. Existing routes, imports and sellers retain their current behavior.

1. **Plan backwards from a need.** The player is two panels short of a shelter. In the shelter materials list, **Find supplier** names a known merchant and town. At that shop **What could you stock?** lists *Timber wall panel • not stocked here yet*. Both views open the same explanation. Players can learn the opportunity without starting a build.
2. **See the consequence before doing the work.** The merchant offers *Repair the timber landing*. “Fix the loading ramp, and I can bring in two timber wall panels with each new consignment. I’ll take dried meat for the caravan. My porter can trade at your camp box.” Show the work, other outcomes of the decision, first expected restock, local pickup limits and a sample exchange. Let the player mark this goal. No goods or price are promised by marking it.
3. **Cause a specific supply change.** A verified repair enables that product at that shop. The journal changes to *Landing repaired • two panels due next consignment*. This is a deterministic stock line outside the random specials roll. Show the next due time, then the actual quantity on arrival. A different town remains unchanged. Someone who completed the work earlier gets the same availability.
4. **Make one agreement.** At the merchant choose **Daily pickup → My east camp box → Dried meat → Pay me with goods → Timber wall panel**. Choose the bundle and, optionally, **Stop after two panels**. The return destination defaults to the same box. Show the exact give/get quantities, limits, path, who pays the fare, first attempt and what happens on a shortage. A player can save an intention while waiting for stock. Only a valid quoted agreement can dispatch.
5. **Watch the exchange.** The shop sets aside two *actual* packed panels. Its available stock falls immediately. The porter carries them to the box, swaps them for the agreed food and walks back with the food. The player can be elsewhere in the active area. No second counter visit is needed. Looking in the box reveals two individual panels which can be picked up and placed normally.
6. **See the consequence at both ends.** The agreement reports *Delivered 2 timber wall panels • took 6 dried meat • order complete*. The shop receives the food when the porter gets back. An open-ended agreement tries again on a later eligible dawn. Selling the same food at the counter for money remains an independent choice.

### Example confirmation

> **Daily exchange with the Gantry caravan**<br>
> From your east camp box, give **6 dried meat** and receive **2 packed timber wall panels** in that box.<br>
> The merchant pays the porter. First attempt next dawn. Stop after 2 panels.<br>
> If either side is short or the box cannot hold the panels, leave my supplies alone.<br>
> **Confirm exchange** · **Change terms** · **Cancel**

Example prices only. At a seller value of 2 drams per food and a shop price of 6 per panel, 6 × 2 buys 2 × 6. With only five food or one panel, wait for the whole bundle. Offer a smaller **3 for 1** bundle as a deliberate alternative at setup. Show cash value for comparison even though no money changes hands between player and shop. Never silently switch to cash, substitute a different good, round up the debit or discard a balance.

## What exists

| Current code | Useful behavior today | Missing connection |
| --- | --- | --- |
| [MerchantPickupSchedule](../Assets/Scripts/Gameplay/Economy/MerchantPickupSchedule.cs) | Daily attempts, selected material, minimum sale price, placement serial, recorded walks, pause, stop and no missed-day burst | Store the requested goods, exact bundle, progress and fallback choice alongside the existing terms. |
| [MerchantPickupPart](../Assets/Scripts/Gameplay/Economy/MerchantPickupPart.cs) | A named buyer funds a trip, a real worker reserves cargo and walks to the box, then brings the cargo back. Receipt adds a cash payout for counter collection. | Dispatch with payment goods, exchange at the box, and receive cargo without issuing a second payout. Current kitchen and smith commissions do not make every merchant a buyer. |
| [MerchantStockService](../Assets/Scripts/Gameplay/Economy/MerchantStockService.cs) and [TraderRestockSystem](../Assets/Scripts/Gameplay/Economy/TraderRestockSystem.cs) | Town state can already change stock. Gantry’s manifest enables pale-salt. Cinderhold’s pump or seep work affects sounding rods. Provisioners can already restock distinct timber panels when space permits. | Show the task, stock and pickup eligibility together. Add a scoped timber supply at a merchant that lacks it. Do not lock ordinary provisioners’ existing panels behind the new task. |
| [BarterDeal](../Assets/Scripts/Gameplay/Economy/BarterDeal.cs), [TradeSystem](../Assets/Scripts/Gameplay/Economy/TradeSystem.cs) and [shelter orders](../Assets/Scripts/Presentation/UI/TradeUI.ShelterOrder.cs) | Pricing, sellability, grouping equivalent individual pieces and showing shortages for a plan | Feed the same eligible stock and valuations to the standing order. The porter cannot promise stock that normal trade would refuse. |
| [MerchantPickupTests](../Assets/Tests/EditMode/Gameplay/Economy/MerchantPickupTests.cs) and [TimberCampNeedTests](../Assets/Tests/EditMode/Gameplay/Economy/TimberCampNeedTests.cs) | Daily route, reservation, payout and limited-demand protections | Extend the tests through a real town task, two sides of the exchange and placement. Keep the rule against combining a pickup counter with an unconsumed finite-demand premium. |

## How the pieces connect

Use a single supply definition for the project preview, quest outcome, merchant catalogue and pickup menu. The stock service remains responsible for producing stock. Existing inventory and transaction code remains responsible for moving it. The schedule records instructions. A dispatched trip owns the accepted quote and the physical goods it is carrying.

### 1. Make town work legible

A **supply rule** identifies a stable town and merchant role, a verified settlement condition or repair state, an item and quality, quantity per normal consignment, shelf target, duration, and the task or alternative tasks that satisfy the condition. Index those rules by item for **Find supplier**. Show known leads only. Consult the live settlement in the relevant world. Never reveal unknown sites, generate a zone to answer a menu query or store a duplicate completion flag on the player.

For the first timber rule, use a lasting repair and a shelf target of two. One remaining panel means refill one. A full shop puts the line in *waiting for shelf space*. Reserve its intake budget at the next valid restock without evicting staples, existing imports, reserved goods or player property. Do not grant a second consignment from reopening the menu, repeating the job or reloading. The project unlocks a reliable source. It neither gifts panels nor promises an unlimited private supply. If another customer buys them, a pending pickup waits. For a temporary supply, display its expiry and pause future bookings after lapse. Honor goods already dispatched.

Gantry is a pilot candidate. Verify the actual caravan merchant, their existing finite-demand roles, legal camp placements, transport capacity and an available porter before committing content. If that counter carries an incompatible finite need, use a separate timber factor at the same landing with a dedicated buying profile. Show the correct named seller in every preview. The same seller must accept the player’s supply and hold the payout stock. Do not route unrelated merchants’ stock through the caravan.

### 2. Book the agreement

| Stored on | Proposed durable data |
| --- | --- |
| Schedule | Existing seller, buyer, box, coordinates, placement serial, schedule ID, input material, price floor, route and next attempt. Add settlement mode, requested stock key, quantity per bundle, exact input count, maximum purchase price, optional target, delivered count and revision. |
| Trip | Existing order ID, worker, source lot, quantity, fare and route. Add immutable agreement revision, output member IDs and quantities, quality and price fingerprints, separate fare hold, phase and unique exchange receipt. |
| Receipt | Order ID, seller, buyer, box, timestamp, exact quantities, actual output IDs, exchange result and shop receipt status. One receipt per order. No second inventory lives in the receipt. |

Use a stock key for future requests and actual IDs for this trip. Otherwise selling yesterday’s panel would permanently invalidate the schedule. Only offer ordinary, tradable, available goods in the merchant’s real inventory. Keep quality, condition, modifications, contents and ownership restrictions. A worn panel cannot replace a sound one. Exclude equipped, quest-bound, reserved, consigned, unsafe or unsupported goods. Initially support dry goods, ordinary stacks and individual packed construction parts. Add liquids, perishables and multiple payment lines only after their real transfer rules work.

At setup and dispatch, calculate the complete incoming lot’s sale value and the outgoing pieces’ current purchase total with the ordinary merchant pricing rules. Search legal bundle sizes within the buyer’s intake, source stack, carrying limits and stock. Offer exact-value bundles only in the first release. Compute full totals with checked wide arithmetic before narrowing. A rounded unit display is insufficient. If the chosen bundle ceases to balance or exceeds either agreed bound, pause and show a revised quote for approval. A shortage premium must actually be reserved and consumed once or stay out of this offer. Do not reuse a cash-only purse check for the goods mode. The merchant needs the real goods and the fare.

Validate the outbound and return legs separately, including worker weight, the shop’s eventual intake room, the box after simultaneous removal and insertion, placement, permissions, route hazards, recorded stops and the correct walkable floor. Sending panels cannot depend on weight that will only be freed later. The input material must be distinct from the output. Only material deliberately authorized for supply can be taken. Exclude delivered goods from automatic resale and reject self-funding loops.

### 3. Move the goods exactly once

| Phase | Physical custody and permitted transition |
| --- | --- |
| Waiting | No stock held. At a due check revalidate both inventories, prices and the route. A blocked order lists the precise shortage and next retry. Retain ordinary game-time checks and one dispatch per due cycle. |
| Dispatched | In one transaction claim the source lot and placement, reserve buyer intake, fund the fare and move the selected payment pieces from shop to porter. Remove or suspend their sale and rotating-stock entries. A reservation is never a second copy. Account for outstanding goods when calculating restock. |
| At the box | Revalidate worker adjacency, box identity, contents, endpoints, authorization and return path. In **one inventory transaction**, remove the agreed source quantity, insert the exact payment goods and give the source cargo to the worker. Support stack splits and rollback of claims, identity, counts and capacity. Commit one exchange receipt and update progress together. No settlement callbacks before commit. |
| Returning | The player owns the panels immediately at the box. The merchant now owns the food in transit and bears return-trip loss. Do not credit shop intake, kitchen, workshop or town consumption yet. A blocked worker holds the load. |
| Received | At the actual buyer transfer the same food, release intake, settle the fare once and close the trip. Goods mode never increments cash payout. Do not duplicate sales history or project progress. Existing cash arrears remain collectable. |

This chooses the box as the point of sale for goods. Cash agreements keep their existing payment on shop receipt. That distinction makes the return-trip risk explicit and keeps the player’s panels usable as soon as they are delivered.

- **Before exchange.** A missing, moved, full or replaced box, dead seller, changed goods or failed transfer leaves the player’s stock alone. Return the same payment pieces to the shop, or record their actual stranded or lost location. Never refund an item that is still on a porter or corpse. Release unneeded claims and follow the existing fare cancellation policy. A returned rotating special must still be accounted for exactly once.
- **After exchange.** Death, theft, cancellation or a missing buyer cannot reverse the player’s payment. Recover the inbound goods through ordinary custody rules. No automatic replacement, extra premium or second wage. A stop prevents new trips. Editing a schedule cannot rewrite an existing order or charge its result to a new target.
- **Time and saves.** Operate on loaded-area turns under the current porter rules. Keep cross-zone automation separate. Save each stable phase with its claims and counters. Missing settlement fields mean cash on older saves. Reconnect by IDs and verify placement and ownership on Continue. A mismatch suspends the agreement for recovery. Never infer success from an empty box or repeat a committed swap.

## Release test

1. Start with an unmodified game and a known town. From a shelter shortage, find the exact seller, qualifying task, stock amount and timing without debug knowledge. Check a second town and an ordinary provisioner as controls.
2. Compare two branches of the same save across a normal restock. Without the repair, the new timber line stays absent. With the repair, that seller receives the promised pieces. Verify the physical IDs, stock room and unchanged regular products. Reload before and after restock.
3. Use the counter to set a goods-only daily exchange. Put ordinary supplies in the actual camp box. Let the worker walk both ways. Follow every item through the shop, carrier and box. Take and place a delivered panel using the ordinary building controls. The player receives no cash, the porter is paid once and the merchant can use the delivered input only after receipt.
4. Run a second cycle with different physical panel IDs. Test a completed target, continuing agreement, skipped days, restock during transit and stopped schedule. Confirm the player can still collect an earlier cash sale and make a normal manual trade.
5. Force a competing purchase, stale quote, partial stack, missing panel, route obstruction, box replacement, full pack, failed insertion, disabled trader and porter death on either leg. Save and cold Continue in each stable phase. Assert conservation of item identities, quantities, reserved capacity and currency after every attempt.

**Implementation order.** First expose a real existing task-to-stock line and test the shared preview against actual restock. Then connect the proposed timber line to a compatible local buyer. Add goods quotes, reservation and the atomic box exchange. Finish recovery and old-save coverage before enabling recurring dispatch. Ship the whole playable example together. The design alone does not make the loop available in game.
