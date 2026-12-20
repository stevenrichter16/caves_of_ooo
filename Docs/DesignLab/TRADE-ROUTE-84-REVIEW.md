# Quality review of the 84-iteration trade roadmap

**19 December 2026 · Read-only assessment of the working tree at HEAD `94154d009`, including local changes**

**Historical review.** The [current roadmap](TRADE-ROUTE-ROADMAP.md), [component rules](TRADE-ROUTE-COMPOSITION.md), [detailed exits](TRADE-ROUTE-IMPLEMENTATION.md#delivery-sequence) and [handoff](TRADE-ROUTE-HANDOFF.md) now incorporate these recommendations as proposed behavior and tests. Findings describe the preceding draft. Design links point to the corresponding revised sections. No result below certifies implementation.

**Keep the 84 IDs and the three tracks.** The isolated generation diagnostic is a sensible first task when implementation is authorized. Resolve the booking, custody and time rules below before their first paying or moving callers. Keep the first playable circuit at 22, recovery at 28 and the six-service decision at 34. Freight and patrols still earn separate release decisions. No iteration earns a pass from this review.

The strongest design choice is that a road can serve an empty traveler, a fitted container can serve a builder, and a watch can protect strangers. The biggest remaining risks appear when two of those uses meet. A canceled order could free an occupied worker. A failed deposit could restore the same item that just spilled. A player taking a relief shift could earn pay while asleep.

[Roadmap](TRADE-ROUTE-ROADMAP.md) · [Detailed exits](TRADE-ROUTE-IMPLEMENTATION.md#delivery-sequence) · [Design](TRADE-ROUTE-DESIGN.md) · [Owners](TRADE-ROUTE-COMPOSITION.md#one-owner-for-each-fact) · [Equipment](TRADE-ROUTE-CARGO.md) · [Wardens](TRADE-ROUTE-WARDENS.md) · [Handoff](TRADE-ROUTE-HANDOFF.md) · [Earlier review](TRADE-ROUTE-REVIEW.md)

## Where to apply the recommendations

| Decision | Changes required before accepting it |
|---|---|
| Assign 01 | [Package the inputs and strengthen the diagnostic](#corrections-to-the-trade-milestones). Keep the code investigation isolated. |
| Accept 08, 13–16 and 18–19 | [Resolve shared claims, custody, time and disclosure](#high-priority-before-shared-behavior-goes-live) as each rule first appears. |
| Accept 22, 28 and 34 | Prove both commodities recur, detours reflect local evidence, and scarce cash or a missing exchange cannot silently disable service. |
| Accept C15 or W15 | [Test each track independently and qualify physical overlap](#movable-cargo-and-road-wardens) before both can operate together. |
| Accept 41–52 | [Preserve individual agency and bound history](#people-geography-and-long-saves) without reopening closed obligations. |

## What was checked

- **Structure.** All 52 trade, 16 cargo and 16 Warden rows appear once, in the same order as their roadmap columns. All 84 are reachable without cycles using the column order, nine listed joins and C13's additional dependency on 16. That last edge is already satisfied through C12 → 19. Joint release still requires an explicit owner.
- **References.** All 652 local link occurrences in the ten reviewed Markdown files resolve in this workspace, including relative file paths and Markdown headings. The set includes the eight planning and review files above, the [original study](AUTONOMOUS-TRADE-ROUTES.md) and the [earlier trade proposal](../TRADE-ROUTES.md). Source line references are snapshots. A working link says nothing about compatibility.
- **Route evidence.** Matched [dispatch](../Verification/TradeRouteStudy/dispatch.csv) to [replay](../Verification/TradeRouteStudy/replay-a68d88cbc.csv) by seed, service, endpoints and goods. Each covers 32 seeds × 6 lines and 1,152 modeled rounds. Sixteen rows differ. Eleven changed in planned steps and ticks, ten in short-path exposure and five in both. Both runs record 30 exposed visits across the same seven selected outward walks. Keep seeds 10, 16 and 20 as risk cases. Seed 64's oil walk trades 329 steps and 44 exposed visits for 341 and zero in both runs.
- **Opening stock.** The [opening archive](../Verification/TradeRouteStudy/CompositionReview/opening.csv) has three oils and two spikes in every seed. Ten seeds have only two rations. The proposed first round needs two more oils and one more spike in all 32 seeds, plus one more ration in those ten, assuming no replenishment during the round.
- **Limits.** I compared text, formulas, archived data, relevant gameplay code and test expectations against the [project principles](../SYSTEMS-DESIGN-PRINCIPLES.md). No new route simulation, test suite, editor run or performance measurement was performed. The failure cases below are proposed tests inferred from those sources. They distinguish existing mechanics from risks in proposed integrations.

## High priority before shared behavior goes live

### 1. A quote can change the thing being quoted

**05–09, 17, C02–C03, W06–W07.** The [offer rule](TRADE-ROUTE-IMPLEMENTATION.md#reserve-once-and-settle-once) requires a harmless read. [Remaining](../../Assets/Scripts/Gameplay/Economy/PlaceDemandPart.cs#L56) can reset a saved allowance or call fulfilment. [CanBeTraded](../../Assets/Scripts/Gameplay/Economy/TradeSystem.cs#L498) fires item callbacks. An existing [adversarial test](../../Assets/Tests/EditMode/Gameplay/Inventory/GameAuditAcquisitionAdversarialTests.cs#L140) shows why a real purchase claims the item first.

**Change.** Have the stock, demand, permission and work owners expose existing facts without creating missing sites, reconciling time or firing events. An unknown veto makes the estimate conditional. Reconcile once at the owner's due event. Run eventful checks only during a claimed attempt, then recheck facts without callbacks at commit. Apply this distinction to route scoring, inspection, player menus and NPC bids.

**Prove it.** Repeatedly decline a quote at an expired patch, a full unprocessed need and a never-created site. Compare saves, goods, effects, callbacks and discovery. A reentrant item callback must have zero preview calls and cannot win a second purchase during execution.

### 2. Two actions under one transaction can both appear funded

**08, 18–19, C12, W07–W10, W13.** The [composition sequence](TRADE-ROUTE-COMPOSITION.md#one-action-from-offer-to-receipt) correctly reuses the caller's transaction. [TryClaim](../../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs#L87) accepts its own claimant again. [PrepareCommit](../../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs#L183) runs every condition before deferred writes and checks the net wallet change. Two three-dram hires can both see the same three-dram allowance on a ten-dram wallet. Six drams fit the wallet.

**Change.** Let each authoritative owner count provisional uses inside the transaction, or reject a conflicting second use. Include stock, room, shared worker intervals, grant headroom, escrow and receipt keys. Give a vacancy a common post, revision, window and slot identity **before** selecting a direct or pooled agreement. Keep assignment and beneficiary settlement keys after acceptance. Apply the [uncollectible wage rule](TRADE-ROUTE-WARDENS.md#pay-and-shared-funds) to earned freight credits and refunds too. A rejected handoff earns nothing. An already earned sum stays collectible exactly once.

**Prove it.** Try nested and independent bookings in both orders, two closes, two signers, full wallets and a dead beneficiary. Roll back the outer action. Retry across Continue. Reconcile the grant as well as cash, all holds and unpaid balances.

### 3. A canceled order can release somebody else's worker

**12, 18–20, 28, 40–41, C12–C15, W06.** The [order lifecycle](TRADE-ROUTE-IMPLEMENTATION.md#state-and-ownership) releases the worker before collection. [Shared freight](TRADE-ROUTE-CARGO.md#sharing-a-trip) preserves neighboring orders. Both rules can fire when oil has arrived and the separate return order expires, or when only half a consolidated trip has loaded.

**Change.** Give the accepted duty the exclusive worker interval and shared equipment commitment through safe return or explicit physical release. The journey owns progress. Each order owns its goods, leg allocation, demand, money and liability. Release only the canceled allocation. Recheck remaining terms and the empty return. Never give an order, guard roster or party leader its own competing availability flag.

**Prove it.** Cancel B while A is aboard, then offer a watch and a second trip using that sled. Save and resume. A still travels, the worker still returns, B receives one refund, and every shared resource becomes available exactly when released. Repeat with no surviving order and a worker away from home.

### 4. Rollback and independent destruction can create conflicting custody

**18, 27, 37, C05, C10, C12.** [Deposit](../../Assets/Scripts/Gameplay/Inventory/Commands/Disposition/PutInContainerCommand.cs#L176) changes membership before outer commit. [Destruction](../../Assets/Scripts/Gameplay/World/DestructionSystem.cs#L405) can spill the item to a cell. [Snapshot restoration](../../Assets/Scripts/Gameplay/Inventory/InventoryTransferSnapshot.cs#L83) can put it back in a pack without removing that placement. A withdrawal can similarly restore stock into a removed shell. The [cargo rollback rule](TRADE-ROUTE-CARGO.md#every-route-into-a-container) and [wreck rule](TRADE-ROUTE-CARGO.md#preserving-the-actual-goods) need one ordering.

**Change.** Give the storage owner a single answer for which units the destroyed holder actually owned. Prefer destruction against committed contents after canceling dependent pending moves. If an independent move already committed, exclude the affected quantities from ordinary undo and reconcile the surviving custody and claim. Preserve independent damage. Refuse unsupported mutable transfers until the holder can enforce this.

**Prove it.** Destroy the source and destination separately between mutation and commit, with a partial merge, veto and blocked spill. Check physical references, stack quantities, holder pointers, cells, claims and balances after rollback, recovery and Continue. Every surviving unit has one reachable holder. Start with the [staged public crate tests](../../Assets/Tests/EditMode/Gameplay/Inventory/PublicCargoStorageTests.cs#L358).

### 5. A clock tie break alone cannot decide an active crossing

**12–16, 24, 30, 34, W05–W11.** The [timeline](TRADE-ROUTE-IMPLEMENTATION.md#one-timeline) preserves tactical priority and expects stable decisions. [TurnManager](../../Assets/Scripts/Gameplay/Turns/TurnManager.cs#L557) gives equal energy and speed to insertion order. One active walker may enter the last free square before a second gets a turn. Also, [checked movement](../../Assets/Scripts/Gameplay/Turns/MovementSystem.cs#L62) returns a moved flag, while [footing](../../Assets/Scripts/Gameplay/Turns/TurnManager.cs#L436) is charged to the current actor at [turn end](../../Assets/Scripts/Gameplay/Turns/TurnManager.cs#L509).

**Change.** At a common decision point resolve competing eligible work intents for the same action using saved priority, waiting age and stable keys. Give the winner a short claim, revalidate at execution and release on failure. Preserve ordinary tactical turns and player intervention. Never hold a cell across a conversation or unrelated combat action. Record actual movement, paid attempt versus refusal, base energy, maximum applicable footing surcharge and consequences once. Use the same facts when the actor is away. Resolve due changes in chronological order before [final-tick patch reconciliation](../../Assets/Scripts/Gameplay/Turns/TurnManager.cs#L269).

For 13 also test a failed [single-actor transfer](../../Assets/Scripts/Gameplay/World/Map/Zone.cs#L326). Removal can [notify observers and detach equipment](../../Assets/Scripts/Gameplay/World/Map/Zone.cs#L572) before a destination rejects admission. Preflight the full placement before removal. Verify grip, noise, registration and callbacks as well as the final cell.

**Prove it.** Before 34, reverse registration for two equally ready workers approaching one square. Repeat after reentry, Continue, split time and one jump across repair expiry. Match the winner, energy and consequences under equivalent inputs. Insert a player or hostile first and require a lawful refusal or replan. W05–W10 can drive explicit intervals in a fixture. Repeat those tests on the shared scheduler at W11.

### 6. A sleeping player can appear to be serving

**15, 36, W05, W08, W11, W16.** [Quiet service earns pay](TRADE-ROUTE-WARDENS.md#time-handover-and-actual-service). A player can remain on the right cell during a whole 3,000-tick band. [Rest](../../Assets/Scripts/Gameplay/Settlements/RestSystem.cs#L133) can jump the clock directly or after payment commits. Location, a booking and a later wake-up do not prove service.

**Change.** Keep the player under player control. Before a successful sleep or map departure advances time, close eligible duty at the actual boundary. Preserve eligibility on rejected rest. Resume through a physical check-in. Distinguish alert waiting, authorized response and incapacity. A traveling NPC's stay schedules its own wake time through the shared clock. It cannot advance the world recursively.

**Prove it.** Compare a quiet staffed shift, ordinary player waits, sleep in place, vetoed paid rest and travel. Continue at each boundary. Only eligible intervals earn pay. Nobody acts on the player's behalf.

### 7. Offscreen results can leak through existing combat messages

**16, 25–28, 43–46, C08–C10, W12–W15.** [CombatView](../../Assets/Scripts/Gameplay/Events/MessageLog.cs#L126) conditions concealment on a player in the zone. An announced [direct kill](../../Assets/Scripts/Gameplay/Combat/CombatSystem.cs#L1589) between NPCs can name both actors in the global log. [Spills](../../Assets/Scripts/Gameplay/World/DestructionSystem.cs#L423) also publish messages. A private roster cannot prevent those disclosures.

**Change.** Separate simulation facts, local witnesses and presentation at the first offscreen action. Check sight, hearing and actual observers for immediate and deferred messages, sound, effects and announcements. A missed check-in proves lateness. Only delivered evidence reveals a casualty. Keep causal attribution and ordinary visible combat intact.

**Prove it.** Leave a cached zone before a direct kill, delayed injury and spill. Inspect the saved log, map, roster, standing and quest state before news arrives. Compare an observed control and a later report after Continue. The simulation outcome should agree when observation is the only difference.

## Corrections to the trade milestones

### 01–04 · Make the first handoff reproducible

**Before closing 01.** The [four-run procedure](TRADE-ROUTE-HANDOFF.md#01--reproduce-generation-order-drift) repeats only baseline, yet calls for repeatable drift. Keep that initial comparison. Explicitly give 01 precedence over the [earlier, broader first task](TRADE-ROUTE-REVIEW.md#recommended-order-of-work). Independently repeat each differing perturbation before diagnosing it. A nonrepeatable difference is inconclusive. Retain the untouched logs.

The proposed stock tuple can miss equal-count changes to book content, skill or ink amount. Extend just the relevant stock records with gameplay payload, condition and special selection. The [Quillhold tests](../../Assets/Tests/EditMode/Gameplay/Economy/QuillholdConsignmentTests.cs#L49) identify concrete fields. [StackPayloadIdentity](../../Assets/Scripts/Gameplay/Items/StackPayloadIdentity.cs#L3) explicitly covers only some state. Mutate one payload with the same blueprint and units to check detection. Keep runtime IDs and order diagnostic. Do not require broad serialization equality.

At 02–04 keep the third-shop control and compare detached geometry with actual generation using the same exploration policy. Record differences in legal landings, path connectivity, hazards and save format. A road survey that reveals a chunk or uses a live ID fails independently of route quality.

**Delivery risk.** At review time the nine DesignLab trade files, study scripts and verification files were present but untracked. A new checkout of the reviewed HEAD alone lacks them. Hand off the exact workspace or include the reviewed assets together in the eventual change. Check the links and diagnostic inputs from that copy before assigning 01. No files were staged.

### 05–10 · Decide what a stalled workshop means

**High before 10.** [Iteration 10](TRADE-ROUTE-IMPLEMENTATION.md#milestone-1--local-commerce) expects goods to remain while the bench is stalled. [Idle work](../../Assets/Scripts/Gameplay/Economy/MerchantStockService.cs#L482) checks the forge, while [ordinary reconciliation](../../Assets/Scripts/Gameplay/Economy/MerchantStockService.cs#L510) has a fallback that [existing tests](../../Assets/Tests/EditMode/Gameplay/Economy/WorkshopQuenchMaterialTests.cs#L157) expressly exercise.

Keep the existing fallback for eligible ordinary stock. A failed autonomous attempt consumes nothing. If a distinct lawful fallback later consumes free stock, record that cause once. If a particular contract requires the physical forge, explicitly reserve that input until its deadline. Try idle work, standing pickup, entry and opening trade at one due tick in both orders. No route-specific fork in the smith's recipe.

**Regression baseline.** [Quillhold tests](../../Assets/Tests/EditMode/Gameplay/Economy/QuillholdConsignmentTests.cs#L76) expect a special rotation from tick 10 to 1,210. The [stock rule](../../Assets/Scripts/Gameplay/Economy/MerchantStockService.cs#L520) uses a [12,000-tick day](../../Assets/Scripts/Gameplay/Turns/WorldClock.cs#L34). Establish the pre-change result and use the day constant for just-before and exactly-due comparisons. Keep staple cooldown separate. This is a static mismatch, pending execution.

### 11–16 and 22–25 · Prove that a road was learned before play

**High before 22.** [Opening travel](TRADE-ROUTE-IMPLEMENTATION.md#establish-the-opening-state) and a recurring departure window need a common occurrence. Assign each funded opening trip to one saved window with its own first deadline and next eligible departure. Decide whether it consumes the first day's opportunity. I recommend that it does. Initialize position, remaining action cost and itinerary cursor from the same validated prefix. A rejected prefix falls back to loading or a documented hold with no extra reservation or wear. Apply the same rule to an opening patrol.

Compare two seed-specific approaches, the shortest legal path, the chosen loaded path and the return. Explain the bend using an actual barrier, risk or cost. Test a shared choke point, both alternatives blocked and an obstruction discovered after first input. Compare Continue before the next window and a fast return before that window. Preserve one funded opportunity and no backpay. An unseen terrain revision invalidates a cached step without teaching remote workers the cause.

At 22 and 34 show a recognizable bend, actual traffic, a local direction or receipt and one ordinary way to help. Keep [opening traces](TRADE-ROUTE-DESIGN.md#before-the-first-turn) cosmetic until 47–49. They cannot prove a paid trip, repair, discovery or shortcut.

### 17–21 · Prove the return business separately

**High before 21.** The [sample offer](TRADE-ROUTE-COMPOSITION.md#how-to-compose-a-service) retains one ink. The [lit desk](../../Assets/Resources/Content/Data/PlaceConditions.json#L227) can top up to three on entry. Selling two of those can spend the player's benefit or make visits a supplier. [Seed 64 opens with five](../Verification/TradeRouteStudy/CompositionReview/opening.csv#L3). Four successful exports under a one-vial floor could hide a missing producer.

Have the stock owner apply the actual local benefit and source eligibility. Keep player-triggered additions out of autonomous production. Test lit and unlit desks at three and four units, before and after entry. Fund only the real shortfall. The current [oil process](../../Assets/Scripts/Gameplay/World/OilStrainingPart.cs#L87) requires a player. At listed base values two eight-dram gourds become one six-dram oil. The [ink desk](../../Assets/Scripts/Gameplay/World/BotanicalInkDeskPart.cs#L78) is bound to Marrowstye. Reuse eligible processing rules without faking a player or moving the authored desk. Treat base values as a cost warning, since actual purchase prices can vary. Verify an eligible worker, site, materials and cost for each product.

Run the [four substeps of 21](TRADE-ROUTE-IMPLEMENTATION.md#milestone-3--first-circuit) for **each commodity**. Trace real use, replacement, funded resale and late-period recurrence separately. The trial circuit moves −6 drams at Sill, +2 at Quillhold and +4 to the worker before production costs. Account for those costs and the customers' income. Disable each producer separately. Oil-only delivery and an empty return remain valid behavior but cannot certify recurring ink trade.

### 26–28 and 35–40 · Pay for care only when the service commits

**High before the first paid use.** [PorterMealCache](../../Assets/Scripts/Gameplay/Installations/PorterMealCache.cs#L219) rolls healing with a fresh random source and commits its own transaction. Wrapping it in a paid action could leave a healed worker and empty box after a rejected charge.

Share the service operation with the caller's transaction. Bind the outcome to the saved action, stage the item, permission, treatment, receipt and fee together and preserve ordinary hospitality. Reject the outer payment after staging. Continue before use and retry once. The same injury, supplies and action produce one result and one charge.

Apply the same separation to pickup, treatment, lodging and storage. Exercise a discovered stop with its door locked after booking, a provider withdrawn, a flooded crossing and guarded storage losing its premises guard. Preserve paid custody and a safe exit. A nearby road patrol grants no premises authority. A search or rescue changes neither item title nor delivered quantity by itself.

### 29–34 · Demonstrate a working network under scarcity

| Risk | Recommended rule and decisive check |
|---|---|
| **29–30 · Windows can starve an older job.** Stable same-tick ordering cannot help if the eight-dram oil order always spends Gantry's ten drams before the spike window. | Keep first-eligible age across reviews. Have the actual purse or supplier compare pending eligible demand across windows, with bounded deferral and a way past impossible jobs. Test repeated ten-dram replenishment from a real buyer, shifted windows, reversed registration and Continue. Neither viable job waits indefinitely. |
| **31–33 · Tally can buy past a stalled exchange.** Once the ration leaves, stock plus inbound may be zero while salt is missing. The [story](TRADE-ROUTE-DESIGN.md#the-roads-people-already-know) expects a pause. The [finite study](../Verification/TradeRouteStudy/finite.csv#L5) recorded nine purchases, eight swaps and seven onward sales for seed 64. | Give the forwarding need a finite outstanding allowance. Start with one unresolved exchange. Carry it from ration reservation to salt receipt or authorized loss resolution. Bound onward storage separately. Delay or lose salt for several windows, leave unrelated meat on the shelf, exhaust Intake cash and then recover. No duplicate purchase or permanent deadlock. |
| **32 · Barter supply can depend on the player.** The [study](../../Tools/TradeRouteStudy/RouteStudy.cs#L100) runs tick-zero restock. [Salt top-up](../../Assets/Scripts/Gameplay/Economy/TraderRestockSystem.cs#L126) creates physical tender also needed for [ballast](../../Assets/Tests/EditMode/Gameplay/Economy/PlaceDemandTests.cs#L189). | Record the opening purse, protected player commitments and commercially usable excess at the selected counter before visits. Test zero, one and two units, a concurrent player exchange, cancellation and Continue. Require actual replacement salt with retail top-ups off. Tally's opening count says nothing about Wellmeet. |
| **34 · A moving denominator can hide failure.** Three first-week lines can all belong to one chain. Excluding a stalled line as unviable can inflate recurrence. | Declare ordinary, intentionally disrupted and unsupported cases by input before the run. Keep all 192 rows, including failures. Report the week-one threshold per seed, then deliveries, consumption, paid replacement, waiting age, losses and returns per service in the first and last quarters of 30 and 100 days. A defect cannot reclassify its own fixture. |

Reconcile the [six-service accounts](TRADE-ROUTE-IMPLEMENTATION.md#a-six-service-accounting-check) by participant. They sum to zero. Gantry still needs 18 drams and Marrowstye 14 per round before other expenses. Disable individual customers and show the expected slowdown. Keep equipment and hiring off for the control.

## Movable cargo and Road Wardens

### C01–C11 · Keep every movable container independent of trade

Retain the [separate storage, fittings and support owners](TRADE-ROUTE-CARGO.md#where-the-behavior-lives). Authorization to move, open, refit, repair and sell must remain separate. A frame affects allowable payload, guards affect eligible impacts and both add real weight. Support loss can leave a legal existing load too heavy for further loading. Recovery must still work without a shipment.

| First proof | Integration risk and recommended check |
|---|---|
| C01–C04 | Record grip, mass, permissions, condition and applied speed before fitting. Change owner and support independently, then force separation and Continue. Verify an unrelated noncommercial box and a protected ineligible host. A hidden item's weight can affect feasibility without disclosing its identity. |
| C05–C06, C11 | [RouteWorkMenu](../../Assets/Scripts/Gameplay/Items/RouteWorkTools.cs#L32) clears a retained cache on each producer call when keyed to the same owner. [Sled](../../Assets/Scripts/Gameplay/Items/CargoSledPart.cs#L59) and [crate](../../Assets/Scripts/Gameplay/Items/PublicCargoStoragePart.cs#L39) already offer actions. Scope retained choices by producer while keeping the world target independent. Reverse Part order and try fitting, recovery and board withdrawal. Each current choice works and each stale choice refuses. |
| C07, C13 | [Surface access](../../Assets/Scripts/Gameplay/World/Map/Zone.GrainBank.cs#L173) can admit a person while excluding a solid box. Use real placement predicates for every projected cell, including the vacated approach. Test a legal actor move with an illegal trailing crate. No half-move, lost grip or unsupported reaction. |
| C08–C09 | [BrokenEffect](../../Assets/Scripts/Gameplay/Effects/Concrete/BrokenEffect.cs#L52) absorbs another instance. Track the runner fault independently and derive serviceability from all present blockers. Apply unrelated breakage and runner damage in either order. Repair one after Continue. The other still matters. Repeat with freezing and an overloaded box. |
| C10 | [UnloadZone](../../Assets/Scripts/Gameplay/World/Map/ZoneManager.cs#L125) can silently refuse while [retention](TRADE-ROUTE-CARGO.md#persistence-and-zone-retention) is required. Use an otherwise evictable zone. Assert refusal and intact references while the wreck is unresolved. Recover the last item, clear the last reason, prove actual eviction, regenerate and check that no goods return at origin. |

### C12–C16 · Make a safe crossing and a useful job separate decisions

**High before C14.** [Connected placement](TRADE-ROUTE-CARGO.md#find-an-arrival-and-a-way-out) moves the actor one cell past the receiving edge. A trap, forced action or response there can require the actor to stand at the intermediate position. [RigRelocation](../../Assets/Scripts/Gameplay/World/RigRelocation.cs#L6) explicitly omits intermediate interactions and [restricts terrain](../../Assets/Scripts/Gameplay/World/RigRelocation.cs#L84). Start with interaction-free intermediate squares. Refuse and replan elsewhere until real staged movement is supported. Revalidate after each paid effort. Interrupt between efforts with a shove, injury, blocked landing or loss of grip. Resume after Continue with spent effort retained, position coherent and effects applied once.

**Medium at C11, decisive at C15.** Screen the [26 lb timber example](TRADE-ROUTE-CARGO.md#commercial-acceptance) before building intertown hauling around it. On firm ground, with room in the pack, no other burden and a working sled where used, the [timber definition](../../Assets/Resources/Content/Blueprints/Objects.json#L49983), [handling rule](../../Assets/Scripts/Gameplay/Inventory/InventoryPart.cs#L622) and [haul formula](../../Assets/Scripts/Gameplay/World/DragSystem.cs#L250) predict these speed penalties. These are calculations for the proposed light box, pending a live test.

| Same 26 lb request | Hauled weight | Speed penalty |
|---|---:|---:|
| Timber carried by hand | 0 lb | 0 |
| Timber carried, required empty box plus sled hauled | 18 lb | 3 |
| Timber hauled inside the box with sled and Frame I | 46 lb | 9 |

Keep this as a control. Compare a real paid job against hand carriage, split trips, a different worker and declining. Require a delivery or net benefit including time, materials and repair. Record a valid negative C15 result separately from authorization to enable intertown freight. Allow C16 local workshop competition in a fixture after 38 and the local equipment proofs even if commercial hauling remains off. Keep the live freight integration conditional on positive evidence.

### W01–W16 · Keep consent, enforcement and presence independent

- **W01–W04.** Add the [existing pursuit and passive guard cases](../../Assets/Tests/EditMode/Gameplay/AI/ComposableEncounterTests.cs#L15) to the [W01 reading list](TRADE-ROUTE-HANDOFF.md#w01--record-the-current-behavior). Compare a fixed guard, worksite guard and unassigned worker before a patrol. Test a post with the right coordinates on the wrong floor, a child pursuit leaving the section, withdrawal and resumption.
- **W04–W07, W12. High.** [A truce can mask hostility](../../Assets/Scripts/Gameplay/AI/FactionManager.cs#L175). Check underlying willingness for hiring and renewal, then current peace and legal authority on each intervention. [Ally alerts](../../Assets/Scripts/Gameplay/AI/CombatTacticsPart.cs#L331) can create personal hostility. A sponsor's accusation should supply evidence for evaluation. It must never automatically enroll a guard in a private feud. Test a hostile applicant under the cloth, a falsely accused rival, witnessed aggression and Continue after expiry. Preserve unrelated grudges and self-defense.
- **W05–W11.** Apply findings 2, 5 and 6 to one quiet post and a second unrelated duty. Try direct, merchant group, town, player and mixed offers against the same vacancy. Test interrupted service, exact relief and a second replacement. The six-dram example earns three for half service. With shares four and two, refund two and one. No payer's recovered allowance exceeds the actual refund.
- **W12–W14.** A watch can be serving and unable to assist. Divert one guard to a casualty while two unrelated travelers arrive. Compare a hidden loss, overdue check-in and verified report. Real help stops immediately when unavailable. Remote renewal, settlement and replacement use only permitted evidence. Preserve the old beat when a newer road revision goes elsewhere until a new assignment is agreed.
- **W15–W16.** Repeat the independent 34 control and the staffing comparison without player funding. At W16 test player relief, supplying a bed or meal and operating a guardhouse separately. Remove each supplier mid-commitment. Existing liability, lawful returns and unrelated public traffic survive.

### C15 and W15 · Qualify physical overlap wherever it can happen

**High before enabling both.** The [rollout rule](TRADE-ROUTE-IMPLEMENTATION.md#rollout-and-rollback) says “on the same service.” A [Warden responds to local events](TRADE-ROUTE-WARDENS.md#patrol-response-and-news). A different carrier can detour into that beat, and a stranded nonpayer may need help.

Make the later qualifying track responsible for recording the joint comparison. Apply the release decision wherever the enabled actors could physically meet. If overlap cannot be bounded, qualify it for the world before enabling both. Keep the independent proofs valid. Do not make a guard ignore a stranger based on route ID.

Test separate sponsors, a detour, a locked box, delayed relief, a forced stop and Continue during handover. Compare no watch, staffed and delayed with the same legal load. For the unfitted comparison use a load permitted in both configurations. Record an overweight refusal separately. Equal physical hits should give equal results with identical equipment regardless of staffing. Help may prevent a hit, never confer a key. Disable new hiring and freight mid-trip and confirm old duties, goods and liabilities drain safely.

## People, geography and long saves

| Iterations | What still needs a concrete decision | Test to add inside the existing work |
|---|---|---|
| 41–42 | A party shares a destination. Every member owns their movement and permission. Decide who waits, separates or turns back and who can agree to new terms. | Deny a trailing member access at a narrow crossing, remove the leader and reload. Reconcile possessions and roles. An escort cannot transfer a host grant, personal oath or guarantee. |
| 43–46 | The [design already gives an incident one identity](TRADE-ROUTE-DESIGN.md#how-news-travels). Preserve original source and correction links through forwarding. Two retellings of one sighting are one source. | Deliver a signed correction before an older rumor, replace the witness and replay the rescue. Keep individual memories distinct, show the uncertainty, and allow one justified response and one reward. Let a competing NPC finish an unclaimed job. |
| 47–49 | Count distinct committed passages and loaded journeys at the relevant road revision. Separate physical wear, public evidence and eligibility to promote a route. | A retry, observer callback or repeated waypoint cannot turn one journey into two confirmations. Verify a second independent journey, then seasonal fading, protected property and a dangerous shortcut. Disable cosmetic wear without affecting payment or movement. |
| 50–51 | Keep local work affordable for stated reasons. Require new relationships to use existing service bindings unless a genuinely new capability is needed. | Remove the new customer or crossing support from Morrowfast–Cinderhold. Explain the slowdown and recovery. The original six still operate without a new town-specific branch in the scheduler. |
| 52, beginning with the first saved receipt | [Later work can reread a committed receipt](TRADE-ROUTE-COMPOSITION.md#one-action-from-offer-to-receipt), while [long runs bound history](TRADE-ROUTE-IMPLEMENTATION.md#milestone-8--lasting-geography). Specify which references keep a record live. | Preserve open claims, unpaid balances, pending reports and recovery references. Compact settled records only when a durable sequence or equivalent evidence still rejects old retries. Delay a report across cleanup, Continue and retry an old payment, reward and passage. Compare against uncompacted 365-day and multi-year controls, including both supported save formats. |

## One end-to-end test of composition

Use this as the joint comparison after C15 and W15. Keep the earlier isolated tests so failures remain easy to locate.

1. A merchant and town fund a watch. An unrelated builder hires a hauler with two separate orders sharing one fitted sled. Load the first. Cancel the second and offer the hauler a conflicting shift.
2. Block the usual crossing. The hauler takes a permitted detour through the watch during relief. The player is away. Damage the running gear on an eligible square and leave the box locked.
3. Save after the damage and before assistance. Continue, then let the physically present guard respond. A qualified repairer can restore the support under a separate grant. Delay the incident report.
4. Verify the unused allocation and money returned once, the second hire failed, and the same worker, sled and first lot remain accounted for. A guard can help without opening the box. Pay only for service actually rendered. A remote payer learns no secret from the refund, log or map.
5. Repeat without the watch, with late relief and with a legal plain configuration. Compare the same physical hit separately from any encounter the guard actually prevented. The outcome should change only through a different action, cost, permission, timing or physical condition.

## Recommended next-agent handoff

1. **Keep the first assignment at 01 only.** Include the repeat-on-difference rule, one equal-count payload control, the exact build and all required files. Independent C01 and W01 measurements can proceed separately when assigned.
2. **Record the shared decisions once.** Use the [composition document](TRADE-ROUTE-COMPOSITION.md) for ownership, the [detailed plan](TRADE-ROUTE-IMPLEMENTATION.md) for acceptance tests, and the [roadmap](TRADE-ROUTE-ROADMAP.md) for sequencing and release. Keep the [earlier review](TRADE-ROUTE-REVIEW.md) as historical evidence. Link both reviews from the handoff on its next revision.
3. **Extend the [closeout record](TRADE-ROUTE-HANDOFF.md#how-to-close-one-iteration).** For each saved fact name its writer, allowed readers, release condition and behavior on refusal, cancellation, Continue and owner removal. Include a second caller or unrelated host, a visible consequence and the ordinary alternative. Record whether the result is a fixture, an integrated proof or a release decision.
4. **Preserve small steps.** Split 08 by competing resource, 15 by time source, 21 by commodity, C14 by interruption and W08 by settlement outcome. Keep the original IDs and parent exits. A blocked provider should leave independent work available. Revisit shared machinery only when a second real caller or a failing proof needs it.

This report proposes changes to the planning set. The reviewed documents, code, fixtures and archived evidence were left unchanged.
