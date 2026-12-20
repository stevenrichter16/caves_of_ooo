# Composable trade, travel and work

**Renewal in ordinary worlds.** [The implemented compositions](TRADE-ROUTE-RENEWAL.md#building-another-local-business) separate a tended source, a worker appointment, a paid production job, a sale and a final use. A second freight order can share the walk home. Each order still owns its own price, escrow and delivered object.

**Architecture proposal · 19 December 2026**

[Next-agent handoff](TRADE-ROUTE-HANDOFF.md) · [Player experience](TRADE-ROUTE-DESIGN.md) · [Road Wardens](TRADE-ROUTE-WARDENS.md) · [Cargo upgrades](TRADE-ROUTE-CARGO.md) · [Implementation sequence](TRADE-ROUTE-IMPLEMENTATION.md) · [Standing systems principles](../SYSTEMS-DESIGN-PRINCIPLES.md) · [Existing freight](../TRADE-ROUTES.md#responsibilities-and-saved-authority)

**Build a set of things that work separately.** A path is useful to a searcher. A buyer can accept goods across the counter. A person can carry a parcel without selling it. An injured visitor can use a permitted dressing without delivering freight. The six services are compositions of those abilities.

A concrete test comes from [the smith's existing quench stock](../../Assets/Scripts/Gameplay/Economy/WorkshopQuenchStock.cs). Fire-moss, frost lichen and spark-root can fill the same commission. The real reagent is checked against the brew rules. The blade can burn, freeze or shock according to what the smith used. Adding a way to transport the reagent should require **zero changes to brewing, tempering or combat**. Adding a fourth compatible reagent should require **zero changes to movement or payment**.

This document specifies proposed boundaries. Linked source files describe existing behavior. The examples below are design fixtures, separate from shipped content. The [84-iteration review](TRADE-ROUTE-84-REVIEW.md) explains why these boundaries matter. The [iteration tables](TRADE-ROUTE-IMPLEMENTATION.md#delivery-sequence) own the acceptance checks.

[Owners](#one-owner-for-each-fact) · [Definitions](#how-to-compose-a-service) · [Contracts](#how-parts-work-together) · [Patrols](#a-watch-without-a-shipment) · [Actions](#one-action-from-offer-to-receipt) · [Movement](#a-journey-with-or-without-trade) · [Consequences](#what-one-action-can-change) · [Proof](#proof-of-composition)

## One owner for each fact

```text
Source stock ───┐                         Known roads + current ground
Buyer needs ────┼─► quote ─► booking                 │
Terms + access ─┘             │                      ▼
                         obligations ─────► assigned worker ─► journey
                              │                      │
                              └──── lawful handoff ◄─┘
                                          │
                             stock + funds + receipt
                                │               │
                             local work    witnesses and reports
```

An arrow means one piece uses another's public result. A route never owns the smith's recipe. A report never transfers custody. The clock calls the next due operation and knows nothing about goods or towns.

| Owner | What it remembers or provides | What can use it independently |
|---|---|---|
| World, proposed `KnownRoadsPart` | Established bends, crossing pairs, alternatives, confidence and revision. Road segments may be shared. Disposable local paths can be rebuilt. | A courier, scout, searcher or returning escort. Player discovery stays in its own records. |
| World, proposed `JourneyClockPart` | Processed interval, unfinished time and deterministic scheduling metadata. Its due queue is rebuilt from owners. | Any enrolled journey or scheduled review. An empty queue does no work. |
| Sponsor or settlement post, proposed `DispatchPart` | Recurring opportunities, consumed window, next review, service key, first eligible tick, last refusal and the IDs of outstanding requests. | A merchant may request a one-off delivery without enrolling in a timetable. |
| Supplier and receiver | Attached stock, work and demand capabilities report saleable lots, current local floors, protected sources, compatible material, storage, need and available funds. | Direct trade, local pickup and distant work can ask the same question. Existing project owners control their own credit. |
| World, proposed `ShipmentLedgerPart` | Only new intertown freight obligations, parties, booked terms, escrow, lot references, attempt and receipt IDs, deadline and liability. Survives a counter's destruction. | An independent sponsor can recover a shipment after a worker dies. Existing local orders retain their own ledgers. |
| Worker, proposed `CarrierDutyPart` | The active assignment, its exclusive worker interval through release, shared equipment commitments, employer and leg bindings. Implements the existing `IPorterDuty`. Only a specifically authorized job can authorize job-related care. | A worker can take another kind of job once released. An escort has their own duty and possessions. |
| Commissioning principal, proposed `ShiftSchedulePart` | Stable openings across competing proposals, recurring windows, next review and links to booked work. The shared clock wakes the owner. | The same roster pattern can schedule a cook. One-off hires can skip recurrence. |
| Durable agreement, proposed `GuardContractPart` | Exact shift bookings, area revision, worker, terms, service credited and settlement receipts. Holds the balance for a single payer. | A town can staff a crossing with no shipment due. A warehouse can commission a separate watch. |
| Same agreement, optional `SharedFundingPart` | Each contributor's authorized share and the only held balances for a pooled booking. The contract reads their total. | Several merchants can share a watch. The contribution rules could also fund a bridge repair. |
| Worker, proposed `GuardDutyPart` | Current shift reference and duty state, including interruptions and relief. Shares the actor's journey and existing body. | A worker released from a watch can accept another kind of work. |
| Traveler, proposed `JourneyPart` | Agreed stops, route revision, visit cursor, recent safe point, waiting state and any offscreen action progress. Actual position belongs to the actor's zone. | Travel empty, return home, visit a witness or take a paid parcel. No seller or wallet required. |
| Real entities, existing inventories, items and bodies | Contents, weight, modifications, health, equipment, dropped goods and current physical custody. | Carry, use, inspect, steal, recover or process where allowed. The ledger references what exists. |
| Movable cargo shell or physical support, proposed [`CargoFittingsPart`](TRADE-ROUTE-CARGO.md#where-the-behavior-lives) | Installed frame and guard. The storage owner keeps contents. The physical connection determines which load benefits. | A local hauler uses a reinforced sled without a job. A freight box retains its guard when changing sleds. |
| Stop, host, door, box or offered supply | Individual permission, placement, service terms, condition and remaining stock. Each owner controls its own action. | A guest can rest without buying anything. A public handoff can remain outside a closed building. |
| Incident, witness and place | Sponsor owns search status. Witness remembers a dated observation. Location records traffic and local traces. | A family can ask about a person whose parcel already arrived. A road can outlast its original buyer. |

Keep the scheduler and indexes replaceable. No catch-all world Part, traveler subclass per trade route, mandatory caravan object or second business inventory. Existing [local porter](../../Assets/Scripts/Gameplay/AI/LocalPorterLedgerPart.cs), [buyer pickup](../../Assets/Scripts/Gameplay/Economy/MerchantPickupPart.cs) and [produce](../../Assets/Scripts/Gameplay/World/WestBankProduceOrderPart.cs) orders remain authoritative. A shared query reads their commitments. It never copies them into the intertown ledger.

### Lifetime and removal

A post leaving service cancels unfunded requests and prevents fresh dispatch. An active order still names the original post and signer. A destroyed receiver triggers a hold, return or explicit reassignment. When a duty ends, cancel the still-uncollected allocations it owns and arrange release of the worker and equipment. After pickup the ledger retains the obligation until custody is accounted for. Removing a stop revokes future use. Removing a rumor, sign or road never cancels a debt. Removing a party member never deletes their inventory. End only the affected grant when an employer withdraws permission. A separated fitting loses its benefits, a broken attachment can still add mass and a destroyed host leaves recoverable physical goods or an explicit loss.

### Shared commitments

| Fact | Who can change it | What ends it |
|---|---|---|
| One departure or staffing opportunity | The issuing schedule records a stable occurrence, including an opening already in progress. Competing bidders reference that occurrence. | A booking spends the opportunity. Resuming the world cannot reopen it. A replacement links to the original vacancy and the eligible remaining interval. |
| Worker availability and equipment in use | The accepted assignment binds the worker and shared gear. Read all commitments through one availability check, including approach, duty, relief and return. The physical host still controls access. | Release on confirmed completion, safe return or explicit reassignment with the actual worker and equipment accounted for. Death closes work and may open recovery. |
| One commercial allocation | The order owns its goods, leg-specific room, demand, money and liability. A journey records progress without holding another copy. | Cancel only this unused allocation and refund it once. Recheck the rest under accepted terms. Even the last cancellation can leave a trip home. |
| One spending limit | Its grant owner tracks funds held, costs incurred and refunds pending across all callers. A pooled agreement owns the individual holds once. | Only money actually returned restores that much headroom. An earned unpaid wage remains a cost. |

A common availability query reads actual assignments and commitments across work types. A cached schedule, party membership or patrol roster can never independently declare a worker free.

## How to compose a service

Keep geography, needs, work and terms in separate definitions. A content author chooses compatible references. A running game binds them to exact live entities at booking. These are suggested JSON records for two existing candidates, **illustrative only**. The keys are local to the example. The game has no loader for this schema today.

```json
{
  "offers": {
    "sillOil": { "post": "Sill", "role": "Provisioner", "item": "LampOil", "retain": 3 },
    "archiveInk": { "post": "Quillhold", "role": "Scribe", "item": "InkVial", "retain": 1, "stockPolicy": "archiveRetail" }
  },
  "needs": {
    "archiveOil": { "post": "Quillhold", "role": "Scribe", "accept": "LampOil", "use": "ordinaryLighting" },
    "shopInk": { "post": "Sill", "role": "Provisioner", "accept": "InkVial", "use": "shopRecords" },
    "exchangeOil": { "post": "Gantry", "role": "Merchant", "accept": "LampOil", "use": "workLighting" }
  },
  "terms": {
    "paidDelivery": { "tender": "Drams", "sellerPaid": "receipt", "wagePaid": "receipt", "wage": 2 }
  },
  "services": [
    {
      "id": "archiveSupplies", "road": "sillQuillhold", "window": "daily",
      "out": { "offer": "sillOil", "need": "archiveOil", "terms": "paidDelivery" },
      "back": { "offer": "archiveInk", "need": "shopInk", "terms": "paidDelivery" }
    },
    {
      "id": "exchangeSupplies", "road": "sillGantry", "window": "daily",
      "out": { "offer": "sillOil", "need": "exchangeOil", "terms": "paidDelivery" }
    }
  ]
}
```

The service owns no duplicate oil. Both buyers approach the same post. With four ordinary units and a protected floor of three, the two quotes can compete for **one** unit. Once one booking commits, the other must wait. Remove the ink order and the worker returns empty. Change the route's worn crossing and both contracts remain valid if their terms can still be honored. The example's lighting and recordkeeping uses require real funded work before dispatch.

The offer's `retain` is a minimum. The example `archiveRetail` policy reads the existing desk condition. Protect at least three vials when the lit-desk benefit applies, otherwise at least one. Exclude player-triggered additions from commercial supply. Count a protected unit toward an applicable floor only once. The stock owner can change these local rules without teaching a route what a lamp is. At a barter post likewise separate retail tender, promised rewards and ordinary exchangeable units.

| To assemble | Reuse | Supply the difference |
|---|---|---|
| Sill ↔ Quillhold | Two independently funded paid legs, one worker and a journey home | Oil and ink needs, ordinary retail floors and the archive's protected lamp concern. |
| Cinderhold → Gantry | One paid leg and empty return | A component the repair job accepts and its actual surplus. |
| Sill → Gantry | The same Sill oil offer, paid terms and Gantry purchasing purse | A distinct job that uses oil. |
| Sill → Tally | The same provisioner and ordinary paid terms | A ration purchase whose receipt makes the actual unit available for forwarding. |
| Tally ↔ Wellmeet | A real available ration, an eligible barter counter, a return journey and one wage | Atomic exchange for one ordinary salt. Tally funds the worker on booking and pays on return. |
| Tally → Marrowstye | Available returned salt, paid terms and a local work order | Preservation funding and a receiver authorized by Intake. |

Forwarding uses the received lot or its tracked quantity. A downstream request tests a stock allocation, never the name of the route that ran yesterday. Enforce provenance only where an agreement requires it. A separately authorized replacement order can accept another source. A dependency cycle with no starting stock or outside input must report a blocked chain.

Let a forwarding need limit unfinished exchanges. For the first example, reserve **one** opening when the ration is booked. Sending it to the counter changes the stage without freeing the opening. Release once on cancellation before collection, actual salt receipt, or authorized resolution of loss or return. A late recovery references the old claim. A separate limit governs storage and funded work at the next buyer. This also works with a supplier collecting a deposit and awaiting a returned tool.

### Authoring and validation

- Keep authored places, people, special item identities, plots, regional law and acceptance lists in their content or owning policy. General movement, scheduling, booking and accounting code should never compare a town, NPC, faction, route or cargo name. A physical recipe may legitimately require a specific item.
- Use [EntityFactory](../../Assets/Scripts/Data/Factories/EntityFactory.cs) and the current blueprint Part model for abilities. Check registered Part types with `TryGetRegisteredPartType`. Validate keys, kinds, units, nonnegative bounds, supported tender and achievable dependencies before publishing a definition set. Follow [MaterialProcessRegistry](../../Assets/Scripts/Gameplay/Preparation/MaterialProcessRegistry.cs) for validating and retaining immutable definitions. Avoid spawning entities merely to inspect a definition.
- Bind exact endpoint, stock owner, job, worker, item, placement and policy revisions in the generated world. A valid definition can still lack a ready instance. A missing export or locked shop delays that job. A malformed definition disables the affected service with a content error. Use stable authored keys and coordinates for initial choice, then saved identities for custody.
- Start with concrete implementations. Introduce each proposed interface when two real callers or providers need it. Use an adapter for an existing order with different invariants. Keep narrow stock, movement, payment and story rules at their owners.

## How Parts work together

Use the distinction already present in [station contracts](../../Assets/Scripts/Gameplay/Stations/StationContracts.cs). A fitting can **provide** an activity, be physically **ready** and still **deny** this actor access. A roof, a permission and a serving are independent facts. Retain each subsystem's default permission policy. Guest access to a private supply needs an explicit grant.

The following proposed signatures show responsibilities. They are deliberately small. They do not require every entity to implement a common trader type.

```text
ISupplyOffer.List(context)               → eligible lots and available counts
IWorkDemand.Inspect(context, lot)        → accepted amount, open need, budget, reason
IShipmentGuard.Check(context, proposal)  → allowed, vetoed or conditional on execution
IShipmentTerms.Quote(context, proposal)  → price, payers, payees, triggers, expiry
IStopOffer.List(visitor, purpose, time)  → permitted candidate actions and costs
```

A context names the actual actor, principal, place, time, requested use and viewer's disclosure rights. Results describe candidates. No query moves stock, spends money, rolls gameplay randomness, advances a clock or reveals hidden cells. An offer names the existing action that can execute it. Never grant permission from a display string or bypass the action by applying the advertised outcome directly.

**Read existing facts.** [PlaceDemandPart.Remaining](../../Assets/Scripts/Gameplay/Economy/PlaceDemandPart.cs#L80) can reconcile a site, and [CanBeTraded](../../Assets/Scripts/Gameplay/Economy/TradeSystem.cs#L498) fires item events. Project the known state without either side effect. Leave a missing binding unresolved. Only the owner's explicit due operation may create or reconcile a site. A callback-dependent permission stays conditional until the actor attempts the action under claims. Apply this rule equally to route searches, menus and NPC bids.

Keep the physical action separate from the reason to attempt it. A thirsty traveler, a scheduled worker and a player can all ask for water. The source still decides whether a valid draw exists. The host sets the terms of a paid serving. The actor decides whether it is worth a stop. A player moving the source between preview and execution invalidates that one choice.

| Combining rule | Existing example | Required result |
|---|---|---|
| Enumerate compatible providers | [StationQuery](../../Assets/Scripts/Gameplay/Stations/StationQuery.cs) inspects attached capability Parts. | Discover actual providers, deduplicate by owner, capability and offer key. Keep alternatives available. |
| All relevant guards must pass | [TradeSystem](../../Assets/Scripts/Gameplay/Economy/TradeSystem.cs) consults attached `ITraderStockPolicy` implementations for Buy and Sell. | A denied lot stays denied. Missing required permission, incompatible payload or a veto beats a favorable price. Preserve the native trade directions. |
| Choose one owner per obligation or command | [PerformInventoryActionCommand](../../Assets/Scripts/Gameplay/Inventory/Commands/Actions/PerformInventoryActionCommand.cs) uses an attached receipt owner. | Refuse ambiguous owners. A provider of menu text or rollback is never authority to act. |
| Combine modifiers in the owning rule | [WalkingFootingPart](../../Assets/Scripts/Gameplay/Turns/WalkingFootingPart.cs) uses the maximum eligible surcharge. | Evaluate each contribution once before preview. Respect its native stacking rule. Show fees and changes in expected time separately. A route risk score cannot charge energy. |
| Execute one eligible action | [WestBankProduceCourierPart](../../Assets/Scripts/Gameplay/World/WestBankProduceCourierPart.cs) handles idle work and death. | Rank viable offers by stated goal, cost, risk and stable tie break. A committed action consumes its turn once. Recheck deferred choices later. |

[Entity.GetPart<T>](../../Assets/Scripts/Gameplay/Entities/Entity.cs) requires a Part type and returns the first match. For interfaces, inspect attached Parts and verify their current parent. For exclusive roles require one unambiguous provider. Do not let blueprint insertion order choose between buyers. `FireEvent` stops on a handled event or false. Use it for existing actions and vetoes. Use explicit enumeration for complete sets of offers, and saved receipts for facts every observer must eventually be able to read.

### Plug into work already in the game

- **Workshop.** Give the commission its own inbound query. Count each eligible local or distant commitment once as it passes from reserved to carried. At receipt, count it on the shelf instead. With two usable units and one inbound, the three-unit commission has no room. Keep `WorkshopQuenchStock.InTransit` local. [NextWorkshopInput](../../Assets/Scripts/Gameplay/Economy/MerchantStockService.cs) checks it before choosing ordinary `ChoirIron`. A distant promise should leave that work available. Preserve ordinary counter sales under their own purse and pack rules. Recompute unbooked demand after a sale. Let `MaterialOf`, `Resolve` and the workshop’s own priority decide which blade gets the effect. An idle attempt with no usable forge leaves the input alone. Preserve the [ordinary counter fallback](../../Assets/Tests/EditMode/Gameplay/Economy/WorkshopQuenchMaterialTests.cs#L157) for free inputs. Reserve a specific unit until expiry only when terms require the actual forge. Record the action that consumed it.
- **Kitchen and production.** Let [MerchantKitchenPart](../../Assets/Scripts/Gameplay/Economy/MerchantKitchenPart.cs) expose the actual recipe shortage. Delivery only changes stock. A separate eligible cook still needs ingredients, readiness, access and a work action. [OilStrainingPart](../../Assets/Scripts/Gameplay/World/OilStrainingPart.cs) currently requires a player at a specific bench. Accept a valid finished unit from the player. Autonomous production requires a separately validated worker path and two real frog-oil gourds.
- **Stock and cargo.** Use [HandlingService](../../Assets/Scripts/Gameplay/Items/HandlingService.cs) and the carrier's actual room. [Public storage](../../Assets/Scripts/Gameplay/Items/PublicCargoStoragePart.cs), [local parcel storage](../../Assets/Scripts/Gameplay/Items/DeliveryStoragePart.cs), [packed carriage](../../Assets/Scripts/Gameplay/Economy/ConcordCarriage.Packed.cs) and ordinary loose items have different ownership and content checks. Begin with loose, supported units. Add a dedicated admission and transfer policy for a packed or modified load, following [material payload policies](../../Assets/Scripts/Gameplay/Preparation/MaterialProcessPayloadPolicies.cs). A material tag cannot create stock. A filled carrier's container cannot be sold as an empty shell.
- **External cargo.** [CargoSledPart](../../Assets/Scripts/Gameplay/Items/CargoSledPart.cs) supports a separate ground load. Apply [one capacity assessment](TRADE-ROUTE-CARGO.md#every-route-into-a-container) to every deposit, transfer, stack merge, production output and recovery path. Project, validate and check the committed result. Invalid insertion leaves the source intact. A loss of capacity still permits lawful removal.
- **Temporary access and care.** [IDoorVisit](../../Assets/Scripts/Gameplay/World/DoorPart.cs) can authorize one use through `TryVisit`. Keep reach, lock, ownership, damage, bracing and aperture checks. Bind permission to the actual door, placement, worker and purpose as in [Peat Works](../../Assets/Scripts/Gameplay/World/PeatWorksClayOrderPart.Visit.cs). [IAcceptsWorkCrewCare](../../Assets/Scripts/Gameplay/Items/CompanionCareActions.cs) addresses the worker's relationship to the helper. The [offered supply](../../Assets/Scripts/Gameplay/Installations/PorterMealCache.cs) needs its own valid grant. Bind it to the correct duty when a worker has several roles.
- **Culture and conditions.** Keep a Concord restriction on a contract, guest protection on a valid host agreement, embargo on the relevant employer, and wetness or an injury on the affected object or person. Query [Tender.For](../../Assets/Scripts/Gameplay/Economy/Tender.cs) for actual accepted payment. Respect `None`. A new faction policy can veto or price an offer. It cannot withdraw goods, alter player standing or write a quest result during a query.

### A watch without a shipment

Bind a [Road Warden](TRADE-ROUTE-WARDENS.md) to a **place and time**. An escort follows a party or consignment. A [guard fitting](TRADE-ROUTE-CARGO.md#physical-protection) protects equipment. `IShipmentGuard` is a booking veto. Each has its own owner and can operate without the other three.

1. **Choose the ground.** A `PatrolArea` identifies a versioned stretch between landmarks, ordered visits and local response bounds including zone and floor. Several routes can refer to the same stretch. A field path can supply its own area. A road revision triggers review of affected bounds. A guard at the old ford needs a new assignment and a real journey to cover the new crossing.
2. **Book the work.** A player, merchant, group, town or other sponsor can propose a shift. One authorized principal coordinates it. Key competing offers by issuing post, area revision, window and staffing slot before any agreement exists. A direct and a pooled bid compete for the same opening. Test underlying willingness apart from temporary peace. Recheck the actual worker, travel and relief time, conflicting duties and each payer's consent and available funds. Commit the claims and money together. Use one contract per agreed watch even if several routes benefit. Stop recurrence independently of settling booked work.
3. **Serve the shift.** A disposable `PatrolGoal` acts on the duty. `JourneyPart` supplies travel progress. `GuardResponsePolicy` weighs perceived threats, permitted aid, local law and limits on pursuit. Ordinary actions still decide movement, aid, escape and combat. A quiet watch earns pay for time served. Settle earned wages and return unused shares to the original payers once, independently of deliveries. Apply peace and evidence at response time. A call can start an investigation without creating a personal enemy.
4. **Ask the right question.** A planner can forecast from a known schedule. A witness can report a dated sighting. `GuardCoverageRules` checks actual duty, presence, readiness and reach for this incident. A fully funded crossing can go unwatched if the relief arrives late. Preserve what each observer can know. Never save a permanent safety flag on the road. The same test applies to a stranger or a hauler on another service. [Qualify their physical overlap](TRADE-ROUTE-ROADMAP.md#combine-only-proven-features) wherever both can operate.

### Equipment works without trade

The [cargo capability map](TRADE-ROUTE-CARGO.md#where-the-behavior-lives) describes nine roles. Give each rule one owner. Use a Part for attachable state or behavior and an ordinary query for derived facts. An NPC employer, a player action and a village worker can all consume the same equipment assessment.

| Question | Who answers it? | What stays independent? |
|---|---|---|
| What is attached and working? | `CargoConnection` validates the actual links. `CargoFittingsPart` identifies installed work. | A supported box can move without a trade order. A separate grip can end without detaching the sled. |
| What fits and what protects it? | `CargoCapacityRules` reads current contents and the owner’s admissions. `CargoProtectionRules` resolves a hit against current cover. | [Each effect](TRADE-ROUTE-CARGO.md#combining-effects) combines once. Every fitting contributes mass even when disabled. |
| What can this worker do? | `CargoAccessPolicy` checks a grant against the requested operation, principal and physical objects. `CargoCustody` follows actual items across legal and involuntary transfers. | Ownership, possession, a reservation and permission can change separately. A worker may be paid for moving a locked box. |
| Which journey should we buy? | `HaulingConfiguration` describes occupied cells, grip, weight, clearances and condition. `FreightSelectionPolicy` compares available ways to meet the job. | A traveler can check a configuration without a sponsor. A sponsor can choose hand delivery without any equipment provider. |
| Who can fix it? | `CargoWorkService` stages an eligible physical job using a provider’s tools, time, materials, grant and terms. | A self-repair, an NPC commission and a player workshop can all restore the same function. |

**A second use.** An independent builder moves a loaded box from a yard to a worksite. It needs a configuration, authority and a clear path. The builder can lose a support, hire a repairer and resume with no shipment ID. Now give the same equipment to a merchant. The business adds reservations, a due window and receipts. Removing the business again must leave the physical box, installed frame, worker, rights and unpaid liabilities intact.

**Extension rule.** Bind a new container through its storage, access, support and damage capability. Add a movement adapter only when the physical connection changes. A new effect declares coverage, applicability and its combination rule at the owning system. The travel clock, shop counter and independent recipes remain unchanged.

### Where existing code needs an adapter

| Existing boundary | First change to prove | Preserve |
|---|---|---|
| [Merchant pickup](../../Assets/Scripts/Gameplay/Economy/MerchantPickupHandoff.cs) checks `IPorterDuty`. Other jobs also have their own availability tests. | Query the same active commitments when admitting either type of work. Test a worker with both capabilities in reversed Part order. | Each job's employment, return, distance and safety restrictions. |
| [BoredGoal](../../Assets/Scripts/Gameplay/AI/Goals/BoredGoal.cs) gives a [worksite guard](../../Assets/Scripts/Gameplay/AI/WorksiteGuardPart.cs) an early chance to act. [KillGoal](../../Assets/Scripts/Gameplay/AI/Goals/KillGoal.cs) checks that specific duty during pursuit. | Resolve competing assignments before selecting an idle action. Check the active duty's bounds on each patrol and pursuit step. Test a target leaving the section mid-chase. | Existing entrance posts, self-preservation, peace and party orders. A new idle callback alone cannot enforce pursuit limits. |
| [PorterMealCache](../../Assets/Scripts/Gameplay/Installations/PorterMealCache.cs#L219) selects a care role, rolls healing and commits its own transaction. | Resolve the active role at offer and use. Bind the outcome to the saved action. Let the caller stage treatment, supply, grant use, receipt and charge together. Free hospitality can wrap the same operation. | Knowing the worker's name grants no private serving. Failure of an outer payment leaves health and supplies unchanged. |
| [StackerPart](../../Assets/Scripts/Gameplay/Items/StackerPart.cs) splits by cloning and has explicit handling for clay provenance. | Test the reservation against split, merge, drop, retrieval, theft and save. Require a proven quantity transfer for any supported partial lot. | Unreserved units remain usable. A unique history or a claim cannot be duplicated. |
| [RegionalCargoPart](../../Assets/Scripts/Gameplay/World/RegionalCargoPart.cs) observes a real pickup for an authored consignment. | Build the new shipment lookup from committed custody. Test losing the lookup and rebuilding it. | A lookup can neither spawn goods nor take over regional objectives. |
| [DragRules](../../Assets/Scripts/Gameplay/World/DragRules.cs#L126) rejects locally reserved loads and [sled fitting](../../Assets/Scripts/Gameplay/Items/CargoSledPart.cs#L189) checks disclosure and protected objects. | Permit only an explicitly authorized pairing or move through the owner’s policy. Use the actor’s real local knowledge and physical reach. | Existing local claims still veto unrelated jobs. No clearing flags, implicit permission to open the box or player-only visibility dependency for NPCs. |
| [RepairablePart](../../Assets/Scripts/Gameplay/Repairs/RepairablePart.cs#L136) expects a player and restricts portable repairs. | Share physical eligibility, recipe and transactional work underneath separate player and NPC choices. Test a stranded support in place. | Equipment-specific restrictions, existing faults, player rewards and private materials. |
| [DestructionSystem](../../Assets/Scripts/Gameplay/World/DestructionSystem.cs#L398) skips failed spill placements. | Reconcile successful placements and preserve real remaining items in a durable recoverable owner before removing a commercial host. | Destruction veto, sole ownership, exact lot identity and attributed loss. |
| [RouteWorkMenu](../../Assets/Scripts/Gameplay/Items/RouteWorkTools.cs#L32) can clear another provider's retained choices on the same host. | Bind a choice to its producer and preserve the actual world target independently of pack context. Revalidate both at execution. | Existing recovery, fitting and withdrawal commands in either Part order. |
| [Oil straining](../../Assets/Scripts/Gameplay/World/OilStrainingPart.cs#L87) expects a player. The [botanical desk](../../Assets/Scripts/Gameplay/World/BotanicalInkDeskPart.cs#L78) requires its authored site. | Share eligible material checks and transformations. Bind an actual permitted worker, facility, inputs and funding for each supplier or document the missing capability. | Player eligibility, desk identity, local fees and actual ingredient use. |

## One action from offer to receipt

Use the same gameplay operation for a player command, an NPC turn or offscreen work. Each caller supplies a valid actor and action authority. Preserve the narrower rules of any existing service. A different caller cannot grant permission to an unsupported action.

1. **Inspect and quote.** Fold in eligibility, available quantities, actual cargo state, protection, tolls, access, damage, loaded travel and wages before accepting. Freeze the exact participants, amounts, funding source, compensation triggers and relevant revisions. Use the [material process plan](../../Assets/Scripts/Gameplay/Preparation/MaterialProcessPlan.cs) and [service](../../Assets/Scripts/Gameplay/Preparation/MaterialProcessService.cs) as precedents for retained evidence and rechecking. A stale quote must expire without silently substituting another lot or actor. Forecast free cargo room without claiming it. A second visitor can inspect the same free pound.
2. **Book.** Serialize competing claims against the same worker, demand, stock, equipment, leg-specific room and budget. Recheck the entire quote before accepting it. A shared trip claims its support once. Each order retains independent lot, fee and liability records. Use an [action guard](../../Assets/Scripts/Gameplay/Inventory/ActionResolutionGuard.cs) and the caller's existing [InventoryTransaction](../../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs) where present. Each later handoff is a new short transaction. No transaction remains open during a walk. Debit the actual payer once and record equal escrow as in `MerchantPickupPart.Reserve`. Reserve barter stock physically. A temporary failure at pickup preserves claims until expiry. Cancellation before pickup releases only the affected allocation and refunds its unused escrow once. Follow the [shared commitment rules](#shared-commitments) for duty and gear. Include refundable escrow in retail floor checks while excluding it from available funds. A wage alone never qualifies the recipient for retail restock. Keep claims for already funded demand separate from ordinary retail stock.
3. **Protect the exact lot.** [LocalPorterReservationPart](../../Assets/Scripts/Gameplay/AI/LocalPorterLedgerPart.cs) guards an entire entity and vetoes `CanBeTraded`. Isolate a compatible substack before applying an exclusive mark. Reject unsupported splits. Verify [stack identity](../../Assets/Scripts/Gameplay/Items/StackPayloadIdentity.cs) and preserve distinct component state. Block cloning, merging, consuming or transferring marked goods through unapproved paths. Never copy an order mark to both halves. A transient transaction claim cannot protect a shipment across saves.
4. **Validate and stage.** Validate the ledger, actor, grant and order. Keep all protections in force while evaluating access. Only the claim owner may transition its own mark as part of an authorized transfer under rollback protection. Keep the item claimed against reentry. Run native ownership and trade vetoes under claims. Respect stock leases and open offers. Use [transfer snapshots](../../Assets/Scripts/Gameplay/Inventory/InventoryTransferSnapshot.cs) for moves and merges. Recheck participants after callbacks using pure `BeforeCommit` conditions. An action can fail without losing the mark, changing payer or firing a success effect.
5. **Settle one obligation.** Use deferred currency changes and reversible, event-free `ApplyAtCommit` writes for the order, escrow, accepted quantity and durable receipt. Release from escrow once. Never also debit the original payer at receipt. Use the key `order + leg + obligation`, with a beneficiary where an obligation has shares, independent of retries. An intake receipt, a wage and a later retail sale are distinct. A failed outer transaction rolls back all staged changes.
6. **React after commit.** Use `AfterCommit` for informational observations. For supported player actions use [IPostCommitInventoryActionNotification](../../Assets/Scripts/Gameplay/Inventory/IInventoryActionReceiptOwner.cs). A failed observer cannot erase payment. Later work, recovery or news can reread the committed record by ID. A report or a paid stay must not depend on a transient listener being first.

**Preserve each contract's timing.** The local porter can earn a dram at pickup and the balance on delivery. Ressa's purchase can stand even if the return or later meal fails. Pell's order pays for the same bulb by direct delivery, Mira or Nell. New commercial supply pays on receipt. Wellmeet's exchange transfers goods together, then Tally pays the carrier on returning with salt. Share checks, snapshots and commit mechanics. Leave the trigger and payee with the contract.

### Competing uses within an action

[TryClaim](../../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs#L87) permits a second caller within the same transaction. [Commit conditions](../../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs#L183) all run before the deferred writes. A second inspection of committed state alone can grant the same pound, allowance, appointment or receipt twice.

- Each resource owner checks existing commitments **and** provisional uses in the caller's transaction. Count a shared claim once by its stable identity. Aggregate compatible quantities. Reject a conflicting second stage if the owner cannot aggregate it. Keep independent transactions mutually exclusive on the same use.
- Keep the provisional record local to the action. Recheck pure conditions on the combined result. Commit the corresponding durable facts together or discard all provisional uses. No extra account or parallel ledger is required.
- A failed handoff earns nothing. When work has already earned a sum or a refund is owed and the beneficiary cannot take it, keep a named unpaid balance with the original settlement key. Do not rebook, duplicate or silently forgive it. Settlement moves value between held, owed and paid exactly once.

### Forced changes during a transfer

The storage owner distinguishes committed contents from staged movements. On destruction or independent relocation, invalidate dependent transfers and settle their custody before spilling committed contents. If a separate physical move already committed, exclude those exact quantities from ordinary rollback. Reconcile the holder, cell, surviving stacks, reservations and incident together. Never restore an item to a removed shell or a pack as well as a cell. Preserve independent damage and unrelated commitments. Refuse a transfer when this ordering cannot be enforced. Apply this to withdrawal and partial merges as well as deposits.

## A journey with or without trade

**Choose the walk.** An authored service, a discovered path, a report or a personal destination can all propose stops. A public road carries no authority over private doors. Bind the required visits in order, including repeated visits to the same tile. Retain the booking's road revision while replanning optional segments. A player-recorded route is supplied only with permission. Save permitted crossings, expense cap and fallback policy. Require consent before exceeding those terms.

**Advance the walk.** [BookedFreightWalk](../../Assets/Scripts/Gameplay/World/BookedFreightWalk.cs) already tracks `Next`, `DetourTarget` and `DetourRemaining` with `Blocked`, `Stepped` and `LegComplete` outcomes. Share the visit cursor and bounded reconnect logic. Its recorded crossing is specific to Nell and its current-cell checks assume active play. Keep those restrictions on that path. Provide a separate validated source of crossing pairs and movement authority for independent travel. Address new stops and claims by zone, X, Y and `WalkLevel`. Use [StepDestination](../../Assets/Scripts/Gameplay/World/Map/Zone.UpperLevel.cs) to resolve a step. Keep legacy X/Y-only records within their supported scope. Decline an ambiguous floor or unsupported crossing. A completed walking leg establishes position. Receipt needs a separate transaction.

**Ask this traveler about this tile.** Use [porter checks](../../Assets/Scripts/Gameplay/AI/LocalPorterPart.cs) for supported workers. Apply the proposed extra load to [firm mire](../../Assets/Scripts/Gameplay/World/FirmMirePart.cs) before pickup and zero extra once it is already counted in the pack or dragged mass. Avoid charging terrain cost twice. Use real footprint, contact, status and [danger rules](../../Assets/Scripts/Gameplay/AI/TerrainNavigationWeight.cs). A traveler can have a different resistance or support requirement from their escort. A predicted open door still requires its own lawful action and a fresh step check.

**Move connected things together.** [Plan each occupied cell](TRADE-ROUTE-CARGO.md#planning-and-moving-connected-loads) and a real departure from every stop. Commit the complete actor, load and support arrangement before publishing reactions. An ordinary haul keeps its coverage during contact. A forced shove is a separate event. Resolve equipment damage once per target, then recheck support, grip, authorized custody and safety before the next action. Check the actual placement rules for each body, including protected approaches. Until a maneuver can resolve an intermediate interaction at its real position, require clear, interaction-free intermediate ground. Paid effort and successful placement are separate facts.

**Choose one duty.** Read [IPorterDuty.HasActiveDuty](../../Assets/Scripts/Gameplay/Economy/MerchantPickupHandoff.cs) alongside the actual local ledger, pickup, party and employment commitments. Apply the same admission test in both directions. Only some current paths consult this interface. Preserve a specific local role's current availability limits. Use `AIBoredEvent` for ordinary active work after higher-priority behavior. [Pending behaviors](../../Assets/Scripts/Gameplay/AI/Behaviors/CreatureBehaviors.cs) can preempt normal decisions, so a standing delivery should never monopolize that channel. If several idle roles can act, use the one bound duty and suppress conflicting returns to post.

**Travel together.** A party shares destinations and agreed regrouping points. Each member still needs their own step, permission and custody. Agree who waits, turns back or continues after separation. Choose a new leader only under agreed authority. A member cannot lend another a personal oath, grant or passage right.

**Cross and hand off time.** The same actor takes an ordinary checked step or an exact seam transfer with the same veto, landing effects and energy cost. [TurnManager](../../Assets/Scripts/Gameplay/Turns/TurnManager.cs) already ends a departing NPC's turn where it landed, then may remove it from the active roster. Capture the remaining energy after that end and before removal. Transfer energy or debt, decision state and the last completed action once, including when the player leaves the traveler behind. Restore them once on return. For skipped time resolve each [due boundary](TRADE-ROUTE-IMPLEMENTATION.md#one-timeline) against conditions at that tick. Keep environmental changes independent of the number of travelers. A per-actor `TickEnd` cannot serve as elapsed world time. An unsupported offscreen action waits or takes a supported alternative. No simulated player, synthetic zone entry or hidden order completion.

### Competing for a step or a purchase

- **One action.** Compare due intents for a contested landing or other shared work resource before the first eligible worker acts. Use stable keys and waiting age under equal priority. The chosen actor still needs a real turn. Recheck conditions and release the action claim on refusal or interruption. Preserve ordinary player and tactical priority. A new combat decision changes the inputs.
- **One result.** Record which authority acted, the due tick and action identity, whether effort was spent, actual position before and after, energy debit including the maximum eligible walking surcharge, and which effects committed. A failed attempt can cost time without moving. Apply the result once through the active or distant owner. Keep the player under player control through clock jumps. Distinguish alert waiting, admitted sleep, travel and authorized response. An NPC stay schedules an individual wake time.
- **Across windows.** A post retains the first eligible time on deferred requests. The purse or stock owner considers eligible outstanding offers across windows against real deadlines and grant limits. Bound deferral of older feasible work. Skip infeasible work with a reason and a review trigger. Keep the age through retries and Continue. A future offer cannot retroactively claim spent funds. A quote alone never reserves resources.

### Save the owners

Follow [Part lifecycle](../../Assets/Scripts/Gameplay/Entities/Part.cs) and [save graph](../../Assets/Scripts/Gameplay/Save/SaveSystem.cs) conventions. Serialize supported fields or implement `ISaveSerializable` with a versioned payload. Retain identity through graph references. Resolve cross-owner references at `FinalizeLoad` and finish consistency checks after zone and calendar restoration. Keep active queries, delegates, handlers, path buffers and indexes transient. The save system already restores eligible brain goals. Reconcile one matching `PatrolGoal` with the saved duty and rebuild it only if missing. Preserve unrelated goals and interruptions. Cover both current save formats, 8 and 9. A cached upper layout selects 9. Finish ordinary entry effects before checkpointing or save a pending entry action with a durable completion check.

A restored carrier has one location, one time owner and at most one primary duty. A funded obligation has one accounted amount across escrow, named liabilities and committed payments. A marked item belongs to one live order or a documented incident. A lost post, invalid old road or absent capability suspends only the affected step. Preserve the exact load and terms until release, return or recovery. A failed optional service leaves the preceding handoff committed. Keep [retention reasons](TRADE-ROUTE-CARGO.md#persistence-and-zone-retention) for each consequential physical owner, including wrecks and outstanding storage. Require a verified handoff before releasing the old zone.

**Retire history safely.** Keep open allocations, holds, debts, recovery references and undelivered evidence reachable. Release detailed closed records only when remaining readers have a durable result or an explicit expiry. Retain enough identity to reject replay, for example a contiguous settled sequence per issuer with any gaps tracked separately. Never advance past gaps or reuse a retired key. Check delayed reports, old actions and both save formats against an uncompacted control.

## What one action can change

| Committed fact | Independent responses | Limit |
|---|---|---|
| A permitted flask draw empties the pool | The next step checks the new ground. A second traveler can take the shortcut. A still can use the recovered material if its recipe accepts it. | The actual liquid remains in the flask. A road sign grants no passability. |
| A buyer accepts a reagent | Stock increases, one commission closes, a later workshop action may make a different blade. | No immediate manufacturing, player payment or scripted combat bonus. |
| A hurt carrier takes a dressing | The real supply is spent, treatment affects the actor, and travel can resume if they are fit. | The owner can withdraw an unused offer. A second healing effect cannot be claimed from the receipt. |
| A traveler sees someone alive | A report can reach a searcher, redirect the next search and later prompt dialogue. | A sighting leaves location, custody, missing status and wages with their actual owners until checked. |
| A warden leaves the crossing to aid a traveler | A second traveler may find the way unwatched. Someone who observes the gap can wait, warn others or seek an escort. | A distant merchant needs news of the gap to react. A rescue gives no right to open or move freight. |
| A passage succeeds | Eligible ground can retain a trace. Distinct completed loaded journeys on the same revision can verify a shortcut. | One committed passage contributes wear once. A repeated waypoint or callback cannot count as another journey. Cosmetic opening wear proves nothing. |
| A host witnesses a violation | The applicable faction can evaluate the responsible actor. A witness may carry testimony. | No universal hostility, secret disclosure, automatic player blame or advancement of an authored choice. |

Use [StateReader](../../Assets/Scripts/Gameplay/Entities/StateReader.cs) and [UseGuide](../../Assets/Scripts/Gameplay/Entities/UseGuide.cs) to expose the same eligibility, visible costs, permissions and specific refusal used in execution. Preserve the viewer's knowledge. A counter can disclose a missed due date without displaying an unseen body. Keep state readers side-effect free. The existing [KnowledgePart](../../Assets/Scripts/Gameplay/NarrativeState/KnowledgePart.cs) advances durable knowledge. Keep temporary, contradictory and superseded reports with the relevant observers.

**Separate fact, witness and audience.** Record the actual outcome once. Carry the original incident and source, observation and delivery times, place, permission to disclose and any correction link. Two relays of one sighting supply one source. A witness can update their own memory. A replacement inherits only communicated records. Apply sight, hearing and audience rules to immediate and delayed combat text, logs, sound, effects, maps, check-ins and announcements before publishing. Preserve normal local consequences even if no player sees them. An overdue report reveals a missed deadline. News, repair, payment and standing require their own evidence and authority.

## Proof of composition

For each new capability demonstrate it on two instances or at two locations, give a meaningful ordinary alternative, use it outside the first service and show a consequence in another system. Keep an example of a rejected combination. Repeat the interaction after leaving and after Continue. Build the next abstraction when a second case exposes the need.

| Change in a test fixture | Expected outcome | Code that should stay untouched |
|---|---|---|
| Replace the service and town keys, bind equivalent posts in a second area | Same quote and behavior for matching facts. Special story rules remain with their original owners. | Booking, scheduling, movement and payment |
| Remove the return order, then remove both orders and send a searcher | Empty return and then a useful noncommercial walk. No stray fee or item. | Pathfinding and border transfer |
| Present the same worker to local and distant employers, in either order | Exactly one accepted duty. Canceling a secondary order leaves the worker occupied through physical release. Injury persists. | Individual job rewards |
| Fund one watch on a shared approach, then remove both deliveries | The warden still aids an eligible passerby and earns one wage. Run the same duty on a farm path without a trade service. | Shipment ledger, freight selection and equipment |
| Replace one payer with a pool, revoke a contribution before booking, then retry and delay relief | Failed booking takes nothing. After a funded retry, the gap remains real. Reconcile one wage for service and each refund across Continue. | Patrol movement, combat and road generation |
| Reverse provider order, add a duplicate receipt owner, detach the chosen Part or replace the box after preview | Same valid choices, explicit ambiguity or stale refusal, no reselected stock and no debit. | Prices and encounter behavior |
| Compete for one commission using local and distant pickups, then sell directly | At most one new inbound commitment for the last slot. Counter sales keep their own rules. Future demand reflects all effective stock. | Recipe and combat |
| Substitute a valid reagent, then a contaminated one | The blade made with that reagent reflects its effect. Other stock retains its priority. The bad offer leaves the buyer, worker and inventory unchanged. | Carrier, route and payment |
| Add a scoped door grant, a serving and a fee independently, then withdraw each | Only the applicable actions and quoted costs change. Revoking a service cannot undo a paid delivery. | Road definitions and movement |
| Veto after selection, force an outer rollback, throw in an after-commit listener and reload after a successful retry | No partial settlement on failure. Exactly one durable settlement after success. Reading the receipt cannot pay twice. | Narrative and rendering |
| Disconnect reports and wear, then restore them | Ordinary commerce remains deterministic. A verified sighting later redirects a search without transferring goods. | Custody and settlement |
| Remove the trade order, change boxes, then remove the sled | A local builder still uses the equipment. Only real connections confer benefits. | Route scheduler, market and settlement stories |
| Add a second grant or hauler and reverse provider registration | The authorized user alone can move the booked load. Recovery transfers custody once. | Ordinary personal inventory, ownership and trade rights |
| Add a workshop, break a support, then close the workshop | The worker can choose another authorized provider or hold. No duplicate work charge and no lost cargo. | Time ownership, structural damage and local player-only rewards |
| Stage two uses of one cap inside one payment, then try two callers independently | No overdraw even if cash covers both. A retry cannot close an already paid obligation. | Shift choice and route planning |
| Destroy a box between a partial transfer and rollback | Count every surviving unit once, including a blocked spill, after Continue. | Recipe and pricing |
| Send the same incident through two couriers after a correction | One source, one justified response and no second award. A hidden log stays private. | Damage, travel and settlement |

Use the [Road Warden iterations](TRADE-ROUTE-IMPLEMENTATION.md#road-wardens) for duties, payment and absence. Keep the independent trade and cargo controls runnable with patrols disabled.

Start with the existing tests for [composite processing](../../Assets/Tests/EditMode/Gameplay/World/MachineCompositeProcessTests.cs), [quench intake](../../Assets/Tests/EditMode/Gameplay/Economy/WorkshopQuenchIntakeTests.cs), [booked walks](../../Assets/Tests/EditMode/Gameplay/World/BookedFreightWalkTests.cs), [footing](../../Assets/Tests/EditMode/Gameplay/Turns/WalkingFootingTests.cs), [guest care](../../Assets/Tests/EditMode/Gameplay/World/PeatWorksGuestDressingTests.cs) and [save round trips](../../Assets/Tests/EditMode/Gameplay/Save/SaveGraphRoundTripTests.cs). These are precedents. The cross-system tests above still need implementation and actual play.
