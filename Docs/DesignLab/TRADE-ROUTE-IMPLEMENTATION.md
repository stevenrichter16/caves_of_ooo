# Implementing autonomous trade routes

**After the 84 iterations.** [The renewal record](TRADE-ROUTE-RENEWAL.md) covers the finite comparison, oil and ink, Gantry, the southern markets and ordinary-world integration. The [new evidence](../Verification/AutonomousTrade/Renewal/README.md) tracks every service and both paid directions through active years.

**Physical production.** [Wellmeet’s working salt pan](../Verification/AutonomousTrade/Renewal/Wellmeet/README.md) shares gathering and placement code with [Sill’s reedfrog pen](../Verification/AutonomousTrade/Renewal/Sill/README.md) and [rabbit pen](../Verification/AutonomousTrade/Renewal/Sill/Curing/README.md). The salt worker earns the dried meat shipped through Tally by bringing a harvested measure back to the counter.

**Marrowstye’s salting rack.** The [Intake provisioner](../Verification/AutonomousTrade/Renewal/Marrowstye/README.md) needs a paid salt delivery and space for a return shipment before taking a rabbit. Check access from the worker’s actual standing place when founding another business. The [production checklist](TRADE-ROUTE-RENEWAL.md#moving-a-business-into-the-playable-town) covers placement, ownership, saves, closures and observing repeat work.

**Marrowstye’s salt shortage.** A [direct sale at the scribe’s counter](../Verification/AutonomousTrade/Renewal/Marrowstye/Salt/README.md) can supply the rack when a departure fails. A visiting local trader and the player can compete for the same one-unit purchase. The [implementation notes](TRADE-ROUTE-RENEWAL.md#reusing-the-purchase-rule) cover the buyer’s budget, the worker’s shift and separate accounting for local and freight receipts.

**Engineering plan · 19 December 2026** · [Implementation and measured outcomes · 20 December](../Verification/AutonomousTrade/README.md)

[Start here](TRADE-ROUTE-HANDOFF.md) · [Game design](TRADE-ROUTE-DESIGN.md) · [Composable architecture](TRADE-ROUTE-COMPOSITION.md) · [Road Wardens](TRADE-ROUTE-WARDENS.md) · [Cargo upgrades](TRADE-ROUTE-CARGO.md) · [Measured routes](AUTONOMOUS-TRADE-ROUTES.md) · [84-iteration review](TRADE-ROUTE-84-REVIEW.md) · [Earlier findings](TRADE-ROUTE-REVIEW.md)

**First end-to-end goal.** The same named worker takes lamp oil from Sill to Quillhold and brings back ink while the player stays underground. The first future change is [a reproducible diagnostic](TRADE-ROUTE-HANDOFF.md#01--reproduce-generation-order-drift). The commerce and independent travel work converge on that circuit at iteration 22. The six-service network is a release candidate at 34, subject to its tests.

[Evidence](#evidence-and-limits) · [Code map](#where-to-build) · [Ownership](#state-and-ownership) · [Planning](#planning-the-road) · [Simulation](#advancing-the-world) · [Trade](#settling-a-shipment) · [52 iterations](#delivery-sequence) · [C01–C16](#cargo-upgrades-and-external-freight) · [W01–W16](#road-wardens) · [Verification](#verification-and-release)

| Milestone | Iterations | Observable outcome |
|---|---|---|
| [0 · Generation safety](#milestone-0--generation-safety) | 01–04 | Query the terrain without perturbing unrelated content. |
| [1 · Local commerce](#milestone-1--local-commerce) | 05–10 | A funded need can be filled once and real use can reopen it. |
| [2 · Independent travel](#milestone-2--independent-travel) | 11–16 | A persistent traveler moves while the player is absent. |
| [3 · First circuit](#milestone-3--first-circuit) | 17–22 | Sill and Quillhold trade repeatedly. |
| [4 · Adaptation and recovery](#milestone-4--adaptation-and-recovery) | 23–28 | A blocked road or missing worker produces a local response. |
| [5 · Six services](#milestone-5--six-services) | 29–34 | Seven settlements support concurrent activity and dependent orders. |
| [6 · Player businesses](#milestone-6--player-businesses) | 35–40 | Optional services and improvements can attract business. |
| [7 · People and news](#milestone-7--people-and-news) | 41–46 | Knowledge, culture and relationships affect actual choices. |
| [8 · Lasting geography](#milestone-8--lasting-geography) | 47–52 | Sustained traffic leaves evidence and can change future opportunities. |
| [Independent equipment work](#cargo-upgrades-and-external-freight) | C01–C16 | Local upgrades work before a merchant commissions freight. |
| [Independent patrol work](#road-wardens) | W01–W16 | A named guard serves a scheduled area with or without freight. A player or a group can fund a shift. |

Apply the [composition tests](TRADE-ROUTE-COMPOSITION.md#proof-of-composition) from the start. A later iteration expands a capability whose minimum safe behavior may already be required. For example, preserve custody from the first pickup and add theft and recovery later. Protect existing content, access, persistence and accounting in every iteration.

## Evidence and limits

The [survey](../../Tools/TradeRouteStudy/RouteStudy.cs) and [dispatch experiment](../../Tools/TradeRouteStudy/Dispatch.cs) run against gameplay code in a private copy of the [standalone runner](../../Tools/EditModeRunner/README.md). Run from the repository root.

```sh
Tools/TradeRouteStudy/run.sh
Tools/TradeRouteStudy/run.sh --controls
STUDY_SEEDS=1,10,16,20,64,1729 STUDY_MASKS=1 Tools/TradeRouteStudy/run.sh
```

Each invocation prints its own output directory. Preserve the seed list, project revision, local changes, runtime, generator policy, route definitions and runner options with later comparisons. The following runs used .NET 10.0.5 with local edits present at both revisions.

| Metric | [Original study at 5bb63daff](../Verification/TradeRouteStudy/dispatch.csv) | [Replay at a68d88cbc](../Verification/TradeRouteStudy/replay-a68d88cbc.csv) |
|---|---:|---:|
| Generated seeds × services × rounds | 32 × 6 × 6 | 32 × 6 × 6 |
| Completed round trips | 1,152 | 1,152 |
| Wages transferred, drams | 2,688 | 2,688 |
| Shortest to selected walks, one outward pass, steps | 44,721 → 45,802 | 44,721 → 45,754 |
| Exposed visits, shortest to selected | 5,230 → 30 | 5,301 → 30 |
| Selected walks with zero observed exposure | 185/192 | 185/192 |
| Sill–Quillhold median round trip, ticks | 6,950 | 6,910 |

Match by seed, service, endpoints and goods. Sixteen rows differed, including eleven Sill–Quillhold walks with changed length and ticks, and ten rows with changed short-path exposure. Five belong to both sets. The same seven approaches retained exposure. The [unused](../Verification/TradeRouteStudy/unused.csv), [finite](../Verification/TradeRouteStudy/finite.csv), [upkeep](../Verification/TradeRouteStudy/upkeep.csv) and [added currency](../Verification/TradeRouteStudy/upkeep-drams.txt) control outputs for seeds 64 and 1729 matched byte for byte. This is why a save needs the established way and its policy version. The comparison does not isolate any one code change.

**Proven in isolation.** Physical movement across actual chunk borders, stack transfers, alternate counter selection, conditional forwarding and conservation of participating wallets under the trial rules. The study used generated terrain at tick zero, one-unit loads, stationary bystanders, an imposed departure order, explicit supplier upkeep, a model of end use and no active player.

**Unproven.** Native seed parity, normal clock integration, living opponents, concurrent journeys, long-run income, save continuity, initial loading cost and memory. The runner patches hashing and stubs Unity APIs. Compare native invariants and establish separate native fixtures when editor work is available. Neither the replay nor this plan requires a running editor.

## Where to build

All new component names below are proposals. The linked files are existing integration points. Keep policy and tests in the gameplay layer. Presentation reads the resulting state. Add authored service definitions alongside the existing place data once the schema can validate all six.

| Existing foundation | Reuse | Work still required |
|---|---|---|
| [WorldMapAuthoring](../../Assets/Scripts/Gameplay/World/Map/WorldMapAuthoring.cs), [OverworldZoneManager](../../Assets/Scripts/Gameplay/World/Map/OverworldZoneManager.cs), [ZoneManager](../../Assets/Scripts/Gameplay/World/Map/ZoneManager.cs) | Place profiles, zone IDs, generated terrain, cache and unloading | Bounded pre-spawn survey, exact counter binding and protection of occupied or altered zones. |
| [SpreadFootpaths](../../Assets/Scripts/Gameplay/World/Generation/Builders/SpreadFootpaths.cs), [RecordedRoutesPart](../../Assets/Scripts/Gameplay/World/RecordedRoutesPart.cs) | Footpath conventions and a representation of observed waypoints | Store public roads independently of player route records. Project markers and wear only where allowed. |
| [LocalPorterPart](../../Assets/Scripts/Gameplay/AI/LocalPorterPart.cs), [TerrainNavigationWeight](../../Assets/Scripts/Gameplay/AI/TerrainNavigationWeight.cs), [GasNavigationWeight](../../Assets/Scripts/Gameplay/AI/GasNavigationWeight.cs), [FirmMirePart](../../Assets/Scripts/Gameplay/World/FirmMirePart.cs) | Clear steps, fit, sight, actor-specific danger and surface support | Extract shared checks where they assume the active zone. Preserve local job distance, day and employment limits. |
| [MovementSystem](../../Assets/Scripts/Gameplay/Turns/MovementSystem.cs), [Zone](../../Assets/Scripts/Gameplay/World/Map/Zone.cs), [WestBankFieldRun](../../Assets/Scripts/Gameplay/World/WestBankFieldRun.cs) | Checked moves, event vetoes, exact source and landing checks, entity transfer | Generalize the crossing for an independent worker. Nell's specific order and player transition remain intact. |
| [TurnManager](../../Assets/Scripts/Gameplay/Turns/TurnManager.cs), [WorldClock](../../Assets/Scripts/Gameplay/Turns/WorldClock.cs), [RestSystem](../../Assets/Scripts/Gameplay/Settlements/RestSystem.cs), [WorldMapTravelCostPart](../../Assets/Scripts/Gameplay/World/Map/WorldMapTravelCostPart.cs) | Saved ticks, calendar, normal time and large advances | One world schedule handles both normal turns and skipped time. Entry alone cannot advance trade. |
| [LocalPeople](../../Assets/Scripts/Gameplay/Conversations/LocalPeople.cs), [SaveSystem](../../Assets/Scripts/Gameplay/Save/SaveSystem.cs) | World-owned references, restore order and the entity graph | Keep one persistent reference per enrolled traveler. Derive a roster index from those references. LocalPeople owns a small authored cast and should keep that responsibility. |
| [WorldTravellers](../../Assets/Scripts/Gameplay/World/WorldTravellers.cs), [InputHandler](../../Assets/Scripts/Presentation/Input/InputHandler.cs), [GameBootstrap](../../Assets/Scripts/Presentation/Bootstrap/GameBootstrap.cs) | Arrival, initialization and active actor registration | Reconcile scheduled travelers before ambient entry encounters and input. Exclude route workers from ambient replacement or cleanup. |
| [LocalPorterLedgerPart](../../Assets/Scripts/Gameplay/AI/LocalPorterLedgerPart.cs), [LocalShipmentSponsorPart](../../Assets/Scripts/Gameplay/AI/LocalShipmentSponsorPart.cs), [receiver](../../Assets/Scripts/Gameplay/Economy/LocalShipmentReceiverPart.cs), [search](../../Assets/Scripts/Gameplay/AI/LocalShipmentSearchPart.cs) | Order identity, receipt checks, missing workers, exact body matching | Extend the pattern to multiple zones and an absent player. Reserve a worker against simultaneous local and distant employment. |
| [InventoryTransaction](../../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs), [InventoryTransferSnapshot](../../Assets/Scripts/Gameplay/Inventory/InventoryTransferSnapshot.cs), [TradeSystem](../../Assets/Scripts/Gameplay/Economy/TradeSystem.cs), [Tender](../../Assets/Scripts/Gameplay/Economy/Tender.cs), [BarterDeal](../../Assets/Scripts/Gameplay/Economy/BarterDeal.cs) | Stack and container handling, rollback, currency, eligibility, tender | Funded supply agreements, reservation checks for every competing trade path and durable receipts. |
| [Ledger](../../Assets/Scripts/Gameplay/Economy/Ledger.cs), [MarketReceipts](../../Assets/Scripts/Gameplay/Economy/MarketReceipts.cs) | Currency transfers outside inventory transactions and a bounded record of personal exchanges | Route non-trade fees through the ledger. Give NPC businesses their own receipts and preserve the player's notebook for personal dealings. |
| [MerchantStockService](../../Assets/Scripts/Gameplay/Economy/MerchantStockService.cs), [TraderRestockSystem](../../Assets/Scripts/Gameplay/Economy/TraderRestockSystem.cs), [EconomyUpkeep](../../Assets/Scripts/Gameplay/Economy/EconomyUpkeep.cs) | Staple floors, protected lots, busy stock and existing entry upkeep | Extract only due, explicitly budgeted trade work. Preserve the account review and ordinary shop behavior on player entry. |
| [RegionalValue](../../Assets/Scripts/Gameplay/Economy/RegionalValue.cs), [RegionalSituations](../../Assets/Scripts/Gameplay/World/RegionalSituations.cs), [PlaceDemandPart](../../Assets/Scripts/Gameplay/Economy/PlaceDemandPart.cs), [PlaceConsequences](../../Assets/Scripts/Gameplay/Settlements/PlaceConsequences.cs) | Local pricing context, active demands, site outcomes | Add ordinary business demand and bounded bids separately from authored player objectives and rewards. |
| [MerchantKitchenPart](../../Assets/Scripts/Gameplay/Economy/MerchantKitchenPart.cs), [CropRain](../../Assets/Scripts/Gameplay/Farming/CropRain.cs), [RegionalWeather](../../Assets/Scripts/Gameplay/World/RegionalWeather.cs) | Actual supplies, work opportunities and seasonal windows | Connect confirmed production and need to orders. A weather window alone produces no inventory. |
| [Self-preservation](../../Assets/Scripts/Gameplay/AI/AISelfPreservationPart.cs), [shade](../../Assets/Scripts/Gameplay/AI/AIMiddayShadePart.cs), [field medicine](../../Assets/Scripts/Gameplay/AI/FieldMedicinePart.cs), [guards](../../Assets/Scripts/Gameplay/AI/WorksiteGuardPart.cs) | Survival decisions, treatment checks and assignment patterns | Adapt home-bound and active-zone assumptions for travel. Escalate a real encounter to the supported combat rules. |
| [Fixed guard](../../Assets/Scripts/Gameplay/AI/Goals/GuardGoal.cs), [idle selection](../../Assets/Scripts/Gameplay/AI/Goals/BoredGoal.cs), [pursuit](../../Assets/Scripts/Gameplay/AI/Goals/KillGoal.cs), [tactical movement](../../Assets/Scripts/Gameplay/AI/CombatTacticsPart.cs) | Local posts, observed threats and movement on the defender's turn | Bind one duty across idle, target acquisition and child actions. Check the patrol boundary during pursuit and positioning. Keep escape possible. See [W01–W04](#local-duty-and-shifts). |
| [MerchantPickupSchedule](../../Assets/Scripts/Gameplay/Economy/MerchantPickupSchedule.cs), [ShelterSite](../../Assets/Scripts/Gameplay/Installations/ShelterSite.cs), [PorterMealCache](../../Assets/Scripts/Gameplay/Installations/PorterMealCache.cs), [FieldSiteCoverage](../../Assets/Scripts/Gameplay/Installations/FieldSiteCoverage.cs) | Authorized stops, schedules, offered supplies and coverage | Explicit intertown agreements, stay records and paid services. Preserve the local daily range and one-use permissions. |
| [ConcordCarriage](../../Assets/Scripts/Gameplay/Economy/ConcordCarriage.cs), [ConcordAccount](../../Assets/Scripts/Gameplay/Economy/ConcordAccount.cs), [TentRightOath](../../Assets/Scripts/Gameplay/Factions/TentRightOath.cs), [GroveLaw](../../Assets/Scripts/Gameplay/Factions/GroveLaw.cs) | Freight restrictions, liability examples, hospitality and attribution | Separate NPC principals, territorial checks and budgets. Player account and oath APIs have player-specific effects. |
| [Witnesses](../../Assets/Scripts/Gameplay/Economy/LocalShipmentReceiverPart.Witness.cs), [WorldRemarks](../../Assets/Scripts/Gameplay/World/WorldRemarks.cs), [HouseDramaRuntime](../../Assets/Scripts/Gameplay/HouseDrama/HouseDramaRuntime.cs), [PlayerReputation](../../Assets/Scripts/Gameplay/AI/PlayerReputation.cs) | Local testimony, ambient limits, story nodes and standing | Dated, deduplicated knowledge transfer with explicit evidence and actor credit. |

## State and ownership

Follow the [ownership map](TRADE-ROUTE-COMPOSITION.md#one-owner-for-each-fact). Separate the world's established paths, elapsed time and intertown obligations into `KnownRoadsPart`, `JourneyClockPart` and `ShipmentLedgerPart`. Put recurring dispatch on the sponsor, employment on the worker and walking progress on the traveler. The existing stock, inventory, health, story and site owners keep their state. A receipt may refer to the lot or its history. It cannot be opened as a second inventory.

| Record | Persistent data | Constraint |
|---|---|---|
| Service definition | Stable key and references to a road, dispatch window, supply, need and settlement terms per leg | Authored, versioned and validated. Bind exact entities at booking. Keep acceptance and floors on the relevant providers. |
| Established road | Shared road ID and version, standing squares, ordered bends and exact crossing pairs in each direction, fallback, last confirmed safety, terrain revisions | Independent of any service. An active trip retains its committed destination and route revision until explicitly diverted. |
| Dispatch and clock | Sponsor's recurring request, consumed occurrence, first eligible tick, next review and next due time, world clock's processed interval and any pending advance | Rebuild scheduling indexes. Never duplicate an order to schedule a review. |
| Carrier duty | Worker reference, employer, exclusive work interval through physical release, shared gear, party assignment and leg references | The worker keeps their own gear and identity. Exactly one location, primary duty and action authority. |
| Watch request and booking | Principal's schedule, common opening key and reviews, agreement's exact area revision, absolute windows, accepted assignments and qualifying service intervals | A one-off hire needs no recurrence. A future booking reserves worker time. The active duty belongs to the worker. Coverage is derived. |
| Watch funds | Assignment, actual payer grants, shares, wage cap, receipts and unsettled liabilities | Use one direct balance or one set of pooled balances. Keep these outside freight escrow. [Funding example](TRADE-ROUTE-WARDENS.md#pay-and-shared-funds) |
| Order and legs | Buyer, seller, tender, escrow, reservations, quantity, constraints, wage, deadline, required visits, diversion authority, expense cap, return terms, dependencies and liability | One commitment per allocation of demand. A circuit may have separately settled outward and return legs. |
| Journey | Attempt ID, route revision, visit cursor, offscreen energy or debt, decision state, last safe point, retry time, reason for delay | Read position from the physical owner. Never infer arrival from elapsed distance alone. |
| Receipt and incident | Order, leg, obligation, beneficiary, committed operation, item identities or stack lineage, wallet changes, tick, place, witnesses, custody, search and resolution | One receipt per obligation. Retrying an attempt cannot pay the same obligation again. |
| External equipment and space | Live host, fitted module versions and mass, support references, separate owner grants, duty, lot and reserved space per leg, incident references | See [cargo ownership](TRADE-ROUTE-CARGO.md#where-the-behavior-lives). Inventory or cell owns position. Capacity and plans are derived. An installation, lease and shipment cannot each own a copy of the load. |
| Knowledge and wear | Event ID, observer, observation date, original source, correction link, confidence, delivery date, location visibility, committed passage, road revision, compact counts and last use | Store observable facts separately from simulation truth. Bound history and retire resolved detail. |

Separate the state machines. A service can be suspended while its worker is still walking home. A signed delivery can stand while the worker is missing on the return leg.

- **Service** moves from surveying to ready, waiting for supply, funding, worker or safety, or suspended. The next due time and the reason are always inspectable.
- **Order** moves from requested to reserved, collected, received and settled. A temporary pickup failure rolls back only the attempt. Retain claims until the agreed deadline. Cancellation or expiry before collection releases only this order's unused stock, demand, leg space and funding. Refund once. The [duty keeps the worker and shared equipment](TRADE-ROUTE-COMPOSITION.md#shared-commitments) through remaining obligations and safe return or explicit release. After pickup, require return, authorized reassignment, recovery or an explicit loss before closing liability.
- **Worker** moves from available to loading, outward, at counter, returning and home. Waiting, retreat, care, search and death interrupt that sequence. A dead actor cannot be reactivated by a timer.
- **Warden** reports for duty, checks in, patrols or responds, hands over and returns. A funded appointment can outlast the guard's ability to serve. The post can be vacant while the interrupted duty or a wage claim remains open.

### Save and Continue

Follow the existing world part and save graph pattern. Save logical IDs and references through the serializer. Rebuild indexes, transient claims and event queues from persistent records. Preserve progress within a step, retry deadlines, reservations, claim owners, the last processed tick and the last committed operation. Save only at completed action boundaries. Defer an autosave requested in the middle of a transfer until commit or rollback.

Current `SaveSystem` accepts formats 8 and 9. A cached zone with an upper layout selects 9. Exercise both formats. A detached road survey must leave the choice unchanged. Version the new owners' payloads and test a save predating them. If a format change is necessary, implement and test a reader migration before enabling it. A compatible old save with no network stays opt-in. On enrollment, survey current terrain, respect existing ownership and begin at the current tick. No backdated wages, invented trips or changes to known places.

Restore entity cells, world references and calendar first. Resolve assignments and reservations before any entry event can spawn or stock the same entities. Validate one location per worker and cargo lot before enabling either movement authority or player input. Revalidate future steps on generator or content changes. Hold incompatible records for recovery with a diagnostic. Never regenerate the original cargo to repair a missing reference. Restore [physical connections and outstanding custody](TRADE-ROUTE-CARGO.md#persistence-and-zone-retention) before recomputing mass and the applied hauling penalty. An interrupted refit resumes from its committed state.

From the first saved receipt, identify which obligations, recovery work or undelivered reports still need it. Retain unpaid liabilities and live references. Compact closed history only when durable evidence still rejects an old action without blocking a legitimate late one. Preserve gaps in a settled sequence. Keep retired identities unavailable for reuse. Compare against a run with all detail retained at 52.

## Planning the road

### Bound generation before committing traffic

1. Start from a world with the seed, calendar, authored places and exploration policy resolved. Run before the first actionable player turn. Order candidates by stable authored service and post keys and coordinates. Runtime entity IDs can depend on creation order. Use a dedicated, versioned seed stream for dispatch offsets and tie breaks. Keep simulation randomness independent from names, decorations and dialogue.
2. Use the real zone for any existing or modified place. For the first prototype generate only the bounded candidate region on an isolated world, then compare it against canonical generation. `OverworldZoneManager.CreateDetached(factory, seed, true)` enables exploration. Its two-argument overload defaults to a different policy. Audit static registries, cached zones, random streams and attach callbacks before treating any preview as read-only.
3. For production, prefer small read-only terrain and crossing summaries for untouched intermediate chunks. Bind trading posts, staff, starting items and any occupied segment to real world entities before making commitments. A detached survey contributes geometry alone. Verify summary parity against a real chunk before entering it. A mismatch triggers a local replan or a hold.
4. Prevent unload while a zone holds a trading post, worker, consequential change, upgraded cargo host, abandoned support, dropped commercial lot, wreck or paid storage obligation that depends on it. Retain the smallest set of affected zones first and track the reason for each. Release when safely resolved or durably transferred. Measure pressure before introducing compact offscreen storage. Require round trips for all references. Ordinary surveyed chunks can be released.
5. Compare a new game with trade disabled and enabled. Tie generation choices to stable keys such as world seed, authored place, role, slot, occurrence and purpose. Require the same unrelated POIs, settlements, inventories, starting equipment and discovery state. Compare generated IDs separately. Preserve live IDs and existing save references. A preview consumes no live IDs and fires no player entry, rumor, quest or account triggers.

### Find one connected walk

Use the [tested candidate corridors](../../Tools/TradeRouteStudy/RouteStudy.cs) as a first search bound. Each includes the two towns and an authored sequence of intervening chunks. Add one ring of cardinal neighbors and exclude unrelated POIs. The Sill–Gantry definition must explicitly select the provisioner for oil. The survey's farmer was a different candidate.

- Address a position by zone, X, Y and `WalkLevel`. Search actual 80 × 25 cells using cardinal moves through [StepDestination](../../Assets/Scripts/Gameplay/World/Map/Zone.UpperLevel.cs). Start with supported ground crossings only. Reject foundations and unsupported changes of floor. Link corresponding edges via [GetArrivalPosition](../../Assets/Scripts/Gameplay/World/ZoneTransitionSystem.cs). Reject blocked, excluded or unauthorized landings. Validate a contiguous path between entry and exit inside each chunk. Two open borders can be separated by an impassable river.
- Evaluate the loaded worker, gear, cargo, hazards, terrain and post access on both legs. Reject an impossible step before scoring. Exclude a confirmed immediate threat at dispatch. For comparison, preserve the study's Dijkstra baseline of `steps + 40 × exposed visits + 6 × crossings + perimeter visits`. Exposure used hostile sight out to eight cells, including counters. These are search preferences, never tick charges.
- For [external freight](TRADE-ROUTE-CARGO.md#planning-and-moving-connected-loads), include the actor, trailing load, grip, previous direction, clearances and connection in the movement state. Check each occupied square, terrain rating and permission. Plan parking, a legal turnaround and a separate departure with the return configuration. A foot path is a search hint. The [recorded border turns](TRADE-ROUTE-REVIEW.md#crossing-evidence) are regression cases.
- Rank qualifying destinations before any reservation. Wellmeet's quartermaster needs ordinary pale salt, barter eligibility, a valid approach and consent. After commitment a change of shop requires release and a fresh agreement. A safer building cannot inherit another buyer's money.
- Try a fallback that removes the main vulnerable crossing or approach from the search. Preserve required visit occurrences in order. Bind permitted crossings, maximum extra cost and refusal behavior at booking. Require new consent to exceed those terms. Record exactly which segments are shared. If neither path exists, suspend with a reason and schedule a review on changed conditions. Do not carve a straight passage, bypass a lock or teleport cargo.
- Record bends, border pairs, distances, safe stops and the route's terrain revision. A local blockage first tries a bounded reconnect ahead, then the known alternate, then a fresh survey of affected segments. Protect against pathological retries with a work limit and a later due tick.
- Use current observation, remembered hazards and delivered reports after world creation. A revision means the cached step needs validation. It does not give the trader remote knowledge of a murderer or item. Let a scout check an observed or reported shortcut even if the usual road still works. Track estimated time separately from risk. Initially require two successful loaded checks and a 10% time saving at comparable safety, or a verified material safety improvement, before moving the usual road. Tune these values from results.

### Establish the opening state

Give a viable service a usual road even when today's order cannot be filled. Choose a deterministic spread of departure windows and a small number of already traveling workers. For an underway start, reserve the buyer's actual funds, collect an explicitly budgeted unit and advance only a validated prefix before the first receipt. Bind it to the first day's funded opportunity, even if the normal offset lies ahead. Save that consumed occurrence, validated position, cursor, remaining action cost, deadline and next eligible departure together. Returning before the offset grants no second trip. Never move the global clock backward, simulate unbooked prior sales, conceal injuries or bypass occupied ground. Fall back to the real loading point if the prefix cannot be safely established. Reuse the same booking at the loading point or explicitly unwind it. No second withdrawal. An opening patrol likewise occupies one funded slot. Keep earlier wear cosmetic and ineligible as proof of travel or repairs.

For the first tuning pass, give each service one possible departure per 12,000-tick day and spread the six windows using saved seed offsets. This permits concurrent travel, unlike the serial benchmark. A window admits at most one funded circuit. A worker still away misses it. Review a held order when its blocker changes or at the next window. Set the first overdue threshold at the planned leg duration plus one quarter-day of grace. Test whether a merchant can give a useful date before promising tighter schedules.

## Advancing the world

### One timeline

Use saved world ticks and calendar helpers for days and bands. `TurnManager.Tick()` distributes energy. `AdvanceClock` can move many ticks during rest or map travel without allocating turns. `WorldClock.NotifyPlayerTurnEnd` and player entry callbacks cannot cover all of these cases.

1. Add one world-owned scheduler that receives elapsed intervals from both paths at a safe point outside actor enumeration. Its saved watermark covers the interval `(lastProcessedTick, targetTick]`. Repeating a tick does nothing. Stop at each due boundary before applying later changes, or provide the same state and time at that boundary. Reading the final tick after a rest can incorrectly expire a repair before a worker reaches it. [Clock advancement](../../Assets/Scripts/Gameplay/Turns/TurnManager.cs#L269) currently reconciles active patches at the target. Order that reconciliation with the due events. Earlier actions need the due tick throughout their reads. Processing must never call `AdvanceClock` recursively.
2. At each due tick, reconcile time-sensitive conditions and committed changes, then resolve existing arrivals, use and production, then consider new reservations. Break ties by stable priority, waiting age, service ID, worker ID and operation sequence. Resolve environment changes once per affected interval, separately from each eligible actor’s status and action opportunities. A retry must move forward in time. Preserve normal active actor priority for tactical actions.
3. In an active zone let the worker's duty respond to ordinary idle work through `AIBoredEvent` and spend normal energy. The scheduler wakes due owners and skips movement already owned by that actor. Read obligations from the ledger. A conversation, grapple, combat turn or sleep can postpone work.
4. Offscreen, charge the same action costs against the same actor's remaining energy. Re-evaluate footing, speed, status, pack, stopping and handling costs. Hand active-zone NPC work to the distant resolver only for the skipped interval. Keep the player under player control. A successfully admitted rest or departure closes player service before time advances. Preserve eligibility on veto. An NPC stay schedules a wake event without jumping world time. Restore the remaining energy before ordinary turns resume.
5. After an active crossing, capture energy or debt after `EndTurn` and before `RemoveEntity`. Also transfer authority when the player leaves the worker behind, a worker enters active play, time skips or the game resumes. Carry forward decision state and the last completed action. Drain earlier due work, register exactly one owner and run ordinary entry effects once before input. [InputHandler](../../Assets/Scripts/Presentation/Input/InputHandler.cs) currently requests autosave before economy upkeep. Checkpoint after entry completes or persist a pending entry operation that can safely be retried.

### Crossing, concurrency and cost

For a watch, accrue qualified work up to each boundary using the prior state. Close the ending interval before admitting a successor at that tick. Recheck a physically present relief after committed movement and before relying on it. A same-tick observation or booking supplies no extra action. Preserve the [difference between service and response](TRADE-ROUTE-WARDENS.md#time-handover-and-actual-service) during skipped time. Coalesce redundant unbooked reviews only when equivalent. Never skip a funded boundary, shift gap or incident.

Resolve simultaneous work intents before either eligible actor can consume a contested resource. [Equal energy and speed currently favor insertion order](../../Assets/Scripts/Gameplay/Turns/TurnManager.cs#L557). Compare only eligible work using the shared priority and age rule, then give the winner a single-action claim. The actor must still have a turn. Release and reconsider if preempted. Preserve ordinary player and combat priority. Compare identical outcomes under equivalent inputs and legal consequences when intervention changes the inputs.

For a lone traveler within a chunk use `MovementSystem.TryMoveChecked` with current-choice revalidation. Across a boundary claim the precise destination for this action, verify both cells, actor, load and authorization, fire `BeforeMove` and revalidate after callbacks. Preflight full admission before [transfer](../../Assets/Scripts/Gameplay/World/Map/Zone.cs#L326). Simply adding the actor back cannot undo [removal callbacks](../../Assets/Scripts/Gameplay/World/Map/Zone.cs#L572). Update the brain's zone, event effects, actor registration, position and energy once. If blocked, stay on the source square with the same cargo. A post-move death leaves the result on the actual destination side.

Keep [one action result](TRADE-ROUTE-COMPOSITION.md#competing-for-a-step-or-a-purchase) for active and absent work. [Checked movement](../../Assets/Scripts/Gameplay/Turns/MovementSystem.cs#L62) exposes only displacement. Distinguish unpaid refusal, paid effort without movement and successful relocation. Track actual cell and floor, action identity, due tick, base cost, maximum eligible [footing surcharge](../../Assets/Scripts/Gameplay/Turns/TurnManager.cs#L436), remaining energy and committed consequences. An active turn already charged by `EndTurn` pays nothing extra.

For connected equipment use [coherent movement](TRADE-ROUTE-CARGO.md#planning-and-moving-connected-loads) locally and across borders. Claim all destination cells for the action and validate actual placement for each body after vetoes. Restrict collapsed maneuvers to interaction-free intermediate ground until real intermediate actions are supported. Publish complete placement before observers. Resolve a later shove, injury or break at the committed location. Keep the existing specialized rig behavior separate. Preserve leases while releasing transient movement claims.

A crossing claim expires after one action and is released on failure. Yield to an occupied tile. For opposing traffic, send one worker to a verified waiting square according to waiting age and a stable tie break. If neither can yield, backtrack or reschedule. Keep distinct loads apart. Only a validated support may share its box’s cell. Never swap through the player or reserve an entire road. Start with one carrier per line and one journey per worker. Limit simultaneous approaches at shared loading posts.

For the first implementation, walk every relevant step. Optimize only after parity tests. Batch a clear segment up to the earliest next hazard, weather or status change, crossing, encounter, appointment, site action or observer boundary. If a cell can cause an effect, resolve it. Advance due events chronologically in bounded batches. Persist any unfinished interval. Finish dependent work before exposing a shop, player action or autosave. Collapse missed *opportunities* for a blocked order into one review. Never manufacture a backlog of successful deliveries after a long rest.

For offscreen danger start conservatively. Hold or retreat at a confirmed threat. To resolve a fight later, advance a bounded local encounter using the real participants, gear, effects and combat rules. If a required behavior depends on an active player context, keep the unresolved risk and seek another path. Do not roll a replacement corpse or silently remove an opponent. Only enable the corresponding threat type when the absent-player test passes.

From the first offscreen effect, separate simulation facts, local witnesses and presentation. [CombatView](../../Assets/Scripts/Gameplay/Events/MessageLog.cs#L126) cannot alone establish a player audience in an absent zone. Check sight, hearing, audience and delivery before publishing immediate or deferred results to logs, sounds, effects, maps, announcements and rosters. Include the post-commit tool gestures on [sled fitting](../../Assets/Scripts/Gameplay/Items/CargoSledPart.cs#L114) and [storage](../../Assets/Scripts/Gameplay/Inventory/Commands/Disposition/PutInContainerCommand.cs#L203) in the audience check. Keep internal diagnostics and cause attribution intact. A missed check-in supplies no evidence of death.

## Settling a shipment

### Reserve once and settle once

Calculate saleable quantity from eligible ordinary units less protected local stock and exclusive commitments. Exclude special or reserved units before considering splits and merges. Count each exclusion once. Deduct usable stock and unique committed inbound quantities from the buyer’s target. One booking seen in a reservation, invoice and pack still counts once. Keep inbound room separate from local production priority. For a forwarding job accept only the quantity actually received against the upstream order.

Apply current retail protections and source eligibility. Count protected units toward overlapping floors once. Project demand without invoking [mutating reads](../../Assets/Scripts/Gameplay/Economy/PlaceDemandPart.cs#L56). Let the owner reconcile at the due event. A missing site remains missing during inspection. Classify a callback-dependent term as conditional. Run [eventful vetoes](../../Assets/Scripts/Gameplay/Economy/TradeSystem.cs#L498) only after claiming participants. Recheck pure facts at commit.

For staggered windows, preserve the first eligible time of deferred work through retries, funding gaps and Continue. At each new opportunity let the scarce resource's owner consider pending eligible work. In the recurring scarcity fixture, prioritize the oldest feasible unserved request before admitting another repeat of an already served job. Bound waiting, report impossible jobs and retry on relevant change. Honor existing commitments and explicit deadlines. No speculative reservation of future income.

| Moment | Atomic work | If the operation fails |
|---|---|---|
| Offer | Read the post, stock, demand, space, worker, capacity, permission, legal terms, supported tender, price and route. Quote the complete costs including all modifiers. | Explain the refusal. No mutations or claims during preview. |
| Booking | Revalidate the quoted participants. Isolate the promised quantity, reserve goods and demand, claim duty and any agreed equipment, entry slots and payload room, then debit the payer into saved escrow. | Roll back all partial changes. A stale quote needs fresh consent. |
| Pickup | Require the agreed living worker beside the supplier. Verify the actual receiving pack or authorized box and support. Transfer the exact units, convert allocated space to occupied space and bind each lot to its leg. Check weight and entry limits again. | Undo this attempt while preserving independent physical changes. Retry a temporary failure. Cancellation releases only the unused allocation and refunds its unearned share once. |
| Receipt | Recheck adjacency, living receiver, hostility, access, consent, capacity, item condition, posted terms, stock leases and outstanding obligation. Transfer goods and commit the receipt, escrow reduction and deferred credits together. | Keep the lot in its actual holder. Seek care, retry, renegotiate or return. Do not pay for a failed handoff. |
| Swap | Commit both goods movements together with Wellmeet's agreed counter. Mark ownership of the salt as Tally's while it travels in the carrier’s pack or authorized box. Pay the round-trip wage on return to Tally. | Undo both proposed transfers on failure, preserving independent custody changes. After commit a lost salt shipment is a new incident. The accepted ration remains in Wellmeet. |
| Return or loss | Return real goods or record the actual final custodian, body, theft, destruction or unresolved loss. Settle or refund remaining escrow under its terms. | Keep disputed obligations inspectable. A later recovery references the original loss and any paid guarantee. |

Use transaction snapshots, stock leases and deferred transfers. Include reservations and receipts in rollback. Emit remarks, diagnostics and dependent work only after successful commit. A callback can kill an actor, invalidate an offer or move an item. Recheck after vetoable actions. Key the receipt by order, leg and obligation, adding the beneficiary for distinct shares. A distinct payment or partial fulfillment requires an explicitly allocated obligation. The attempt ID is diagnostic. Replaying a completed step returns its receipt. Stack merging may retire an item ID, so trace accepted quantities and successor stacks instead of relying on one object reference forever.

- [Account for pending uses](TRADE-ROUTE-COMPOSITION.md#competing-uses-within-an-action) under the caller's transaction. An owner must aggregate or reject overlapping provisional uses of a grant, purse, slot, interval, lot, room or receipt. Independent callers and nested callers face the same limit. Validate the combined result before deferred writes.
- [Reconcile forced custody changes](TRADE-ROUTE-COMPOSITION.md#forced-changes-during-a-transfer) before ordinary undo. A spill uses committed contents. Independently relocated quantities cannot appear in the old inventory too. Hold unresolved survivors in a durable reachable place. Refuse unsupported combinations.
- If an already earned credit or refund cannot be accepted, retain one named liability under the settlement key. Keep it out of available money and collect it once. A failed receipt earns nothing. Do not use a second debit to repair a failed credit.

Follow [the shared action sequence](TRADE-ROUTE-COMPOSITION.md#one-action-from-offer-to-receipt). Reuse the escrow pattern in [MerchantPickupPart.Reserve](../../Assets/Scripts/Gameplay/Economy/MerchantPickupPart.cs). A payer's spendable balance falls at booking. Never debit it again at receipt. Price and settle using the true principals. Reuse transfer and tender rules. Exclude player standing, receipts, place rewards and debt review from NPC business. Preserve existing player collection and local payment triggers. At the trade window, pickup, barter, scheduled work, project hand-in and shop upkeep, consult the same physical reservations. A worker's wages, free goods and reserved cargo are separate.

For [equipment selection](TRADE-ROUTE-CARGO.md#autonomous-freight), compare costs before accepting work. An estimate cannot reserve even one pound. Attach compatible obligations to one duty only under agreed terms. Allocate the shared expense once. Each lot retains its title, custody, deadline, funding, original receipt key and cancellation rules. Recheck reservations, return gear and alternative routes on changes. A failed delivery cannot unwind a settled neighboring order.

For retail upkeep, include a payer’s refundable escrow when checking the top-up floor. The payer cannot spend that escrow. A 100-dram account that reserves 12 has 88 available. Upkeep followed by a refund must leave 100. Keep paid workers outside merchant restock unless they independently qualify. Never turn a departure into automatic replacement stock. Record any legitimate external grant explicitly.

### Make the accounts testable

- **Physical units.** Opening goods plus documented production and external receipts equal closing holdings plus recorded use, transformation, destruction and external transfers. Include in-flight, ground, stolen, stored and dropped goods. A reservation changes availability only.
- **Drams.** Sum spendable balances plus each outstanding escrow and unpaid collection balance exactly once. Reconcile opening funds, explicit external flows and closing funds. Wages and internal transfers sum to zero. Distinguish retail upkeep and newly created money in every run.
- **Shared protection.** Keep the original six-service comparison free of watch spending. In the paired run account for each contributor's actual share once, independent of how many shipments cross the section. A player contribution requires explicit terms. A player-free run draws only on authorized NPC budgets.
- **Service.** Count attempted, delivered, delayed, refused, returned, lost and recovered units by reason. Track time in transit, time waiting, days of cash remaining at the current rate and the age of the oldest affordable order. A full shelf, exhausted supplier and insolvent buyer are different failures.
- **Player protections.** A route-only run changes no player wallet, debt, reputation, oath, concern, XP, discovery or player-only special lot. Verify both the unlit and restored Quillhold desk cases against [the existing condition](../../Assets/Scripts/Gameplay/Settlements/QuillholdDeskLighting.cs).

### A six-service accounting check

Complete each service once with trial terms, before production, shop upkeep or other spending. Use [the item blueprints](../../Assets/Resources/Content/Blueprints/Objects.json), including inherited commerce values. The following deltas are calculated expectations for that fixture.

| Party | Drams from one round | Reason |
|---|---:|---|
| Sill | +7 | Two oils at 6 each and meat at 7, less 12 for delivered ink. |
| Quillhold | +2 | Ink earns 10. Delivered oil costs 8. |
| Cinderhold | +8 | One spike. |
| Gantry | −18 | Delivered spike costs 10 and delivered oil costs 8. |
| Tally | +1 | Salt earns 12. Delivered meat costs 9 and the swap costs 2 in wages. |
| Wellmeet | 0 | A ration exchanged for salt. |
| Marrowstye | −14 | Salt costs 12 plus delivery. |
| Six carriers | +14 | Seven two-dram payments, including the separate ink return. |
| **All participants** | **0** | Every credit has a payer. |

Run a second fixture with paying customers, production inputs and wage spending. Gantry must earn at least 18 drams per full round and Intake at least 14 before other expenses, or slow their orders. Trace those payments back to finite client funds. Test removing the repair buyer, then restoring paid work. Reject a model that stays solvent only by moving the deficit into an unseen customer pool.

## Delivery sequence

Use the [three-track roadmap](TRADE-ROUTE-ROADMAP.md) to choose the next demonstration, see the first point where another track is needed and match each service to its archived evidence. The iteration tables below own the detailed scope and acceptance checks.

Use the ID in the first column for work records and test evidence. A row is one small outcome. Split a larger row into substeps when useful. Run the [iteration cycle](TRADE-ROUTE-HANDOFF.md#how-to-close-one-iteration) every time. Each milestone ends with independent integration review. Every capability needs a meaningful alternative, a second use and a cross-system consequence. A test fixture can demonstrate a second use before another service ships.

The following sequence replaces the older seven phases. Historical findings and study data still refer to their original phase numbers. The tests and thresholds here are proposed acceptance criteria.

**Keep each change small.** Choose one behavior with a control and one failure case. Split 08 by conflicting resource, 15 by time source, 21 by commodity, C14 by interruption and W08 by settlement outcome. Keep one parent ID and its entire exit. Record a fixture, integrated proof and release decision separately. Fix the first divergent event before expanding a failing case.

**Cargo equipment.** The [16 cargo steps](#cargo-upgrades-and-external-freight) run alongside the 52 trade iterations. C01–C11 can proceed independently of trade, in the order listed. C12 needs the paid receipt in 19. C13–C14 qualify the complete walk. C15 needs recovery in 28 and gates autonomous external freight. C16 follows the C15 verdict and workshop services in 38. A local fixture can exercise provider choice after the local proofs and 38. Keep every foot milestone independently testable.

**Road Wardens.** The [16 patrol steps](#road-wardens) share travel, employment, finance and recovery work. Use local controls at W01–W04 and manually supplied calendar intervals at W05–W10. Repeat boundary and payment proofs on the actual scheduler at W11. W06 joins trade at 12, W11 at 16, W12 at 26 and W13 at 28. W15 compares against the independent network at 34. W16 adds optional provider and relief work after 46. Keep 01 first for trade, C01 first for equipment and W01 first if specifically assigned patrols.

### Milestone 0 · Generation safety

| ID | Small change | Proof before moving on |
|---|---|---|
| 01 | Turn the [seed-64 comparison](TRADE-ROUTE-HANDOFF.md#01--reproduce-generation-order-drift) into an isolated diagnostic. | Reproduce both baselines. Repeat each divergent perturbation independently. Detect an equal-count payload change. Keep unstable results open. Record repeatable drift or demonstrated parity before repair. |
| 02 | Separate generation choices from allocation order, beginning with affected shop selections. | The comparisons from 01 now agree on gameplay content. Old identities, saved selections and live ownership remain intact. |
| 03 | Isolate read-only terrain inspection. Keep actor and post binding out of the preview. | Reverse candidate requests, inspect a previously untouched town and compare an unrelated third shop. No live IDs consumed, zones attached, discoveries made, entry actions fired or upper layouts cached by the survey. |
| 04 | Capture feature-off cost, persistence and geometry baselines. | Record startup, retained zones, allocations, save size and restore time. Compare both wire formats. Include an impassable map and a walk with no buyer. |

**Milestone proof.** Retain the study’s 32 seeds and account for all 192 service and seed combinations, including exposed approaches and unavailable posts. At 04 use the study's geometry as a control. The independent walker begins at 11. Reverse request order. Compare detached and canonical legal landings, connectivity, hazards and save format under the same exploration policy. Use measured costs to choose how many zones to retain. Repeat the unrelated-shop comparison with one and six bound services when those exist.

### Milestone 1 · Local commerce

| ID | Small change | Proof before moving on |
|---|---|---|
| 05 | Query saleable surplus through stock owners. Subtract each exclusion once. | Special goods, player commitments and local floors stay protected. Two buyers can see one free oil without taking it. Repeated preview fires no item trade callback. |
| 06 | Add an explicit one-time opening allocation to a selected business. | Sill can supply one additional oil for the first circuit with three still accessible. Reload, entry and repeated inspection create no second allocation. |
| 07 | Expose one real job's unmet need, room and compatible alternatives. | A valid reagent fills one opening. A contaminated one fails. Read a fixture inbound commitment until 08 can book one. It reduces room once and leaves the smith free to work with available ore. Decline repeatedly at an expired, full or missing site. No fulfilment, new site or saved change. |
| 08 | Reserve stock, demand, eligible duty and money in one agreement. Integrate retail restock and refund. | One winner for the last unit. A temporary failure preserves the booking. Expiry refunds once. The review's 100-dram cancellation ends at 100 around ticks 300 and 301. A paid worker's two drams stay two. Compare nested and independent claims, reversed order and outer rollback. |
| 09 | Separate NPC prices, consent and settlement from player-only consequences. | Direct NPC purchase succeeds with actual tender. The same job with the player absent, loved or hated preserves terms, concerns, notebook, XP and standing. A [reentrant callback](../../Assets/Tests/EditMode/Gameplay/Inventory/GameAuditAcquisitionAdversarialTests.cs#L140) cannot buy the claimed lot. |
| 10 | Connect a local receipt to an actual productive action and recurring need. | A smith can use the received unit on a later blade. A mixed shelf respects material priority. A stalled idle attempt consumes nothing. An ordinary counter fallback can still use eligible free stock. |

**Milestone proof.** Run this locally, with no road or scheduler. Compare direct sale and local pickup. Check that competing suppliers cannot sell the same committed unit twice and that a later production action can reopen demand.

At 05 record the existing [Quillhold regression baseline](../../Assets/Tests/EditMode/Gameplay/Economy/QuillholdConsignmentTests.cs#L76). Tick 1,210 after a start at 10 is 1,200 ticks later. [Special rotation](../../Assets/Scripts/Gameplay/Economy/MerchantStockService.cs#L520) uses `WorldClock.DayLengthTicks`, currently 12,000. Test just before and exactly at the due time. Keep staple cooldown separate. Repeat at 19.

At 10 test [ordinary forge fallback](../../Assets/Tests/EditMode/Gameplay/Economy/WorkshopQuenchMaterialTests.cs#L157) and a time-limited physical-forge requirement separately. Try idle work, standing pickup, entry and opening trade in different orders at one due tick. Record which action consumed the unit once. A distant promise leaves unrelated local work available. Repeat after Continue.

### Milestone 2 · Independent travel

| ID | Small change | Proof before moving on |
|---|---|---|
| 11 | Plan one unladen trip between candidate standing squares. Separate walk selection from trade. | A searcher can use the result. Reject an invalid landing, a disconnected pair of borders, an unsupported upper path and a confirmed immediate danger. |
| 12 | Bind a persistent itinerary, required visit occurrences and an exclusive duty. | Repeated visits survive Continue in order. Local and distant work exclude each other in either order through actual release, including approach, care and safe return. |
| 13 | Cross one ground boundary on the worker's own action. | Veto a move or occupy the landing mid-action. The actor and possessions stay on one side. A successful crossing charges movement and landing effects once. Rejected admission preserves grip, noise, registration and observer state. |
| 14 | Transfer action ownership on worker or player departure, arrival and Continue. | Leave and re-enter with 900 energy, then with footing debt. Preserve both and deterministic decision state. No second turn on registration. |
| 15 | Advance due work through normal ticks, rest and world-map travel. | Partition an elapsed interval around dawn and temporary repair expiry. Equivalent inputs produce the same actions. Immediate Continue at entry agrees with playing on. No player autopilot or recursive advance. |
| 16 | Advance supported offscreen status and terrain effects on their own clocks. | Two waiting travelers, one bleeding, share one temporary cloud. Neither frozen effects nor double environmental updates occur. Unsupported encounters remain unresolved safely. |

**Milestone proof.** Follow an empty traveler from Sill to Quillhold. Meet the same traveler after leaving halfway, walking ahead or spending the entire trip underground. Compare positions, energy, elapsed time, injury and possessions. Keep the first path safe even though alternate-road selection comes later. By 12 persist the confirmed walk, version, home and worker reference. Include an off switch before the first live enrollment.

By 15 reverse registration of two equally ready workers seeking one landing. Repeat after reentry and Continue. Compare winner, energy, footing and effects. Distinguish a blocked attempt that consumed energy from refusal before acting. Insert an intervening player or hostile and verify lawful revalidation. By 16 confirm an unseen consequence cannot reach the player's saved log or map. Repeat with real combat at 26.

### Milestone 3 · First circuit

| ID | Small change | Proof before moving on |
|---|---|---|
| 17 | Quote one affordable delivery from Sill for an ordinary Quillhold lamp job. Bind the proposed worker and test the loaded walk out and a legal return. | One eligible request exists while the player stays away. Repeat declined quotes with the 05–09 purity checks. No claim, callback, reconciliation or debit. Distinguish full storage, a dead receiver, missing funds and a crossing that works only when empty. |
| 18 | Revalidate and book the exact duty, route, stock, demand and money together. Pick up the isolated unit in a second action. | A stale quote takes nothing. Continue between booking and pickup. Stock leaves once. A failed pickup, split, drop or death preserves the actual lot or an unresolved loss for recovery. Race a nested claim and roll back after a callback moves a lot. |
| 19 | Settle delivery at the scribe with one receipt and one wage. | Save around pickup, crossing and handoff. Duplicate execution has no effect. Player lamp restoration remains available before completion and permanent afterward. This unlocks C12 once local equipment passes C11. Collect an earned balance once after wallet overflow or payee death. |
| 20 | Check the return with the ink load and bind its separate funded order to the journey. | Pay the second obligation only at Sill. Cancel ink and race a second employer. Preserve the oil receipt, occupied worker and legal empty return. |
| 21 | Establish recurring paid supply and use independently for oil and ink. | The same worker completes circuits without visits for 30 simulated days. Both products have genuine consumption, paid replacement and delivery in the last quarter. Explain unmet demand. Stop unused or unfunded work and resume after real income. |
| 22 | Establish the road and an underway departure before the first player turn. | A visible turn, named carrier, next stop and committed load agree. After seven days away inspect an authorized dated receipt at the counter. Hold safely on an unsupported obstruction. No double withdrawal, forced spawn or unearned knowledge. Continue before the first window and return early. One opportunity spent. |

**At 20.** Check lit and unlit desks with three and four vials before and after player entry. Preserve the [lit-desk floor of three](../../Assets/Resources/Content/Data/PlaceConditions.json#L227) and the ordinary minimum of one. With three vials at a lit desk, export none. With four, export at most one eligible unit. Exclude visit grants from commercial supply. Recheck a canceled booking after Continue.

**At 21, per commodity.** First consume one delivery at a paying job. Then produce one replacement from costed inputs with an eligible worker and facility. Next fund a second order from traceable income. Finally measure recurrence through the last quarter. [Oil straining](../../Assets/Scripts/Gameplay/World/OilStrainingPart.cs#L87) is player-only and the [botanical desk](../../Assets/Scripts/Gameplay/World/BotanicalInkDeskPart.cs#L78) is bound to Marrowstye. Prove lawful local capacity or paid sourcing for each. Remove one producer at a time. Seed 64 starts with five ink, so exhaust or distinguish opening units. Oil with an empty return is a valid control and cannot certify ink.

**At 22.** Show why the loaded route bends in two seeds. Compare the shortest legal path, the selected path, the chosen return and a rejected or blocked prefix. Demonstrate a date, local direction and one ordinary way to help. Opening marks grant no wear credit, confirmed trips or repairs.

**Milestone proof.** Use [the worked accounts](TRADE-ROUTE-DESIGN.md#money-has-to-come-back). Compare following, staying underground, resting and traveling on the map for equivalent elapsed time. Inspect the worker’s name, next stop, possessions, receipts, balances and holds. Include never-visited shops, a modified road, a competing player purchase and an open barter offer. Do not fund a failing circuit through a hidden replenishment.

### Milestone 4 · Adaptation and recovery

| ID | Small change | Proof before moving on |
|---|---|---|
| 23 | Compare a usual way and a genuinely different alternative under the actual load. | Exercise both Sill exits and a safer eligible counter. Preserve an accepted destination and report any unavoidable shared hazard. Block one approach and then both. Hold without revealing unseen causes. |
| 24 | Distinguish yielding, minor reconnect, preauthorized diversion, retreat and return. | Obstruct the same crossing for a strict guided order and a flexible commercial one. Only the authorized worker diverts. Reopen the way while the player is absent. |
| 25 | Introduce dated local observations, communication, bounded surveys and corrections. | Discover a shortcut while the old road still works. An informed worker checks it under load. Redirect a searcher already traveling in the fixture without changing custody. Sponsoring a fresh search comes at 28. Preserve source identity and corrections. |
| 26 | Let a traveler interrupt work for safety, recovery and an authorized treatment. | First compare one bounded encounter nearby, away and across Continue. Then verify one wounded worker uses one real supply and a healthy worker passes. Preserve safe holds for unsupported threats. W12 and C15 reuse only proven encounters. Verify the paid-care failure below. |
| 27 | Transfer a dropped, stolen or recovered lot under the original claim. | Race two recoverers after Continue. Exactly one acquires custody. Neither incurs an automatic wage or a second delivery. Trace a partial stack after an independent move and rejection. |
| 28 | Fund one search, escort or replacement from a sponsor. | Begin at the last confirmed place, end or recall the search when news arrives, and retain a vacancy if hiring is unaffordable. A new worker has no copy of the missing cargo. |

An escort can finish 28 without a road watch. Share the employment and recovery checks with W13. Keep a separate agreement for each section a sponsor chooses to staff.

**Care and disclosure.** Stage [supply, treatment and permission](../../Assets/Scripts/Gameplay/Installations/PorterMealCache.cs#L219) under the caller's action with the fee and receipt. Bind the draw to saved decision state. Fail outer payment after staging, then Continue before eating and retry. Compare free hospitality. Test direct death, delayed damage and a spill in a cached zone after departure. Match outcomes to observed controls. Inspect saved logs, sound, map, roster and standing before and after a real report. Reuse these checks at 36, C10 and W12.

**Milestone proof.** Block the west approach in one seed, the east in another, then both. Reopen one without a player visit. Compare a supported visible encounter with the same offscreen event. Test an unseen death, a separately delayed return and an autonomous end to an unsuccessful search. With the original route viable and a new crossing available, traffic can change through actual evidence. Basic reports precede regional storytelling.

### Milestone 5 · Six services

Before adding each line, prepare the [corresponding opening check](TRADE-ROUTE-ROADMAP.md#bring-up-the-six-services) in a fresh fixture. At 29 check for a third spike, at 30 for a fifth oil and at 31 for a third ration. Count eligible stock already present. Fund only the shortfall. At 32 verify actual uncommitted salt at the selected Wellmeet counter. At 33 withhold the returned lot as a control. Keep these checks separate from a running world's recurring production.

| ID | Small change | Proof before moving on |
|---|---|---|
| 29 | Add Cinderhold spikes to a paid Gantry repair with an empty return. | The component is consumed by the actual job. Its income can support a new order. |
| 30 | Add Sill oil to Gantry through the existing supply and purchasing decisions. | Contend for the last Sill unit and the same Gantry purse. Honor previous commitments and eventually serve older affordable jobs. Restore ten drams from a real buyer across repeated windows. An eight-dram oil order cannot always preempt an older ten-dram spike. Shift offsets, reverse registration, Continue and skip an impossible request. |
| 31 | Send Sill's dried meat to Tally for forwarding. | Tally can allocate only the quantity actually received. An unrelated old ration cannot stand in for the booked lot. Reserve one outstanding exchange at ration booking. Keep the opening occupied while salt is overdue. |
| 32 | Swap the ration at an eligible Wellmeet counter and bring salt back. | Both barter transfers commit together. Tally pays the agreed wage on return. Death after the swap leaves the accepted ration in Wellmeet and one recoverable salt. Try zero, one and two real salt units against a concurrent ballast reward, cancellation and Continue. |
| 33 | Deliver the returned salt to a funded Marrowstye preservation job. | The same salt can be spent once. Losing an upstream shipment delays downstream work. Paid preservation can reopen demand. Limit onward room separately. Exhaust Intake cash and restore paid work. |
| 34 | Run all six foot services concurrently with shared approaches and opposing traffic. | Reverse registration order and challenge the last landing, worker and shipment. Compare followed, unattended and resumed runs. Prove no overlaps, duplicated rewards or starvation of viable orders. |

At 31–33 let the ration leave Tally, leave unrelated meat on the shelf and delay salt for several windows. No repeat intake beyond the agreed limit. Resolve the opening exactly once on pre-collection cancellation, salt receipt or an authorized resolution of return or loss. Test late recovery. At Wellmeet distinguish the opening barter purse, [protected ballast tender](../../Assets/Tests/EditMode/Gameplay/Economy/PlaceDemandTests.cs#L189) and exchangeable excess. The [study's tick-zero upkeep](../../Tools/TradeRouteStudy/RouteStudy.cs#L100) can create salt. Require a finite source independent of entry and prove recurring replacement with retail top-ups off.

**First network release decision.** These targets are proposals. Record exceptions with the actual blocking cause. Keep unsupported content disabled until the relevant proof exists.

- [Validate definitions](TRADE-ROUTE-COMPOSITION.md#authoring-and-validation) before enrollment. Reject duplicate keys, missing endpoints, ambiguous parties, unsupported tender and dependency cycles without starting inputs. Permit distinct services at the same post.
- Before running, classify inputs as ordinary, deliberately disrupted or unsupported with explicit reasons. Keep all 192 seed and service rows including every failure. A stalled job, missing implementation or unexpected refusal cannot remove itself from the denominator. Report failed ordinary openings separately.
- Demonstrate all six recurring services across the 32-seed benchmark under viable conditions. In each ordinary opening, at least three distinct services should complete deliveries within seven days without visits. Count a line once on its first accepted outward delivery. The barter line qualifies on receipt of the returned salt at Tally. Return ink, repeated deliveries and retries add no extra line. Also report towns reached, paid legs and completed journeys home separately. Preserve disaster cases as tests of safe holds and recovery.
- Start from real stock. With the selected retail minima and no replenishment mid-round, the first full round needs five oils and three rations at Sill and three spikes at Cinderhold. Count existing eligible units and fund only the shortfall. Verify ink, ordinary barter salt, labor, funds and useful jobs separately.
- Run 30 and 100 autonomous days. Compare the first and last quarters. Show deliveries, use, paid replacement, oldest waiting age, losses and returns per service. Require continued deliveries in the final quarter of the balanced fixture for each predeclared viable service, with separate oil and ink evidence. Reconcile all goods and money, including client income, escrow and losses. In a closed run, the earlier 528-dram upkeep gain must disappear.
- Test the shared Sill approaches, removal of each upstream lot, an absent buyer and reopening after a disruption. A no-use run fills and stops. A finite-cash run resumes through real income. Preserve every [authored choice](TRADE-ROUTE-DESIGN.md#protect-the-stories-already-in-town).
- Demonstrate a recognizable bend, local direction or receipt and an ordinary intervention for each viable line. Check saves, active encounters, legibility, input and measured costs in the native game when authorized. Keep the diagnostics and rollback path below available.

### Milestone 6 · Player businesses

| ID | Small change | Proof before moving on |
|---|---|---|
| 35 | Discover an accessible offered service along a real generated route. | Keep [Ressa at Peat Works](HOUSING-DELIVERY.md) as the local control. An independent worker discovers a second site on the Sill–Quillhold corridor. |
| 36 | Combine a serving, water, permitted access and an optional overnight stay. | Withdraw one offer or lock a private room. Other eligible services remain. Pay only for actual use. Repeat the 26 payment failure. An NPC bed schedules a wake without advancing global time. |
| 37 | Collect an agreed grade and quantity from an installed box. | A moved box, canceled permission or stopped producer prevents the next sale. A previous receipt and payment stand. Destroy a holder during a staged partial transfer. Reconcile actual survivors. |
| 38 | Let a visitor commission treatment, repair or processing from a working provider. | Validate inputs, permission, worker ability and time. Compare doing the same work without a roadside agreement. C16 can then add a competing equipment provider after C15. |
| 39 | Reassess a working improvement to the crossing. | Test funded drainage or another supported [terrain change](Terraforming/SYSTEMS.md). The loaded route responds to actual support. Loss of support can reverse the choice. |
| 40 | Offer guarded storage or a spare return load under its own terms. | Check free room, custody, deadlines and guard presence. Reject excess weight. The original trip works with no player business. Lose the premises guard. A road patrol supplies no replacement authority. |

A nearby road watch supplies no premises duty. A guardhouse can later offer its own staff through W16. Keep the ordinary stop independently testable.

**Milestone proof.** Compare an empty road, a useful stop and the same stop with excessive prices or revoked access. Revoke permission mid-visit, move stock and deny a bed. Save between separately committed services. Verify a safe exit, distinct reasons for refusal and at most one charge per service.

### Milestone 7 · People and news

| ID | Small change | Proof before moving on |
|---|---|---|
| 41 | Compose a merchant, guard, porter and specialist independently. | Deny a trailing member access at a narrow crossing. Apply agreed waiting or separation. Remove the leader and reload. Account for every possession and remaining job after separation. |
| 42 | Apply cultural terms, host authority and territorial restrictions. | Swap the employer or host. Only relevant permissions and costs change. Preserve the player's oaths, debt and existing contracts. Neither an escort nor a new leader lends another member a grant. |
| 43 | Relay dated reports, stale leads and corrections beyond local witnesses. | Nobody in another town knows about an unseen event before evidence travels. No repeated reward from retelling. Deliver a correction before older hearsay. Two relays from one source remain one observation. |
| 44 | Give repeat travelers memories of people, help and useful stops. | The same individual remembers a verified act after Continue. A replacement has independent knowledge. A replacement learns only observed or communicated facts. |
| 45 | Connect one witnessed incident to a settlement or House Drama response. | A reaction opens a conversation without resolving an authored player choice. Replayed hearsay earns nothing. |
| 46 | Enable funded optional requests and alternative suppliers. | An ignored job can resolve autonomously. An accepted job quotes real net rewards and prevents duplicate fulfillment. Let a competing NPC finish an unclaimed job. |

**Milestone proof.** A late rumor can coexist with a signed return. Replay a rescue and an oath interaction across Continue without duplicating standing or payments. An NPC cutting a new path cannot blame the player.

### Milestone 8 · Lasting geography

| ID | Small change | Proof before moving on |
|---|---|---|
| 47 | Record bounded wear from actual passage on eligible ground. | Shared roads reflect more than one traveler. Disable wear without changing movement or payment. Count each committed passage once. Opening traces earn nothing. |
| 48 | Promote verified shortcuts and fade abandoned traces. | Divert traffic, wait a season, save and return. Old usable paths remain traversable. Replay a callback, waypoint and Continue. Only distinct completed loaded journeys on one revision count toward promotion. |
| 49 | Add appropriate waymarks, camp evidence, repairs and memorials. | Each new trace has a cause and respects sight, placement, player property and protected content. |
| 50 | Let sustained commercial conditions influence affordable local work. | A change in activity has a documented cause, cost and recovery path. Essential services remain available. |
| 51 | Qualify additional conditional relationships, beginning with Morrowfast–Cinderhold. | Prove recurring surplus, funding, safe travel and a distinctive use before enabling a new line. Remove its customer or crossing. Preserve the original six without special scheduler branches. |
| 52 | Measure long-duration operation and optimize proven bottlenecks. | Compare at least 365 days and a multi-year run with shorter references. Bound history, queues, workers, retained zones and save growth. Demonstrate parity after optimization. Continue after compaction in both formats. Delay a report, replay payment, reward and passage, and compare with full history. Preserve open liabilities and gaps. |

**Milestone proof.** Remove the improvement that attracted traffic and observe a fresh assessment. Verify that farms, player work, protected sites and undiscovered cells have retained their intended behavior.

### Cargo upgrades and external freight

Keep IDs 01–52 for trade. C01–C16 are the [cargo design](TRADE-ROUTE-CARGO.md) steps. Use the [initial equipment checks](TRADE-ROUTE-REVIEW.md#findings-to-carry-forward) and [cross-system cases](TRADE-ROUTE-84-REVIEW.md#movable-cargo-and-road-wardens). This table supersedes the earlier twelve-step draft. Run the [same iteration cycle](TRADE-ROUTE-HANDOFF.md#how-to-close-one-iteration) for each. A step may end in an isolated fixture. Keep incomplete behavior unavailable in ordinary play. Protect saved identity, cargo, permission and rollback from the first mutation. Later steps expand recovery options.

#### Local equipment

These steps can run without a trade network. Use ordinary local actions and independent fixtures. Keep the base sled recipe, plain hauling, hand delivery and existing protected objects as controls.

| ID | Small change | Proof before moving on |
|---|---|---|
| C01 | Record current weight, access, hauling, damage and release. | Reproduce the six-pound sled, a 72 lb public crate with 24 lb of room, a works locker, a blocked deposit and an unassisted beam. Record current speed and equipment after Continue. Record the physical grip, grants, condition and applied speed before fitting. |
| C02 | Assess actual and proposed mass, safe payload, entry room and grip through one read-only query. | Test exact limits, stacks, overflow, aliases, hidden goods and malformed graphs. A forecast leaves stock, reservations and knowledge unchanged. Hidden mass affects feasibility without exposing private contents. |
| C03 | Add action-specific authorization independent of title, custody and reservation. | A named worker can haul a granted box and cannot sell, open or alter it without another grant. Revoke access after preview. An outsider and unrelated local order retain their original restrictions. |
| C04 | Track the live connection between a load and its support. | Detach, disable, separate by force and replace a lost support. No stale grant, automatic reconnection, duplicate reference or remote benefit survives Continue. Swap the owner separately from the support. |
| C05 | Install Frame I on one authorized standalone 24 lb box. Check every insertion through the storage owner. | Accept pound 25 and reject 37. Test a full entry list, partial stack, machine deposit and stale ingredients. Rolling back the fit restores cost and rating. Keep fitting, recovery and board commands bound to their producer and actual target in either Part order. |
| C06 | Fit both frame tiers on detachable equipment. Compare direct and supported capacity. | Move the same sled among three compatible loads. Reproduce the [weight table](TRADE-ROUTE-CARGO.md#one-weight-calculation) without guards. A second frame adds mass. Refuse unsafe voluntary removal. A forced loss preserves every unit. Try a stale retained choice after moving the support. |
| C07 | Move a connected load coherently within a zone. | Inspect all participants from movement and cell-entry callbacks. The frame never vanishes during an ordinary step. A veto leaves all in place. A separate shove still separates them. Charge speed and effects once. Reject a legal hauler step with a trailing crate on a [protected approach](../../Assets/Scripts/Gameplay/World/Map/Zone.GrainBank.cs#L173). |
| C08 | Fit both guard tiers and apply physical coverage to an actual target. | Reproduce the guarded weight rows and [equal-blow comparisons](TRADE-ROUTE-CARGO.md#physical-protection). Include an impact during movement, a canceled hit, mixed damage, raw damage and a destruction veto. Keep new support breakage in fixtures pending C09–C10. Save the runner fault independently of [nonstacking breakage](../../Assets/Scripts/Gameplay/Effects/Concrete/BrokenEffect.cs#L52). |
| C09 | Restore disabled gear and overloaded loads through lawful unloading, refitting and local repair. | A non-player worker repairs a stopped sled from real materials with no player present. Test missing tools, interrupted work, a full recovery pack, a frozen support and two competing repairers. Preserve unrelated damage. Apply both faults in either order. Repair one after Continue. The other must still disable the gear. |
| C10 | Preserve custody through breakage, spills, worker death and zone unloading. | Block one placement in an otherwise evictable zone. Prove [unload refusal](../../Assets/Scripts/Gameplay/World/Map/ZoneManager.cs#L125) while a wreck remains. Continue, find every lot once and recover it. Clear the final retention reason. Assert real eviction and regeneration with no duplicate goods. Keep live failures off until proven. |
| C11 | Reuse the rules on another storage and access profile. | Test two unrelated boxes with plain, frame, guards and both. Change supports and owners independently. Show a useful noncommercial haul. Preserve the private locker, bag, beam, installation and sealed parcel. Screen the 26 lb example against hand delivery and hauling the empty box before assuming a commercial benefit. |

#### Commercial use

**From C05 through C12.** Exercise [independent destruction](TRADE-ROUTE-COMPOSITION.md#forced-changes-during-a-transfer) in both transfer directions using [staged crate operations](../../Assets/Tests/EditMode/Gameplay/Inventory/PublicCargoStorageTests.cs#L358). Destroy the source or destination between staging and commit. Include partial merges, veto, blocked spill, outer rollback, recovery and Continue. Count units, holders, cells, claims and balances. At C05 refuse unsupported transfers. At C10 demonstrate actual recovery. At C12 include the paid obligation.

For C15 use a standalone bulk buyer with real consumption and finite income. Reuse the repair work proven at C09, payment and consent at 08–09 and recovery at 28 to admit one NPC repair agreement. A player workshop and the broader service market arrive later. Prove that the selected load has a safe return and that the job can run without either.

| ID | Prerequisites | Small change and proof |
|---|---|---|
| C12 | C11 and trade 19 | Book and settle one local paid delivery from a real external box. Race two buyers for the last pound and two workers for the sled. One wins. Cancel, retry and Continue around the handoff. The buyer gets only the contracted goods and the worker earns one wage. Cancel B while A is aboard. Race a new employer and keep shared resources through actual release. |
| C13 | C12 and travel 16 | Plan approach, parking, unloading, turnaround and return for both occupied cells. Replay the [four recorded turns](TRADE-ROUTE-REVIEW.md#crossing-evidence) and a blocked yard. Find a legal maneuver, use a permitted transfer or decline. Compare light and heavy terrain limits. Require interaction-free intermediate cells until a staged crossing can handle their effects. |
| C14 | C13 | Cross one supported ground boundary with actor, box and optional sled. Interfere with each landing, then try the legal crossing. Verify complete placement, custody, time and effects after activation changes and Continue. Run both directions and classify all recorded paths before using them. Between paid efforts try a shove, injury, grip loss and blocked edge. Preserve spent effort and avoid duplicate landings. |
| C15 | C14 and trade 28 | Compare equipment, hand carriage, splitting, consolidation, withdrawal and recovery with a real paying buyer. Include 100 days without visits. Apply the [freight verdicts](TRADE-ROUTE-CARGO.md#commercial-acceptance) and keep 34 independent. |
| C16 | C15 and trade 38 | After the C15 decision, let a player workshop compete for the same work. Verify an NPC can pay, choose a competitor or decline. Shut down the workshop mid-order. Honor existing receipts and continue autonomous operations without player services. |

**Release decisions.** At 22 check the foot circuit and at 34 judge the six services on foot. C15 **qualifies** only when a recurring paid job beats the best feasible alternative in delivery or net return including repair. A sound negative comparison closes C15 as **no advantage** with intertown freight off. An **inconclusive** result leaves C15 open. After C11 and 38 the C16 provider comparison can run locally, including a rejected outer payment. C16 closes after a conclusive C15 decision and 38. Only qualifying freight can enter live intertown use, subject to the [joint check](#when-freight-and-wardens-meet) wherever patrols can encounter it.

### Road Wardens

[Watch design](TRADE-ROUTE-WARDENS.md) · [Component ownership](TRADE-ROUTE-COMPOSITION.md#a-watch-without-a-shipment) · [Implementation risks](TRADE-ROUTE-REVIEW.md#road-warden-integration-checks) · [Handoff](TRADE-ROUTE-HANDOFF.md#picking-up-road-wardens)

Run W01–W16 in order, one observable change per iteration. The trade joins below refer to completed proofs, never an obligation to ship a specific route. Keep each new capability in a fixture until its failure and recovery paths work. Include Continue from the first saved change. Use the [same iteration cycle](TRADE-ROUTE-HANDOFF.md#how-to-close-one-iteration) and split steps by failure mode. These are proposed tests. The original route study measured no patrols.

#### Local duty and shifts

Begin with one worker and a short, ordinary path in one zone. No merchant, player, shipment, new world clock or generated road is required.

| ID | Small change | Proof before moving on |
|---|---|---|
| W01 | Reproduce current fixed-post and worksite behavior before introducing a patrol. | Record idle, observed threat, pursuit boundary, return and retreat on an existing guard. Record a long clock jump across multiple bands. Preserve these controls and a worker without a guard role. Include [pursuit and passive guard controls](../../Assets/Tests/EditMode/Gameplay/AI/ComposableEncounterTests.cs#L15). |
| W02 | Bind one local post and a two-point walking area through the same area query. | Verify ordered visits, a relief square, legal exit and pursuit bounds. Refuse a disconnected post, a matching X and Y on a different floor and a stale revision. Inspection changes no cell or discovery. |
| W03 | Assign one worker to walk, pause and return on ordinary turns. | Watch a full lap and resume midway after Continue. Remove the duty and observe other behavior resume. No second patrol goal, teleport or effect on the fixed sentry. |
| W04 | Respond to one witnessed threat under local authority, then return. | Compare visible and hidden targets. Test peace, an injured guard, a target fleeing past the boundary, a ranged reposition and an action already committed when duty ends. A nearby stranger can receive help. No authority over a closed box. Check child goals at the boundary. A sponsor’s false accusation cannot turn a neutral rival into a personal enemy. |
| W05 | Open and close one scheduled local watch on the existing calendar. | Distinguish scheduled, serving and able to respond. Delay check-in, step away to help and hand over at the exact boundary. Test Dark through dawn and a second use of the recurrence with a cook. Keep distant simulation disabled here. Compare alert waiting and incapacity. |

**Local proof.** Repeat on a field path without an order. Remove the patrol while a fixed sentry remains. Verify ordinary self-defense, post behavior and one energy charge per action. Review the independent responsibilities before adding money. W05–W10 can receive explicit intervals from a fixture using the current calendar. Repeat the actual boundaries, expiry, renewal, payment and interruption cases on the shared scheduler at W11. Do not add another live timer.

#### Hiring and shared budgets

Join trade **12** for worker availability and planned travel, which follows **08–09** for booking and NPC consent. Use the [worked shift](TRADE-ROUTE-WARDENS.md#pay-and-shared-funds) and a second, unrelated use of shared funding. Keep W07 in a closed fixture until W08 can return funds.

| ID | Small change | Proof before moving on |
|---|---|---|
| W06 | Admit one appointment including approach, relief, rest and return. | Try overlapping local work, porter, companion, escort and patrol commitments in both admission orders. Use a fixture commitment until actual escort hiring is proven. Accept a reachable later job. Recheck after delay and save during approach. |
| W07 | Let one consenting individual hire from one authorized purse. | A quote claims nothing. Race two employers for one worker and one employer for two posts. On a stale quote, callback veto or failed debit, no money, time or slot remains claimed. Keep a funded appointment through Continue. One opening precedes direct or pooled agreements. An enemy under a truce can still refuse employment. |
| W08 | Settle an assignment from qualifying time and return unused money. | Pay a quiet full shift, a late half and a no-show. Test early cancellation, disjoint intervals, duplicate close, a full wallet, payer disappearance and merchant upkeep around ticks 300 and 301. Preserve earned claims through death. Try a second close within the same transaction and an outer rejection. |
| W09 | Fund the same shift from two purses, then from an authorized town account. | Reconcile the six-dram example. Test rounding, a withdrawn pledge, two signers for one purse, a short final payer and two posts contending for one cap. No duplicate escrow or authorizations. Use the funding rules on a repair fixture. Use a ten-dram purse under a three-dram grant. Two nested three-dram bookings cannot both commit. Repeat independently and in reverse order. |
| W10 | Expose the same one-off and recurring proposal to the player and another private sponsor. | Inspect a vacancy, hire alone, join a pool and cancel renewal. Show terms, spending cap and firsthand check-ins or receipts. Use local reports after 25 and distant relays after 43. Revoke authority before commit. Existing bookings stand. No player enrollment by default. |

**Hiring proof.** Compare merchant, town, group, player and ordinary NPC clients on identical terms. Only authorized contributions and disclosed information differ. Remove the player entirely and require the same hire, pay and refund mechanics. Hiring a road guard confers neither a permanent follower nor command over travelers. Verify that only returned unearned funds restore grant headroom. Enforce liabilities and conflicting intervals on every bid. Disclose only permitted facts or a generic refusal. After an unseen death, a remote bidder cannot infer the casualty from a quote or change to the available budget.

#### Absent play and trade integration

| ID | Small change | Proof before moving on |
|---|---|---|
| W11 | After trade 16, take the same relief worker over one checked seam and through a shift offscreen. | Compare normal turns, one long rest, split map travel, player departure and Continue. Include a missed handover, a blocked landing and a skip ending in the original band. Match position, energy, effective time served and payment. Rerun the W05–W10 interval controls. |
| W12 | After 26, carry one permitted intervention and one interruption across changes of authority. | Reproduce the same encounter nearby and away. A casualty leaves a real gap. An unsupported threat remains unresolved. Preserve the last observation, actual equipment and treatment use. No hidden kill, rescue or wage for unresolved time. Contrast [ally alerts](../../Assets/Scripts/Gameplay/AI/CombatTacticsPart.cs#L331) with witnessed aggression. Recheck peace after expiry. Preserve existing unrelated grudges. Repeat the 26 disclosure tests. |
| W13 | After 28, let NPCs commission, renew, decline or replace a watch from local evidence and real budgets. | First fund a vacancy. Then test two merchants discovering a shortfall and seeking a town contribution. Separately test a missed check-in, loss, a displaced worker returning late and exhausted funds followed by income. Verify a funded opening watch in a new seed and no backpay in an old save. Recheck underlying consent at renewal and reject duplicate opening appointments after an early return. |
| W14 | Let two services plan around one watched stretch. Use a second fixture service until 30. | Compare published hours with estimated arrival, then verify actual response on approach. Test stale news, a detour and a vanished post. A revision needs valid consent. Expect one shared wage and unchanged passage, quest and cargo rules. Cancel both shipments, keep the sponsors and repeat the watch. Divert a guard to a casualty as two travelers arrive. A new road revision leaves the old assignment in force until changed by agreement. |
| W15 | After 34, qualify autonomous public and private patrol hiring against the six-service control. | Pass the comparison below, including the player hiring and cofunding cases. Record costs and independent review. Keep individual patrols disabled where support is unproven. |
| W16 | After 46, qualify optional player relief and provider work one action at a time. | First serve a shift on player turns. Next supply a meal, bed or equipment under separate grants. Then staff a guardhouse through a legitimate contract. Test refusal, expiry, removal and NPC fallback at each substep. Keep each option independently gated. Compare alert waits, sleep on post, rejected paid rest and map travel across Continue. Sleep or departure cuts off eligible time on commit. A veto preserves eligibility. Require physical check-in to resume. |

**W15 release comparison.** First repeat the trade 34 baseline with watches disabled. Recheck survey parity on all 32 study seeds. Inspect 10 and 20 for an actual shared approach, then select one verified shared case and one independent path. Use the same inputs and declared budgets for runs without a watch, with staffed duty, late relief and interrupted duty. Include a seven-day absence, 30- and 100-day autonomous runs, Continue at handover and a closed economy. A fall in traffic needs an observable cause. The study gives no target for attacks prevented.

- Require at most one active duty and location per worker, no simultaneous credit to two people for the same slot, conserved balances and one settlement per obligation. Explain booked, served and uncovered time separately. Confirm that a lawful nonpayer can receive help and a distant employer knows only what has reached them.
- Verify an empty road, withdrawal of player funding, a staffed stretch with no shipment and an unstaffed trade service. Compare an ordinary load, a locked box and an escort. Where actual escort hiring remains unavailable, label the fixture explicitly. Local comparisons with protective fittings and a stranded sled follow C08 and C10. A local border fixture follows C14. Live overlap requires the [joint decision](#when-freight-and-wardens-meet). Keep these optional for foot patrols.
- Measure the differences in arrivals, delays, withdrawals, reports, actual interventions and expenses against the controls. Preserve authored outcomes and other guard roles. Check visible behavior, calendar and native timing when authorized. Leave hiring and renewals off until the supported configuration passes.

## Verification and release

### Automated coverage

Keep the study independent and add gameplay tests under [EditMode](../../Assets/Tests/EditMode/Gameplay). The existing suites below anchor regressions. The network assertions are new work.

| Area | Fixtures and assertions |
|---|---|
| Seed and geometry | Use seeds 1, 10, 16, 20, 64 and 1729 on every planner change. Run all 32 before enabling a service. Verify the current generator's fixtures, both load directions, matching landings, inaccessible desks, alternate counter eligibility and no reveal. |
| Movement | Extend [WestBankFieldRunTests](../../Assets/Tests/EditMode/Gameplay/World/WestBankFieldRunTests.cs) coverage with independent crossings. Veto `BeforeMove`, occupy the landing in a callback, block a return, overburden a carrier, lose support, collide and wait. Check energy, brain, cells and references. Include [upper-level layouts](../../Assets/Tests/EditMode/Gameplay/World/UpperLevelLayoutTests.cs) and a ground and upper cell sharing X and Y. |
| Time and presence | Pair [clock](../../Assets/Tests/EditMode/Gameplay/Turns/WorldClockTests.cs) and [map travel](../../Assets/Tests/EditMode/Gameplay/World/Map/WorldMapTravelCostTests.cs) checks with ordinary turns, a long rest, a week underground and mixed jumps. Compare one large advance with partitioned advances and repeated zero-time entry. |
| Save graph | Save before and after pickup, each side of a boundary, after swap, before payment, on a blocked landing, in care, after death, during search and after return. Load twice from the same checkpoint. Test an older save and content revision. |
| Commerce | Extend [regional transaction tests](../../Assets/Tests/EditMode/Gameplay/Inventory/RegionalReceiptTransactionTests.cs) and [local receipts](../../Assets/Tests/EditMode/Gameplay/Inventory/LocalShipmentReceiptTests.cs). Inject failures during split, merge, callback, barter, payment and receipt. Verify ownership, rollback, holds, special lots and no duplicated income. |
| External cargo | Apply the [equipment scenarios](TRADE-ROUTE-CARGO.md#delivery-order) on two container profiles. Compare ordinary, frame, guards and both. Use authority changes, lost support, contested custody, actual hits, a blocked crossing, settlement regeneration and Continue. Include an actor without a shipment. |
| Shared resources | Delay one Gantry service. Split one Sill oil surplus between competing requests. Withhold a Tally ration, steal salt after exchange, kill a buyer and block the only safe post. Exercise two workers and the player at the same crossing. |
| Optional work | Run [porter orders](../../Assets/Tests/EditMode/Gameplay/Inventory/LocalPorterOrderTests.cs), [merchant pickup](../../Assets/Tests/EditMode/Gameplay/Economy/MerchantPickupTests.cs) and [Concord carriage](../../Assets/Tests/EditMode/Gameplay/Economy/ConcordCarriageTests.cs). Assert no simultaneous jobs or unintended permissions, fees or account changes. |
| Road Wardens | Preserve [worksite duties](../../Assets/Tests/EditMode/Gameplay/World/SpreadExplorationWorksitesTests.cs), [goal stacks](../../Assets/Tests/EditMode/Gameplay/AI/GoalStackTests.cs) and [companion orders](../../Assets/Tests/EditMode/Gameplay/AI/CompanionOrderTests.cs). Add [watch checks](TRADE-ROUTE-REVIEW.md#road-warden-integration-checks) for perception, boundaries, budgets, interrupted service, saved goals and replacement. |
| Authored content | Recheck [Quillhold](../../Assets/Tests/EditMode/Gameplay/Economy/QuillholdConsignmentTests.cs), [Gantry](../../Assets/Tests/EditMode/Gameplay/Economy/GantryCaravanConsignmentTests.cs), [place demands](../../Assets/Tests/EditMode/Gameplay/Economy/PlaceDemandAdversarialTests.cs), [grove law](../../Assets/Tests/EditMode/Gameplay/World/GroveLawTests.cs) and [House Drama](../../Assets/Tests/EditMode/Gameplay/HouseDrama/HouseDramaRuntimeTests.cs). Compare NPC-only runs before and after each player resolution. |
| Long run | Run 30, 100 and 365 days with supply, scarcity, blockage, alternate sourcing and recovery. Compare independent repeats. Reconcile every ledger, all remaining open commitments, aged orders, traces, event queue, worker count and retained zones. |

### Diagnostics and performance

Use the existing freight diagnostics channel. For every decision log the seed, tick, definition and route revision, order, leg, attempt, worker ID, current zone, square and floor, prior and next state, next due tick, cause, item or quantity delta, funds held and payment delta. A developer inspection should answer *“Where is this lot, who owes whom, why is it waiting and when will somebody check?”* Keep precise unseen coordinates and undisclosed inventories out of player UI.

For external freight also capture each candidate’s delivered quantity, time, price, expense and rejection reason. Trace host and support IDs, grant and condition revisions, mass by source, remaining room, connected positions, selected damage modifier, lot owner and physical holder. Track zone retention reasons and age. Keep private records out of public reports.

For a watch, record section and revision, schedule, slot and assignment, worker, due and actual arrival, service intervals, gaps, response decisions and observers, funder shares, cap use and settlement keys. Correlate with journeys through place and time. Measure zero, one and several simultaneous patrols, busy handovers and the cost of a long absence. Bound settled history and enrollment. Keep unpaid liabilities until resolved.

Measure the same build, hardware and seeds with the switch off, one service and six. Record at least cold start, first input, ordinary tick cost, map step, seven-day advance, worst crossing, saved bytes, reload, generated and retained zones, allocations and peak live workers. Compare typical and 95th-percentile results. Separate compilation and test harness time from gameplay.

**Provisional budgets for review after milestone 0.** Aim for at most 10% additional time to first input and 10% additional save size on the matched six-service fixture, under 1 ms additional ordinary-turn work at the 95th percentile, and no uninterrupted catch-up slice longer than 4 ms on the reference machine. These are proposed targets, with no native timings yet. Record total catch-up latency as well. Reduce retained zones or bound work per slice before trading away correctness.

### Rollout and rollback

Keep 34, C15 and W15 as distinct decisions. W15 uses the 34 control. Apply the joint decision below wherever physical encounters are possible. A failure in shared behavior must be fixed in every configuration it affects.

- Gate the scheduler by a world-level feature setting with per-service enablement. Start with read-only diagnostics, then a new-game test world, then the bilateral service, Gantry and finally the southern group. Preserve an explicit disabled baseline.
- Enable patrols separately by area and supported behavior. Stop offers and renewals before draining or explicitly terminating existing shifts. Preserve safe returns, actual people, gear, claims, evidence and settlement readers. A shared clock stays available to outstanding owners even after a particular trade service closes.
- To turn off a service, stop taking orders, release uncollected reservations and let active loads finish, return or enter documented custody. A safety shutdown freezes at the last committed state. Keep the reader and recovery path for existing saves. Never delete a live worker or reset the shop to make a flag change. Disable new fittings, external bookings or a workshop independently. Existing equipment retains its mass, removal, repair and recovery paths.
- Before release, run native checks when editor access is available. Start a fresh game, follow a carrier through a crossing in both directions, enter ahead of it, rest offscreen, Continue at a blocked crossing and inspect actual stock and receipts. Compare the same elapsed interval without visiting. Check rendering, input, save timing, ambient actors and legibility at a crowded shop.
- Publish a short verification record for each iteration with the parent ID, evidence type, revision, seeds, relevant flags, authoritative writer, permitted readers, release condition, before and after traces, unresolved holds, accounting reconciliation, timing and known gaps. A visual demonstration alone cannot close an absent-player test.

### When freight and Wardens meet

The later qualifying track at C15 or W15 records this [joint comparison](TRADE-ROUTE-84-REVIEW.md#one-end-to-end-test-of-composition) as part of its release decision. Record both prerequisites, qualifying area and behavior set. Include routes with different sponsors, detours and stranded nonpayers. Where overlap cannot be bounded, qualify the combination for the world before enabling both. A failed comparison holds joint use, preserving independently proven configurations where safe. Never decide eligibility for aid by service ID.

1. Fund a watch from a town and merchant. Give an unrelated hauler two orders on one fitted sled. Cancel the second after loading the first. Challenge the occupied worker with a competing shift.
2. Block the usual approach, take a permitted detour and arrive during relief. Interrupt the locked load with an eligible hit to the runners. Continue between damage and help while news is delayed. Only actual service earns pay. Aid confers no key. Restore the support through a separate repair grant.
3. Compare off, staffed and delayed watches under matching conditions. Compare plain and fitted equipment with a legal payload for both. Separate overweight refusal from damage. The same hit on identical equipment has the same result. An intervention can prevent the hit.
4. Verify a single allocation refund, one remaining duty, correct holders, lawful assistance and no early news through money, log or map. Disable new freight and hiring mid-trip, then drain existing work, claims and safe returns. Repeat after Continue.

**Decisions to revisit with evidence.** Keep one worker per service until congestion is measured. Keep one-unit loads until pack and job economics work. Keep the study's two-dram fee as a fixture until operating costs are known. Decide whether to retain zones or use compact summaries from startup and save measurements. Raise convoy sizes, authorize new posts and change stock floors only when the corresponding tests explain the benefit.
