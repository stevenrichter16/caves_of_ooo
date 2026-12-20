# Autonomous trade · Start here

**Implementation handoff · 20 December 2026** · [Current behavior, checks and release limits](../Verification/AutonomousTrade/README.md)

**Next priority** · [Keep trade running after the opening supplies run out](TRADE-ROUTE-RENEWAL-HANDOFF.md). Read [how much of the economy to simulate](TRADE-ROUTE-RENEWAL-HANDOFF.md#how-much-of-the-economy-to-simulate) before planning. Abstract routine local work and keep physical goods, journeys, payments and player interventions consequential.

**Workspace note.** These two handoffs were published separately from the implementation and evidence they describe. Use the full trade workspace for the linked design files, code, studies and tests. The [renewal handoff](TRADE-ROUTE-RENEWAL-HANDOFF.md#assignment) lists the files to check first.

The player should be able to follow a named worker out of Sill, see the real cargo change hands in Quillhold and find the same trade continuing while they spend a week underground. Fixed towns share a world with seed-specific roads. Those roads already have a history on the first turn.

**The three tracks now have working code and verification records.** Start with [the live six-service network](../../Assets/Scripts/Gameplay/Economy/TradeFounding.Network.cs), [measurement results](../Verification/AutonomousTrade/52/Costs.md) and [operations](../../Assets/Scripts/Gameplay/Economy/TradeOperations.cs). The original assignments below record scope and reproduction steps. Preserve save ownership, finite stock, local knowledge and charged movement in any optimization.

| Question | Read |
|---|---|
| Which of the 84 iterations can proceed together, and what can we play first? | [Roadmap and dependencies](TRADE-ROUTE-ROADMAP.md#choose-the-next-piece). Aim for the first playable circuit at 22, disruption and recovery at 28 and the network decision at 34. |
| What should the player experience? | [Game design](TRADE-ROUTE-DESIGN.md) |
| What gets built, in what order, with what proof? | [Iterations 01–52](TRADE-ROUTE-IMPLEMENTATION.md#delivery-sequence). These replace the original seven-phase sequence. |
| Which existing Parts and mechanics should interoperate? | [Composition and worked examples](TRADE-ROUTE-COMPOSITION.md) and [source map](TRADE-ROUTE-IMPLEMENTATION.md#where-to-build) |
| How do sleds, boxes and other movable containers improve? | [Cargo design](TRADE-ROUTE-CARGO.md), [C01–C16](TRADE-ROUTE-IMPLEMENTATION.md#cargo-upgrades-and-external-freight) and [where to begin](#picking-up-the-cargo-work) |
| Who guards a section of road, who pays and when is help available? | [Road Wardens](TRADE-ROUTE-WARDENS.md), [W01–W16](TRADE-ROUTE-IMPLEMENTATION.md#road-wardens) and [where to begin](#picking-up-road-wardens) |
| Which issues must each step rule out? | [84-iteration review](TRADE-ROUTE-84-REVIEW.md), [earlier findings](TRADE-ROUTE-REVIEW.md) and [archived probes](../Verification/TradeRouteStudy/CompositionReview/README.md). Use the current plan for acceptance. |
| What does the experiment actually prove? | [Route study](AUTONOMOUS-TRADE-ROUTES.md). Its static walks and modeled consumption do not establish sustainable live trade. |

Read this file and the current iteration first. Consult the other documents for the behavior being changed. Follow the [project's composition principles](../SYSTEMS-DESIGN-PRINCIPLES.md). Preserve the reviewed evidence, including failed cases. The original source review used `7b5926465`. The cargo review used `f4ced4ad1` with other work in progress. Recheck the relevant files before implementation. The cross-system review used `94154d009` plus local changes. The document revision was checked against the working tree at `c59db6f5b`. Use the receiving build for future comparisons. The [roadmap](TRADE-ROUTE-ROADMAP.md) owns order and dependencies, the [composition guide](TRADE-ROUTE-COMPOSITION.md) owns shared rules and the [iteration tables](TRADE-ROUTE-IMPLEMENTATION.md#delivery-sequence) own the detailed exits. The reviews explain past findings. This assignment supersedes earlier suggestions to widen the first task.

## Before assigning 01

**Preserve the working set.** At review time the DesignLab files, study runner and archived evidence were untracked. A commit ID alone did not reproduce this workspace. Use the same workspace or transfer the following together with the corresponding game checkout. Preserve relative paths and the study script's executable permission.

| Inputs to verify in the receiving copy | Purpose |
|---|---|
| [Trade index](../TRADE-ROUTES.md), `Docs/DesignLab/TRADE-ROUTE-*.md` and [original study](AUTONOMOUS-TRADE-ROUTES.md) | Current handoff, roadmap, plan, component designs, both historical reviews and baseline. |
| [Study directory](../../Tools/TradeRouteStudy) including `run.sh`, `RouteStudy.cs`, `Dispatch.cs` and `summarize.py` | Original harness and map setup. Keep these sources intact for comparison. |
| [Evidence directory](../Verification/TradeRouteStudy) including `CompositionReview/README.md`, `Review.cs.txt`, `opening.csv`, both dispatch runs, paths and controls | Reproduction procedure, probe source and immutable evidence. |
| Matching project with [standalone runner](../../Tools/EditModeRunner/README.md), its dependencies, [fixture](../../Assets/Tests/EditMode/Gameplay/World/DensityLootCensusTests.cs) and game content | Record revision, local changes and runtime. Recheck the file links and inputs in the destination before interpreting any diagnostic. |

The [terrain design](Terraforming/SYSTEMS.md) is a supporting reference for 39. Keep it alongside the other design inputs when transferring the full plan. For 01, verify the study and probe materials above. Recover missing inputs from the reviewed workspace, preserve locally edited files and never infer parity from missing evidence.

## 01 · Reproduce generation-order drift

**Scope for the first future change.** Add a repeatable diagnostic beside [Tools/TradeRouteStudy](../../Tools/TradeRouteStudy/run.sh). Keep this iteration outside gameplay and presentation. Reuse the [review fixture](../Verification/TradeRouteStudy/CompositionReview/Review.cs.txt) and its [private runner setup](../Verification/TradeRouteStudy/CompositionReview/README.md#repeat-the-observations). The existing study command runs the route experiments. The review procedure runs the generation comparison.

**Inputs.** Use the setup above with the `ReviewGeneration` probe only. The ordinary study runner excludes this probe. Leave the independent `Opening` and historical CSV comparison out of the 01 verdict. Use the same build and seed 64 in four initial fresh processes. [Map construction](../../Tools/TradeRouteStudy/RouteStudy.cs) already creates one worker.

| Run in order | `EXTRA_PORTER` | `EARLY_TOWN` | Confirm before comparing |
|---|---:|---:|---|
| Baseline | 0 | 0 | Resolve Quillhold normally. |
| Extra | 1 | 0 | A second unplaced porter was actually created before Quillhold. |
| Early | 0 | 1 | Gantry's merchant was resolved before Quillhold. |
| Repeat | 0 | 0 | Repeat the untouched baseline in a fresh process. |

**Measure.** The archived probe prints a generated merchant ID and names in inventory order. For 01 extend the diagnostic observation after identical tick-zero upkeep. Compare authored site and role, zone, cell and floor, purse, `WorldMap.Visited` and a sorted list of individual stock records. Retain blueprint, `MerchantStockService.IsSpecial` classification and `BarterDeal.Units` for every entry, including duplicates. The study's `Units` helper excludes special lots. Keep IDs and original ordering in a separate diagnostic view. Neither book titles nor IDs are fixed expectations.

Also compare relevant condition, special selection and gameplay payload. Start with the [scribe's document ID, grimoire skill and remaining ink](../../Assets/Tests/EditMode/Gameplay/Economy/QuillholdConsignmentTests.cs#L49). [StackPayloadIdentity](../../Assets/Scripts/Gameplay/Items/StackPayloadIdentity.cs#L3) has limited coverage. Ignore unrelated serialization details.

**Challenge the measurement.** Repeat each differing Extra or Early case independently in a fresh process with identical flags. The same gameplay difference must recur. In a separate diagnostic copy change one meaningful payload while keeping blueprint, category and units equal. The comparison must catch that change regardless of the initial verdict. Keep the category or quantity control too. Leave gameplay and the archived fixture untouched.

**Return.** Keep the invocation, revision, local changes, runtime, flags, four distinct initial logs, independent repeats, control records, test results and fresh snapshots. The existing harness reuses output names. Capture each result before the next run and verify exactly one selected probe produced it. Supply the semantic difference for each comparison and a runnable parity check.

- **Inconclusive.** Missing inputs or perturbation, failed probe, reused output, disagreeing baselines, unstable differences or a missed control keep 01 open. Fix the measurement first.
- **Drift confirmed.** Repeatable content changes in either perturbation close the diagnostic. Keep the failing parity check for 02 and identify the first changed fact.
- **Parity observed.** If all cases agree and both controls detect a change, keep the regression. At 02 inspect other affected selections and avoid an unnecessary repair.

**Stop after 01.** Record repeatable drift as a valid diagnostic result and carry it forward to 02. Require passing parity before dependent survey work at 03. Keep stock changes, scheduler work and live gameplay outside the diagnostic. The standalone result leaves native parity open.

## Design boundaries

Start with concrete owners and small operations. Create an interface when a second caller, alternative provider or existing extension point justifies one. Proposed type names below communicate responsibilities. The next implementer can choose names, file organization, collections, search algorithm and indexing after profiling.

| Place in the codebase | Proposed responsibility and pattern | Existing boundary to preserve |
|---|---|---|
| Data and world generation | Immutable service definitions reference posts, needs, terms and roads. Derive stable generation keys from world seed, place, authored role or slot, occurrence and purpose. | [EntityFactory](../../Assets/Scripts/Data/Factories/EntityFactory.cs) issues runtime IDs. Keep exact IDs for live custody. Keep generation keys separate from save references. |
| Gameplay world | `KnownRoadsPart` stores versioned crossings and route history. A planner reads legal steps for a traveler and returns a walk or a refusal. | [BookedFreightWalk](../../Assets/Scripts/Gameplay/World/BookedFreightWalk.cs) supplies the visit-cursor precedent. Keep the player's notes separate. |
| Economy and existing production sites | Stock and work providers expose eligible units, unmet jobs and room. Producers and consumers perform their existing work actions. | Reuse [merchant stock](../../Assets/Scripts/Gameplay/Economy/MerchantStockService.cs), [kitchens](../../Assets/Scripts/Gameplay/Economy/MerchantKitchenPart.cs) and [quench rules](../../Assets/Scripts/Gameplay/Economy/WorkshopQuenchStock.cs). |
| Sponsor and business accounts | `DispatchPart` proposes work and remembers consumed windows and first eligibility. A commercial account policy determines spendable funds, retail eligibility and refundable money. | The actual purse remains authoritative. Retail upkeep and work income have separate eligibility. |
| World obligations | `ShipmentLedgerPart` stores new intertown agreements, escrow, receipts and incidents by ID. A shipment can outlive a shop. | Existing local ledgers still settle their own orders. Project their inbound commitments into shared queries once. |
| Scheduled protection | The commissioning principal owns the roster. A durable agreement holds booked work and funding. The guard owns the current duty. Derive actual response at a place and time. | A [watch works without freight](TRADE-ROUTE-COMPOSITION.md#a-watch-without-a-shipment). Reuse the calendar, traveler, action and transaction rules. Keep escorts, premises guards, cargo fittings and commercial vetoes independent. |
| Actor and physical load | `CarrierDutyPart` binds a job through [IPorterDuty](../../Assets/Scripts/Gameplay/Economy/MerchantPickupHandoff.cs). The duty holds shared gear and worker time through release. `JourneyPart` stores traversal progress. A custody claim relates the actual item to the agreement. | Inventory, equipment, location, effects and health stay on existing entities. A searcher can travel without an order. |
| External freight equipment | [`CargoFittingsPart`](TRADE-ROUTE-CARGO.md#where-the-behavior-lives) holds independent frame and guard upgrades on a shell or support. Query actual payload, gross weight, working protection and grants. | [CargoSledPart](../../Assets/Scripts/Gameplay/Items/CargoSledPart.cs) pairs with the real load. Preserve storage ownership, fitting identity and normal Strength limits. Local sled movement alone cannot authorize a cross-zone transfer. |
| Turns and persistence | `JourneyClockPart` tracks processed time and pending advances. Owners expose when they are next due. Rebuild scheduling indexes on load. | [TurnManager](../../Assets/Scripts/Gameplay/Turns/TurnManager.cs) owns active energy. The clock never makes business decisions. |
| Installations and visitors | Independent offers for care, access, storage, pickup, lodging and work. The visitor chooses one action it can perform. | [Station contracts](../../Assets/Scripts/Gameplay/Stations/StationContracts.cs), [door visits](../../Assets/Scripts/Gameplay/World/DoorPart.cs) and [offered supplies](../../Assets/Scripts/Gameplay/Installations/PorterMealCache.cs) retain their own guards. |
| Witnesses, narrative and presentation | Dated observations are local, can expire and can be corrected. Read-only views expose what the observer may know. | Existing [KnowledgePart](../../Assets/Scripts/Gameplay/NarrativeState/KnowledgePart.cs) stores permanent, increasing knowledge tiers. Use it only for durable facts. [Discovery reports](../../Assets/Scripts/Gameplay/Conversations/SpreadDiscoveryReports.cs) demonstrate reporting without loading distant people. |

The proposed producer, consumer, reserve, account, custody and survey roles do not each require a new class. An ordinary smith already owns the work. Expose its need through a small adapter first. Add a Part when an instance needs an independently attachable behavior or saved state. Share a rule through a query or service when no extra instance state is needed.

## Small contracts to implement as needed

These sketches show the calls between owners. The [Part contracts](TRADE-ROUTE-COMPOSITION.md#how-parts-work-together) describe how to discover eligible providers and combine vetoes. `Context` carries the actual actor, principal, place, due tick and disclosure rights. Pass only the fields an operation needs.

```text
ISupplyOffer.List(context)                       → candidate lots and free quantities
IWorkDemand.Inspect(context, lot)                → job, open amount, spending limit, refusal
Plan(traveler, load, required visits, knowledge)  → walk, time, risk, revision, refusal
IShipmentTerms.Quote(context, proposal)          → price, parties, triggers, expiry or refusal
Stage(operation, expected revision, context, tx)  → staged changes or refusal
Advance(journey, authority, due tick)             → actual move, paid effort or refusal, cost, effects
Observe(viewer, local evidence, context)          → permitted dated account
```

**Inspect → choose → claim → validate → commit → observe.** Enumerate providers from existing facts. Leave absent sites absent. Schedule reconciliation explicitly. No callback, live claim, restock, fulfilment or paid action during preview. Keep uncertain vetoes conditional. Choose one authorized provider deterministically. Retain exact participants and revisions. Run eventful vetoes only after claims. Recheck pure conditions before commit. `Stage` participates in the caller's transaction. Only the outer owner commits or rolls back. A player and an NPC share physical operations with their own terms and authority.

For example, a scribe can buy oil directly or commission a delivery. Both choices see the same need. A second sale can fill uncommitted room. It cannot take units or funds already promised. The receipt may make a later copying action possible. Only the actual copying action consumes supplies or produces a book.

### How the first circuit fits together

Use the [example service data](TRADE-ROUTE-COMPOSITION.md#how-to-compose-a-service) when both local commerce and independent travel work. The [playable checks](TRADE-ROUTE-ROADMAP.md#play-one-circuit) specify what must be observable at each stop.

1. The clock asks the Quillhold sponsor to review a due request. The scribe reports one ordinary lamp job. The Sill provisioner reports one free oil above the protected three. Either can decline without creating a shipment.
2. At 17 dispatch asks the planner for a legal loaded walk and a feasible way home. The quote records the exact worker, parties, quantities, price, route revision, expiry and state versions. It takes nothing. If another buyer took the last oil, discard the stale quote.
3. At 18 revalidate and claim the stock, need, funds and duty together. At Sill the worker takes the reserved item in a separate action. The journey now owns the visit cursor. The worker’s inventory physically holds the oil for this foot delivery. Title follows the agreement. The ledger records who may hand it over.
4. At Quillhold, validate the receipt again. Under the trial terms the scribe’s eight reserved drams become six for Sill and two for the worker. On a retry, the same receipt answers the request. A later lamp action can consume the oil and reopen demand.
5. Returning ink has its own buyer, terms and receipt. With no ink order the same worker can go home empty. Removing the scribe’s lamp job stops that demand. Removing this service leaves the road available to a searcher.
6. At 20–21 preserve the lit desk benefit of three vials. Exclude visit grants. For **each** product prove paid use, replacement, another funded order and final-quarter recurrence over 30 days. Identify an eligible provider. The existing oil action requires a player and the ink desk is tied to Marrowstye. Remove each producer separately.
7. At 22 charge one funded underway start to the first daily window. Save the cursor, placement, debt, deadline and next opportunity together. A fast return cannot create a second departure. Explain a seed-specific bend without revealing hidden terrain. Opening marks count for no paid work or passage evidence.

**Dependency rule.** Keep the settlement and commodity names in the service bindings and local work rules. Only the composition of those rules knows that oil goes out and ink comes back. The clock schedules time, the planner checks access and risk, and the transaction handles one agreed action. None needs a Sill–Quillhold branch.

**At 29–34.** Declare ordinary and disrupted inputs before running. Include unsupported cases and retain all 192 outcomes. Compare service by service. Preserve first eligibility across staggered windows and retries. Test Gantry's scarce purse, one outstanding exchange at Tally, protected Wellmeet barter tender and a blocked downstream buyer. See the [six-service comparison](TRADE-ROUTE-ROADMAP.md#bring-up-the-six-services).

**At 35–52.** Run independent provider and revoked access cases first. A road watch confers no authority over stored goods. Require a separate premises assignment. Separate party members at a narrow crossing, deliver a correction before a rumor and restore a long save with open claims. The [later proofs](TRADE-ROUTE-84-REVIEW.md#people-geography-and-long-saves) require new service bindings to preserve ordinary options and existing services.

## Picking up the cargo work

The [16 cargo steps](TRADE-ROUTE-IMPLEMENTATION.md#cargo-upgrades-and-external-freight) supersede the earlier draft. Keep the 52 trade iterations intact. The first trade task remains 01. If assigned the equipment work independently, start with C01. Record existing behavior before adding a Part. The [review evidence](TRADE-ROUTE-REVIEW.md#cargo-review-and-resolution-checks) lists the cases to reproduce and the [composition map](TRADE-ROUTE-COMPOSITION.md#equipment-works-without-trade) identifies who should answer each question.

| When | Next proof |
|---|---|
| C01–C04 | Start with [CargoSledTests](../../Assets/Tests/EditMode/Gameplay/World/CargoSledTests.cs) and [PublicCargoStorageTests](../../Assets/Tests/EditMode/Gameplay/Inventory/PublicCargoStorageTests.cs). Record an ordinary load and protected refusal, then separate mass, authority and attachment. |
| C05–C11 | Prove independent boxes and supports, coherent motion, guards, in-place repair, overload recovery, spills and persistence. Keep consequential zones safe from the first mutation. Use local fixtures before exposing risky actions. Reverse menu providers, combine independent faults and prove retention, then actual eviction after release. |
| C12 after C11 and trade 19 | Book the first paid external load only after the foot delivery has a working receipt. Verify one owner per lot and one settlement per obligation. Cancel another allocation while this load remains aboard. |
| C13–C14 | Verify alignment, an actual turnaround, a separate return and a coherent border crossing. Use the [four edge turns](TRADE-ROUTE-REVIEW.md#crossing-evidence) and a blocked loading yard. Check every placement and exclude interacting intermediate squares until real staged travel works. Preserve paid effort after interruption. |
| C15 after C14 and trade 28 | Test a real bulk buyer, autonomous recovery and 100 days without visits. A benefit qualifies. A valid negative closes the decision with intertown hauling off. Missing proof keeps C15 open. Judge the six foot services separately at 34. |
| C16 after C15 and trade 38 | Compare provider, competitor and decline. A local fixture can run after C11 and 38. Require a conclusive C15 decision to close C16 and a positive one for live intertown freight. Shut the player workshop and preserve autonomous options. |

**Use the foot study as a control.** The original one-unit consignments weigh 1–3 lb. The public crate weighs 72 lb empty. Use the [light box comparison](TRADE-ROUTE-CARGO.md#terrain-comparisons) to test a physical limit. At C11 compare 26 lb of timber by hand, in a fitted box and carried while hauling the required empty box. Qualify commercial use only with a recurring funded job that beats the best feasible alternative. Keep a counterexample where walking wins.

**Five checks for every relevant change**

1. **Authority.** Record title, holder, allocation and permitted action independently. A worker can be authorized to move a box without opening it. Preserve claims, locks and unrelated vetoes.
2. **Capacity.** Permit inspection without claims. Commit room, equipment and funding at acceptance. Check every insertion and merge through the same owner. Convert reserved space to occupancy once at loading. Allow authorized unloading after support loss.
3. **Motion.** Validate the whole physical configuration before callbacks and again after vetoes. Publish coherent placement before entry reactions. Derive coverage per hit and mass per host. A separate shove can break the link.
4. **Recovery.** Broken runners still weigh something. A worker must be able to restore the actual support in place without a player, pack pickup or unlocked contents. Preserve survivors and failed spills in a durable holder through zone regeneration and Continue. If destruction interrupts a deposit or withdrawal, reconcile independently relocated quantities before undo. Verify partial merges, a veto and a blocked spill.
5. **Composition.** Exercise the same action without trade and on a second eligible profile. Keep equipment definitions, local grants and effect-specific combination rules outside scheduling. Leave exact interfaces, storage and optimizations to evidence from those cases.

## Picking up Road Wardens

**Start with W01 only if assigned the patrol work.** General trade starts at 01 and equipment at C01. Preserve [the six independent foot services](TRADE-ROUTE-IMPLEMENTATION.md#milestone-5--six-services). The new [watch design](TRADE-ROUTE-WARDENS.md) and [W01–W16 plan](TRADE-ROUTE-IMPLEMENTATION.md#road-wardens) are proposals. No patrol implementation, staffing balance or playtest result is implied.

### W01 · Record the current behavior

1. Read [worksite tests](../../Assets/Tests/EditMode/Gameplay/World/SpreadExplorationWorksitesTests.cs), [guard behavior tests](../../Assets/Tests/EditMode/Gameplay/AI/AIBehaviorPartTests.cs), [pursuit and passive guard tests](../../Assets/Tests/EditMode/Gameplay/AI/ComposableEncounterTests.cs#L15) and [clock tests](../../Assets/Tests/EditMode/Gameplay/Turns/WorldClockTests.cs). Trace [fixed post](../../Assets/Scripts/Gameplay/AI/Goals/GuardGoal.cs), [worksite duty](../../Assets/Scripts/Gameplay/AI/WorksiteGuardPart.cs), [idle priority](../../Assets/Scripts/Gameplay/AI/Goals/BoredGoal.cs) and [pursuit](../../Assets/Scripts/Gameplay/AI/Goals/KillGoal.cs). Check the [integration risks](TRADE-ROUTE-REVIEW.md#road-warden-integration-checks) against the actual checkout.
2. In a future isolated diagnostic use one local entrance, a visible hostile, a hidden one, a retreat and a return. Compare a fixed sentry, a worksite guard and an unassigned worker separately. Capture cells, floor, observed target, selected goal, movement cost and reason for stopping. Repeat after Continue. Keep any surprising difference as evidence.
3. Advance an equivalent interval spanning Dusk and dawn in one jump and in smaller pieces. Record absolute ticks, calendar bands, notifications and actor opportunities. A single notification cannot enumerate the intervening shifts.
4. Leave a reproducible command, build revision, fixture inputs, expected and observed trace, unresolved differences and W02 as the next step. W01 changes no patrol logic, hiring, permanent guard role or calendar. Only start implementation when requested.

### Resume by proof

| Range and prerequisites | What the next agent must demonstrate |
|---|---|
| W02–W05 after W01 | A local point or short patrol, bounded response and timed relief. Use a field path without a shipment. The schedule also works for a cook. Supply explicit calendar intervals for W05–W10 fixtures. Do not create a second scheduler. |
| W06–W10 after trade 12, including 08–09 | One worker across all job types. One-purse booking and [time-based settlement](TRADE-ROUTE-WARDENS.md#pay-and-shared-funds), then pooled funding, a town account and player controls. No public hire before refunds and liabilities work. Test willingness apart from a truce, direct and pooled bids on one opening, and nested bookings against the same cap. |
| W11 after 16, W12 after 26 | Transfer the same actor across a seam, rest and Continue. Delay relief, intervene, lose capacity and resume. Compare visible and absent decisions. Repeat W05–W10 boundaries on the real scheduler. An accusation supplies a lead without permanent hostility. |
| W13 after 28, then W14 | Renew, decline and replace through actual information and budgets. Share an approach across services. Recheck seeds 10 and 20. [Sill's bridge at the bend never existed](../../Assets/Resources/Content/Data/Concerns/Sill.json). Preserve its tithe and lantern outcomes. |
| W15 after 34 | Compare disabled, staffed, late and interrupted watches on the same network. Reconcile direct, pooled, town and player cases. Require NPC-only operation before release. |
| W16 after W15 and 46 | Split player relief, authorized supply and guardhouse staffing into independent proofs. Remove each business and preserve ordinary traffic and NPC hiring. Contrast alert waiting, sleep on post, vetoed rest and map departure. Resume eligible service through physical check-in. |

**Keep these distinctions at every step.** A schedule describes intended hours. The agreement records a specific commitment. The worker has to arrive. A guard tending an injured stranger can earn time while unavailable to assist a second traveler. A nearby witness can know more than the distant sponsor. A late worker cannot reclaim a replaced slot. A funded shift changes no cargo rights, weight, armor, reputation or merchant income by itself.

**Payment example.** Two merchants commit four and two drams for one Dusk shift. A guard serves half, earning three. Return two and one to the contributors, respectively. Replay the close across Continue with no further changes. Repeat with a poor payer, an interruption, one payer funding two slots and a guard whose pay cannot be delivered. Remove both shipments and verify the watch still works. Remove the watch and verify the freight still works.

**When freight and patrols can meet.** The later qualifying track at C15 or W15 records the [joint proof](TRADE-ROUTE-IMPLEMENTATION.md#when-freight-and-wardens-meet). Test unrelated sponsors, a detour into relief, a locked load, a canceled order, repair, delayed news, Continue and shutdown. Apply this by area, or to the world if encounters cannot be bounded. Keep the independent decisions separate.

## Rules that must survive changes of implementation

### Booking, payment and recovery

- A quote is disposable. A booking claims an exact quantity, demand allocation, duty, funding and any external space and equipment together. Reuse [InventoryTransaction](../../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs), including its read-only final checks, reversible settlement writes, deferred currency and after-commit observers. Hold no transaction open during travel. [Include provisional uses](TRADE-ROUTE-COMPOSITION.md#competing-uses-within-an-action) in the same transaction. A ten-dram wallet under a three-dram grant cannot fund two three-dram posts.
- Keep journey progress, custody, obligations and reports separate. A receipt is unique by order, leg and obligation, with a beneficiary for split payments. An attempt number is for diagnostics. For a contract change create a new obligation only after settling or explicitly replacing the prior commitment. Reading a receipt cannot issue a wage. Preserve one named liability when earned money or a refund cannot be received.
- Undo only the failed attempt. Preserve independently committed damage or movement. A temporary obstacle keeps a valid booking until its deadline. Before pickup cancel only that allocation and refund its unused share once. The duty retains the worker and shared gear through safe return or explicit physical release. After pickup resolve actual custody or loss.
- A death can drop items before the death event. Match the actual lot, ledger and order when transitioning from a delivery reservation to an incident. Permit a scoped recovery or theft transaction. The physical holder may change without transferring legal title. A lost reference must never recreate a parcel. For a worker hauling a box, check the real box separately. Its contents cannot also drop from the worker’s pack.
- An invoice, reservation and holding can describe the same units. Count them once. Separate refundable money from paid wages, delivery receipts from productive use, and commission capacity from workshop priority. Preserve player-only projects, bargaining, settlement choices and inventory rights. At 10 separate failed idle work from the ordinary forge fallback. At 26 and 36 stage care, supply, permission, saved draw, receipt and fee under one action. Test outer payment failure.

### Walking, time and saving

- Address every location by zone, X, Y and `WalkLevel`. Include the level in claims, standing positions, testimony, cache keys and rollback. Use [Zone.StepDestination](../../Assets/Scripts/Gameplay/World/Map/Zone.UpperLevel.cs) for legal neighbors. [Cross-zone transfer](../../Assets/Scripts/Gameplay/World/Map/Zone.cs) currently requires ground and rejects foundation landings. Initially decline unsupported routes with a reason. Never flatten a stair onto another cell with matching X and Y.
- Active play, nearby travel and distant travel have one action model. Active work uses the actor's ordinary turn. Nearby work can resolve exact checked steps. Distant work can group proven equivalent steps later. Stop at a relevant state change or unresolved danger. One saved duty can rebuild an AI goal.
- Model every switch of authority, including the player leaving without the porter, the porter entering an active zone, skipped time and Continue. Transfer remaining energy or debt and deterministic decision state exactly once. Resolve simultaneous eligible work before one worker takes the contested resource. Reverse registration. Preserve tactical priority and revalidate after interference. Track actual displacement, paid attempt, unpaid refusal, footing and effects once.
- Process a time interval in due order. A final-time read cannot decide an earlier action after a rest. Separate actor opportunities from environmental updates. Two porters do not make one gas cloud age twice. Finish due business, apply ordinary entry effects once and checkpoint a consistent result, or retain an idempotent pending entry record. Never automate player actions. An NPC stay schedules an individual wake. Before advancing time for sleep or travel, end eligible player service only if the action commits. A veto preserves the previous state.
- Follow [SaveSystem](../../Assets/Scripts/Gameplay/Save/SaveSystem.cs). Test both supported wire formats, 8 and 9. Cached upper layouts select 9. A read-only survey must not change save format. Rebuild indexes after reference and cell restoration. Keep definitions and defaults versioned. Preserve existing order terms and avoid fabricated prior activity in an older save. From the first receipt preserve pending reports, recovery references and unpaid balances. Test retired keys, gaps and old retries against a full-history control at 52.

### Communications and extensions

A public fact can have different observers at different times. Keep evidence of what was actually seen separate from the event itself. A local sighting can redirect a search in 25–28. Forwarding and cultural retellings come later. A road improvement can become known while the previous road still works. Give someone a reason to observe or test it. Protect every publication path from the first absent effect, including delayed combat text, sound, logs and rosters. Preserve original source and corrections across relays. Two retellings cannot corroborate each other. Personal memory, host authority and permission remain with the individual when a party separates. Count distinct loaded journeys for promotion, even when passages have several observers.

A new settlement using existing goods, terms and work should require authored bindings and local acceptance tests. A new material needs its own work and compatibility rules. A new service needs its own permission, cost and effect. None should require branch cases in the travel clock. Add a special rule at the owner that can justify it. Never infer a working service from scenery alone.

## How to close one iteration

1. Record one observable change and its non-goals. For each saved fact name the authoritative writer, permitted readers, release condition and behavior on refusal, cancellation, Continue and owner removal. Identify one ordinary alternative to preserve.
2. Reproduce the missing behavior on a small fixture. Keep a control that should remain unchanged. Use the [standalone runner](../../Tools/EditModeRunner/README.md) for supported checks. Only undertake editor work when authorized.
3. Once implementation is authorized, make the smallest end-to-end change. Split 08 by competing resource, 15 by time source, 21 by product, C14 by interruption and W08 by settlement outcome. Keep the 84 parent IDs and the complete parent exits.
4. Test a normal case, a refusal or interruption and a change of context. From the first saved mutation, include Continue. Demonstrate the second use of a capability and one visible consequence outside its original scenario. Evaluate the work independently against the [cross-system findings](TRADE-ROUTE-84-REVIEW.md) and [earlier findings](TRADE-ROUTE-REVIEW.md).
5. Label the result as a fixture, integrated proof or release decision. Record the iteration ID, revision, seed, flags, changed behavior, affected owners, reproducible command, expected and observed results, unresolved risks and next smallest step. Say which tests actually ran. A standalone pass cannot certify editor behavior or native timing.

**Keep the following choices open.** Storage layout, exact type names, queue implementation, thresholds, frequency, economics and performance optimizations can change with evidence. The original proposal of one worker and one-unit lots provides a first comparison point. The first full network release decision belongs at [34](TRADE-ROUTE-IMPLEMENTATION.md#milestone-5--six-services), after the demand, absence, recovery and concurrency checks.
