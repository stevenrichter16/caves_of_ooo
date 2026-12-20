# Quality review of autonomous trade

**18 December 2026 · Proceed with isolated planning. Resolve opening supply, escrow, identity and time handling before integrating paid journeys.**

[Game design](TRADE-ROUTE-DESIGN.md) · [Architecture](TRADE-ROUTE-COMPOSITION.md) · [Implementation plan](TRADE-ROUTE-IMPLEMENTATION.md) · [Isolated probes and reproduction](../Verification/TradeRouteStudy/CompositionReview/README.md) · [Cargo review and resolution checks](#cargo-review-and-resolution-checks) · [Road Warden checks](#road-warden-integration-checks)

*19 December update.* The line references and phase names in the original review describe the version reviewed on 18 December. Links follow the equivalent sections of the [revised plan](TRADE-ROUTE-IMPLEMENTATION.md#delivery-sequence). The proposed remedies still require verification. For the subsequent [84-iteration review](TRADE-ROUTE-84-REVIEW.md) and current first assignment, follow the [next-agent handoff](TRADE-ROUTE-HANDOFF.md#01--reproduce-generation-order-drift).

The strongest design choice is that a searcher can use the road, a shop can trade and a guest can eat independently of a shipment. Keep those boundaries. The most consequential gaps appear where a new capability changes what an existing system sees. Reserving money looks like spending to shop upkeep. Scheduling a distant delivery looks like a reason to stop working at the forge. Generating a porter can change another town's stock.

This review covers all three documents, their links to the earlier freight proposal, the route study and the existing gameplay code. Line numbers refer to the reviewed revision. The local checkout moved from `3db4a782c` to `8ea82a9de` during review, with other edits present. The findings below distinguish observed behavior from risks in the proposed integration. The original documents and gameplay code were left unchanged.

## Findings that affect the first circuit

### 1. The retail floors can prevent every departure

**High · Measured inventory, proposed policy.** [Design lines 137–141](TRADE-ROUTE-DESIGN.md#one-circuit-from-order-to-use) protect retail stock. [Phase 1B](TRADE-ROUTE-IMPLEMENTATION.md#milestone-3--first-circuit) adds a fixture unit of oil. That temporary allowance is doing essential work.

| Ordinary opening stock | Current staple floor | Worlds with no surplus |
|---|---:|---:|
| Sill lamp oil, 3 units | 3 | 32/32 |
| Cinderhold spikes, 2 units | 2 | 32/32 |
| Sill dried meat, 2–4 units | 2 | 10/32 |

I reproduced these counts in the [32-seed stock check](../Verification/TradeRouteStudy/CompositionReview/opening.csv). If the [current floors](../../Assets/Scripts/Gameplay/Economy/MerchantStockService.cs#L49) are protected export minima, both oil lines and the spike line lack an opening load. In ten worlds the ration cannot start either. Tally has zero salt, so both remaining services wait for the blocked chain. This assumes the proposed outbound-first sequence and no additional production. The earlier study proved that a funded load could travel under different stock rules.

**Change.** Specify who produces or allocates each export, when, at whose expense and where it is stored. One full round before any replenishment requires at least five oils and three rations at Sill and three spikes at Cinderhold under those floors. Count existing stock toward each threshold. Preserve the player's three oils. Test a second round after actual use and production. Keep [one-time opening stock](../../Assets/Scripts/Gameplay/Economy/TraderPart.cs#L48) distinct from recurring income and supply.

**Acceptance.** On every benchmark seed, report completed services and towns reached by the end of the first week without visits. Include an opening where the shared Sill approach stays threatened, as suggested by [the observed exposures](AUTONOMOUS-TRADE-ROUTES.md#what-the-seed-changed) in seeds 10 and 20. Blocking all three departures could also starve both relays. I recommend at least three distinct delivered services per normal opening as an initial design target. Intentional disaster fixtures should instead show a safe hold and recovery path. An explained delay alone cannot demonstrate active trade.

### 2. Restock can pay the same money back twice

**High · Reproduced with modeled escrow.** [Plan lines 164–177](TRADE-ROUTE-IMPLEMENTATION.md#reserve-once-and-settle-once) debit escrow at booking and refund on cancellation. [TraderRestockSystem](../../Assets/Scripts/Gameplay/Economy/TraderRestockSystem.cs#L62) sees the spendable purse. With a 100-dram provisioner, a 12-dram booking left 88. At tick 300 the purse stayed at 88. At tick 301 it refilled to 100. Refunding the 12 left **112 drams**. A separate synthetic Villagers worker with two drams and no recognized retail or local work role rose to 100 on entry.

**Change.** Make refundable balances count toward the payer's restock floor without making them spendable. Explicitly separate retail eligibility from having a wage or supply budget. Keep ordinary purchased goods and actual finalized spending under their existing policy. Determine which stock belongs to a retail shelf before stock replenishment can supply an export.

**Acceptance.** Run settlement, cancellation and repeated entry on both sides of the cooldown with and without Continue. Compare with the same shop without a booking. Test a new worker between duties and a merchant who also carries freight. A canceled order must leave no gain attributable to that booking.

### 3. Generating the same world in a different order changes merchandise

**High · Reproduced.** The [phase 0 isolation requirement](TRADE-ROUTE-IMPLEMENTATION.md#bound-generation-before-committing-traffic) cannot be met by giving the planner an independent random stream alone. In fresh seed-64 processes, Quillhold's scribe had ID 2271 and Mending Rite plus Ward Gleam. Creating one additional unplaced porter first changed the ID to 2272 and the books to Purify Water plus Mending Rite. Resolving Gantry first instead produced ID 4654 and Ward Gleam plus Watering. Repeating the baseline restored its original result.

[EntityFactory](../../Assets/Scripts/Data/Factories/EntityFactory.cs#L184) allocates sequential IDs. [Special stock selection](../../Assets/Scripts/Gameplay/Economy/MerchantStockService.cs#L227) hashes the merchant ID. This changes something the player can buy before they even see a caravan.

**Change.** Isolate preview creation from the live factory and registries. For canonical additions, define how identity allocation avoids perturbing unrelated generation. Use stable place and authored role identifiers for new generation-dependent choices, with explicit compatibility for existing saved selections. Decide whether exact future numeric IDs or equivalent gameplay content is the invariant. Preserve existing identities and references in either case.

**Acceptance.** Compare routes off, one route, six routes, an extra unplaced worker, reversed generation order and Continue. Check actual stock, accessible specials, names and authored ownership in a third settlement. Compare gameplay outcomes as well as the road geometry.

### 4. Time can change when the player leaves or rests

**High · Roster effect reproduced, elapsed-time risk from source.** [Plan lines 137–151](TRADE-ROUTE-IMPLEMENTATION.md#one-timeline) handle a worker crossing out of the active zone. When the *player* leaves, [InputHandler](../../Assets/Scripts/Presentation/Input/InputHandler.cs#L1279) removes the other creatures and later registers them with fresh brain randomness. [AddEntity](../../Assets/Scripts/Gameplay/Turns/TurnManager.cs#L169) initializes energy at zero. The probe's porter went from **900 energy to 0** on removal and re-addition. Both a stored credit and a movement debt need protection.

[AdvanceClock](../../Assets/Scripts/Gameplay/Turns/TurnManager.cs#L269) also jumps to the final tick and reconciles temporary repairs immediately. A later replay of earlier actions can see a repair that already expired or the wrong weather or day. [Status effects](../../Assets/Scripts/Gameplay/Effects/StatusEffectsPart.cs#L502) advance through actor actions, while [gas](../../Assets/Scripts/Gameplay/Materials/GasSystemPart.cs#L28) and [tile state](../../Assets/Scripts/Gameplay/World/Map/ZoneTileStateSystem.cs#L25) have separate environmental timing.

**Change.** Specify symmetric handoff on any activation change, including player departure, worker arrival, skipped time and Continue. Preserve energy and deterministic decisions. Process timed boundaries in order before advancing dependent state beyond them, or supply an explicit due-time context to every participating rule. Advance waiting actors' effects and supported local environmental changes separately, once at their respective cadence.

**Acceptance.** Compare a large rest with split advances across a temporary repair's expiry. Include two waiting travelers, one bleeding, near one temporary gas cloud. Re-enter with positive energy and with footing debt. Require the same relevant steps, effects, decisions and receipts under equal inputs. Give simultaneous claims a consistent winner when actor registration order reverses. [Normal tactical ties](../../Assets/Scripts/Gameplay/Turns/TurnManager.cs#L561) can otherwise disagree with the proposed waiting-age rule.

## Findings that affect the six-service release

### 5. Reservation protection can strand lost cargo

**High · Pickup refusal reproduced, death sequence inspected.** The [architecture's whole-item mark](TRADE-ROUTE-COMPOSITION.md#one-action-from-offer-to-receipt) guards cargo during transport. [Death handling](../../Assets/Scripts/Gameplay/Combat/CombatSystem.cs#L1616) normally drops inventory before `Died`. [PickupCommand](../../Assets/Scripts/Gameplay/Inventory/Commands/Acquisition/PickupCommand.cs#L80) rejects a marked item. On the same square, ordinary pale salt was eligible, refused with the mark, then eligible again when it was removed. The probe checked pickup eligibility, not a complete death or theft.

**Change.** Define the transition from in-transit reservation to recoverable or stolen custody. Bind the original order, actual item, incident and custodian. An authorized recovery or theft can transfer that claim atomically. Ordinary pickup must not silently confer ownership. Separate physical possession from title, liability and wage entitlement. Cover a destroyed item and an unobserved death as well as a dropped pack.

**Acceptance.** After the Wellmeet swap, kill the carrier, save and reload, then let a searcher and player attempt recovery. Exactly one takes the salt. The ration stays in Wellmeet. No second swap, duplicated delivery, automatic culprit identification or unearned wage follows.

### 6. A distant commission could shut down unrelated workshop work

**High · Source-level coupling.** [Architecture line 133](TRADE-ROUTE-COMPOSITION.md#plug-into-work-already-in-the-game) proposes extending `WorkshopQuenchStock.InTransit`. [NextWorkshopInput](../../Assets/Scripts/Gameplay/Economy/MerchantStockService.cs#L266) also uses that count to decide whether to skip ordinary ChoirIron. A delayed remote reagent could suppress ore work indefinitely. The promise about the *next* blade in [design line 25](TRADE-ROUTE-DESIGN.md#what-the-player-can-put-together) is also too strong. [The workshop's order](../../Assets/Scripts/Gameplay/Economy/WorkshopQuenchStock.cs#L16) consumes fire before frost before spark.

**Change.** Count all unique commitments for commission capacity. Keep workshop production priority a separate local decision. Preserve the existing local priority unless deliberately changed. Describe the effect on the blade that actually consumes the delivered reagent.

**Acceptance.** Delay a remote quench with ore available and no local reagent. The commission still reserves room, and ordinary work can proceed. Then deliver spark-root onto a shelf containing fire-moss. Observe the established production order and each actual blade effect.

### 7. The first release needs evidence and discovery earlier

**High · Dependency gap.** [Phase 3](TRADE-ROUTE-IMPLEMENTATION.md#milestone-4--adaptation-and-recovery) requires searchers to act on sightings. [Phase 5](TRADE-ROUTE-IMPLEMENTATION.md#milestone-7--people-and-news) first adds observation and delivery of reports. Similarly, [the shortcut rule](TRADE-ROUTE-IMPLEMENTATION.md#find-one-connected-walk) requires two successful checks but supplies no reason to inspect an improvement away from a still-working road.

**Change.** Move a minimal dated observation, delivery, expiry and recall mechanism into Phase 3. Give local witnesses or periodic scouting a bounded way to nominate a new approach. Record who learned about it and who can safely test it under load. Leave cultural retellings and family consequences to Phase 5. Permit an observer to report a crossing without exposing an unrelated incident or secret.

**Acceptance.** Observe a sighting redirecting a search without changing custody. Verify that a distant clerk cannot identify an unseen death. Open a shortcut while the original road remains clear, then leave. An informed traveler should test the alternative, preserve the result through Continue and only promote it after the required checks.

## Corrections to the remaining plan

| Priority | Problem | Proposed review gate |
|---|---|---|
| High before paid orders | [Plan line 95](TRADE-ROUTE-IMPLEMENTATION.md#state-and-ownership) releases reservations after failed pickup. [Line 165](TRADE-ROUTE-IMPLEMENTATION.md#reserve-once-and-settle-once) permits retry. A second employer could claim the same unit. | Distinguish a rolled-back attempt from canceled work. A temporary failure retains the booking until a stated deadline. Terminal cancellation releases worker, goods, demand and remaining escrow once. Test both across Continue. |
| High before entry integration | [Transition autosave](../../Assets/Scripts/Presentation/Input/InputHandler.cs#L1359) is requested before economy upkeep. [Quick save](../../Assets/Scripts/Gameplay/Save/SaveSystem.cs#L693) may capture immediately when stable. A restored arrival can disagree with uninterrupted play. | Set one ordering for due work, upkeep, registration and checkpoint capture, or persist a pending entry operation. Compare an immediate reload with continuing into the shop, including refunds, ordinary stock and player debt review. |
| High before NPC settlement | [Retail pricing](../../Assets/Scripts/Gameplay/Economy/TradeSystem.cs#L74) reads player standing. [Barter completion](../../Assets/Scripts/Gameplay/Economy/BarterDeal.cs#L407) can credit place demand and write player receipts. The shared action needs a clear boundary. | Reuse eligibility, tender, transfer and rollback. Quote and settle commercial work for the true principals. Repeat with absent, loved and hated players. NPC terms and outcomes must agree unless an explicit player intervention changed the job. |
| Medium before detours | The [existing freight contract](../TRADE-ROUTES.md#registering-and-sharing-a-route) limits diversions. [The new fallback](TRADE-ROUTE-IMPLEMENTATION.md#find-one-connected-walk) does not record who can approve a different crossing or extra cost. | Save required visit occurrences, authorized crossings, expense ceiling and fallback on refusal. Block the same crossing for a strict guided trip and a flexible NPC one. Only the preauthorized alternative can proceed. |
| Medium before roadside services | [Phase 4](TRADE-ROUTE-IMPLEMENTATION.md#milestone-6--player-businesses) starts at [Peat Works](../../Assets/Scripts/Gameplay/World/Generation/SoddenDistrictPlan.cs#L11), column 17. All 192 [original main walks](../Verification/TradeRouteStudy/paths.csv) stay at or west of column 14. The first search ring reaches only column 15. [Ressa's order](../../Assets/Scripts/Gameplay/World/PeatWorksClayOrderPart.cs#L33) requires a specific notice there. | Keep Ressa as a local control. Put a second permitted box on a measured intertown road and use another worker. Demonstrate reuse without special-casing a town or extending a route solely for the demonstration. |

## Recommended order of work

1. **First isolated change.** Compare identical worlds before and after route planning, including a third shop's special stock. Add opening surplus and first-week delivery counts to the benchmark.
2. **Before one paid circuit.** Define symmetric time ownership, booking and cancellation, retail eligibility, NPC terms and the entry checkpoint. Run the seed-64 probes with the selected integration.
3. **Before six services.** Test an obstructed Sill departure, a delayed remote commission, lost salt, local evidence, discovery and an ordinary week without the player. Preserve the original alternatives at every step.

The [standalone evidence](../Verification/TradeRouteStudy/CompositionReview/README.md) includes the input counts, probe source and repeat procedure. I also checked the documents' local links, tables and example configuration, including both orders for the two oil buyers. No live autonomous scheduler, native save round trip, encounter or frame-time measurement was exercised. No Unity or Unity MCP access was used.

## Cargo review and resolution checks

**19 December 2026 · Design follow-up at `f4ced4ad1`.** These findings concern the equipment proposal. The [revised cargo design](TRADE-ROUTE-CARGO.md) and [C01–C16 plan](TRADE-ROUTE-IMPLEMENTATION.md#cargo-upgrades-and-external-freight) specify the proposed remedies. None of the cargo steps is certified by this review.

### Crossing evidence

The [archived waypoints](../Verification/TradeRouteStudy/paths.csv) describe foot travel. Expand each `main` polyline into unit cardinal steps as encoded by [Dispatch.Trace](../../Tools/TradeRouteStudy/Dispatch.cs#L132). Check step counts against [the original dispatch rows](../Verification/TradeRouteStudy/dispatch.csv). Divide world X and Y by 80 and 25 respectively, rounding down to get the zone. For each zone change, compare the entering direction with the preceding and following steps. The existing [rig transfer](../../Assets/Scripts/Gameplay/World/RigRelocation.cs#L58) expects the load directly behind the hauler and space to step one tile inside.

There were **192 outward paths, 45,802 steps and 876 border crossings**. Four approaches turn on the last source square. None of the 876 exits turns on the first receiving square. These four cases require a different approach or a supported maneuver under that alignment rule. They establish neither impossibility nor clearance for the other crossings.

| Seed | Route | Previous → source edge → receiving edge in world coordinates |
|---|---|---|
| 314159 | Cinderhold → Gantry | (559,200) → (559,201) → (560,201) |
| 6 | Sill → Tally | (799,300) → (799,301) → (800,301) |
| 7 | Sill → Quillhold | (1120,250) → (1121,250) → (1121,249) |
| 20 | Sill → Quillhold | (1036,275) → (1037,275) → (1037,274) |

In all 192 traces the last step stays within the destination zone. [Reversing the walk](../../Tools/TradeRouteStudy/Dispatch.cs#L272) would immediately lead into a solid box following that step. [Movement checks](../../Assets/Scripts/Gameplay/Combat/PhysicsPart.cs#L154) treat that box as a blocker. Require a full departure plan, including the return load. Verify occupation and clearance in fresh worlds before accepting any itinerary.

### What the original experiment can measure

Across the 192 outbound service and seed pairs the one-unit weights were 1 lb in 96 cases, 2 lb in 64 and 3 lb in 32. Of the returns, 128 were empty and 64 carried 1 lb. See [commodity and worker definitions](../../Assets/Resources/Content/Blueprints/Objects.json), [shipment choices](../../Tools/TradeRouteStudy/Dispatch.cs#L17) and [the load check](../../Assets/Scripts/Gameplay/AI/LocalPorterPart.cs#L137). A Strength 16 study worker has a 150 lb pack ceiling before other equipment and a 128 lb drag limit. A plain Sumphold crate on a sled weighs 78 lb empty. None of these individual shipments exercises the extra room. In addition, 185 of 192 selected walks had no observed hostile exposure under the study rule. Count actual hits separately from sightlines.

No recorded main path enters [the shelter at (15,7)](../../Assets/Scripts/Gameplay/World/Generation/SoddenDistrictPlan.cs#L11). Its [48 lb mire support](../../Assets/Scripts/Gameplay/World/FirmMirePart.cs#L13) is below the empty public crate’s weight. Use a lighter test host locally. Demand, threats and terrain on a commercial route require independent evidence.

### Findings to carry forward

The labels below refer to this cargo review. Keep the original trade findings above as separate regression obligations. The last column identifies the proof each change still needs.

| Finding | Required decision | Proof in the [implementation plan](TRADE-ROUTE-IMPLEMENTATION.md#cargo-upgrades-and-external-freight) |
|---|---|---|
| H1 · No demonstrated demand for sled capacity | Compare a real recurring bulk job against all feasible choices and allow hand delivery to win. | C15, with the six foot services retained at 34 |
| H2 · Foot paths omit turns and alignment | Plan occupied cells, both directions, parking, transfer and turnaround. | C13–C14, using the cases above |
| H3 · Callbacks can see a box without its sled | Publish connected placement together. Keep forced separation independent. | C07, C08 and C14 |
| H4 · Reservation can block the assigned hauler | Decide title, custody, claims and action-specific grants separately. | C03 and C12 |
| H5 · Player and visibility requirements block absent work | Use actor-appropriate work, access and payment checks independent of player presentation. | C09, C15 and C16 |
| H6 · Stale attachments or a failed spill can strand stock | Sever stale links safely and retain real lots through repair, wreckage and recovery. | C04, C09 and C10 |
| H7 · Zone regeneration can lose equipment | Protect affected zones from the first change and prove release when resolved. | C05 onward, C10 and C15 |
| M1 · Unclear threats | Pair each guard with an applicable hit and controls that bypass it. | C08 and C15 |
| M2 · Existing terrain cannot distinguish the example builds | Test a lighter assembly on a load threshold and another on firm ground. | C02 and C13 |
| M3 · Multiple insertion paths | Use one capacity decision at preview and commit for every writer. | C02, C05 and C12 |
| M4 · Quote and reservation conflict | Previews have no claims. A successful booking reserves space and gear. | C03 and C12 |
| M5 · Different modifiers need different composition rules | Declare who combines each effect. Count every real weight once. | C06, C08 and C11 |

## Road Warden integration checks

**19 December 2026 · Source and design review at `64614233f` with local work present.** These are risks and proposed acceptance tests for [scheduled patrols](TRADE-ROUTE-WARDENS.md). The existing study measured travel and exposure. It provides no evidence of watch effectiveness, staffing, wages or encounter parity. Use the [W01–W16 sequence](TRADE-ROUTE-IMPLEMENTATION.md#road-wardens) for those proofs.

### Boundaries to preserve

| Existing behavior | Integration risk and required comparison | Steps |
|---|---|---|
| [Fixed guards](../../Assets/Scripts/Gameplay/AI/AIGuardPart.cs) return to a starting cell. [BoredGoal](../../Assets/Scripts/Gameplay/AI/Goals/BoredGoal.cs) can handle worksite duties and hostiles before ordinary idle callbacks. | A new idle handler alone can lose control or run alongside another job. Compare an independent patrol with a fixed post and [worksite guard](../../Assets/Scripts/Gameplay/AI/WorksiteGuardPart.cs). Reverse Part order and release the worker. | W01–W03, W06 |
| [KillGoal](../../Assets/Scripts/Gameplay/AI/Goals/KillGoal.cs) knows the worksite duty. [CombatTacticsPart](../../Assets/Scripts/Gameplay/AI/CombatTacticsPart.cs) can reposition for a shot. [CompanionCombat](../../Assets/Scripts/Gameplay/AI/CompanionCombat.cs) includes player-party checks. | A child action can outrun a boundary or assume the player leads the defense. Test observed and unseen threats, a sidestep at the edge, forced displacement, retreat, peace and expiry during a committed action. Keep aid to strangers separate from recruit commands. | W04, W12 |
| [WorldClock](../../Assets/Scripts/Gameplay/Turns/WorldClock.cs) reports endpoints of a jump. [MerchantPickupSchedule](../../Assets/Scripts/Gameplay/Economy/MerchantPickupSchedule.cs) can schedule the next dawn from the current time. | Reusing a daily retry could skip booked work or pay an absent guard. Compare a full day ending in the same band with split advances, an older calendar offset, a late handover and Continue. Include travel, check-in, gaps and exact cutoffs. | W05, W11 |
| [Merchant pickup](../../Assets/Scripts/Gameplay/Economy/MerchantPickupHandoff.cs) checks active porter commitments. [Local sponsorship](../../Assets/Scripts/Gameplay/AI/LocalShipmentSponsorPart.cs) acts through a local shipment owner. | A future shift needs availability through travel and return. Verify both booking orders, an unavailable worker, one-off player hire and an NPC commissioning the same job without a shipment. A job may confer only its own permission. | W06–W07, W10 |
| [InventoryTransaction](../../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs) checks net currency changes by entity and property. [Retail upkeep](../../Assets/Scripts/Gameplay/Economy/TraderRestockSystem.cs) has its own eligibility rules. | Validate gross commitments and cap use before netting. Test a 4 + 2 pool, rounding remainders, one purse represented twice, a short payer, a full payee, cancellation at half time and a race for a three-dram allowance. Retry around upkeep and Continue. Wages, hold releases and refunds can each occur only once per obligation. | W07–W10, W13 |
| [SaveSystem](../../Assets/Scripts/Gameplay/Save/SaveSystem.cs) restores eligible goal stacks, skips `DelegateGoal` and recreates the brain's random source. | Use supported saved fields or a versioned payload for contribution records, patrol progress and deterministic choices. Rebuild indexes. Restore a chase under one duty, expire its stale children and preserve unrelated goals. Test formats 8 and 9, an older save, a missing principal and a replaced worker. | W03 onward, W11–W13 |
| [Sill's concerns](../../Assets/Resources/Content/Data/Concerns/Sill.json) explicitly deny a bridge at the bend. The watch lantern has authored resolutions. | Survey actual shared ground. A roster, rumor or payment cannot install a bridge, settle a tithe, relight the lantern or reveal a hidden casualty. Compare a quiet post, a delay known only locally and a correction carried back to town. | W02, W13–W15 |

**Release challenge.** Remove every delivery while a shift is active. Remove the player as a payer before a later renewal. Remove the watch from a separate run. The first worker can still earn pay, the second appointment must stand on its actual remaining funds, and the original foot services must be independently viable. A fitting, escort or mercantile veto must retain its own behavior in every run. W16 additionally requires the optional business to withdraw without taking unrelated employment or equipment with it.
