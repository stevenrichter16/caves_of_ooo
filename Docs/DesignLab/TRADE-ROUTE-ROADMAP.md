# From one delivery to a living trade network

**Planning map · 19 December 2026 · 52 trade, 16 cargo and 16 Road Warden iterations**

[Next-agent handoff](TRADE-ROUTE-HANDOFF.md) · [Detailed iteration exits](TRADE-ROUTE-IMPLEMENTATION.md#delivery-sequence) · [Component ownership](TRADE-ROUTE-COMPOSITION.md#one-owner-for-each-fact) · [Player experience](TRADE-ROUTE-DESIGN.md#what-to-ship) · [84-iteration review](TRADE-ROUTE-84-REVIEW.md)

**The first playable target is 22.** On the first turn a named porter is already on a seed-specific road. Follow them to Quillhold, see the real handoff, leave for a week and learn what happened from the counter when you return. The next decision at 28 is whether the same people can handle a disruption. The first network release decision is 34.

**Implementation update · 20 December 2026.** The [release record](../Verification/AutonomousTrade/README.md) maps the 84 iterations to code, tests, active features, deliberate holds and measured limitations. This document preserves the original sequencing and acceptance criteria.

## Choose the next piece

For one implementer, prioritize **01–22 → 23–28 → 29–34**. Keep one observable outcome per change. With separate owners, local cargo and patrol work can start independently. The table places those efforts beside useful trade demonstrations. Read each column downward. Adjacent cells in different columns can finish at different times.

| Decision | Trade on foot | Cargo | Road Wardens |
|---|---|---|---|
| Can the world be inspected safely? | [01–04](TRADE-ROUTE-IMPLEMENTATION.md#milestone-0--generation-safety) Compare seed order and cost | C01 Measure ordinary hauling | W01 Observe existing guard behavior |
| Does one local action work? | [05–10](TRADE-ROUTE-IMPLEMENTATION.md#milestone-1--local-commerce) Buy and use a real item | C02–C06 Fit a frame and check capacity | W02–W05 Walk a timed beat |
| Can the same person leave and return? | [11–16](TRADE-ROUTE-IMPLEMENTATION.md#milestone-2--independent-travel) Cross a boundary and survive Continue | C07–C11 Move, protect, repair and recover | W06–W10 Hire and settle a shift |
| Can we follow one circuit? | [17–22](TRADE-ROUTE-IMPLEMENTATION.md#milestone-3--first-circuit) Oil out, ink home | C12–C14 Deliver locally, then cross with a load | W11 Relieve a guard offscreen |
| What if the road fails? | [23–28](TRADE-ROUTE-IMPLEMENTATION.md#milestone-4--adaptation-and-recovery) Detour, wait, find or recover | C15 Decide whether freight helps | W12–W14 Respond, replace, share a watch |
| Do seven settlements keep trading? | [29–34](TRADE-ROUTE-IMPLEMENTATION.md#milestone-5--six-services) Judge all six foot services | — | W15 Compare staffed, delayed and vacant watches |
| Can the player run a useful stop? | [35–40](TRADE-ROUTE-IMPLEMENTATION.md#milestone-6--player-businesses) Purchase real services | C16 Commission a workshop | — |
| Can people tell us what happened? | [41–46](TRADE-ROUTE-IMPLEMENTATION.md#milestone-7--people-and-news) Parties, terms, testimony and work | — | W16 Offer relief and staffed services |
| Does the world remember? | [47–52](TRADE-ROUTE-IMPLEMENTATION.md#milestone-8--lasting-geography) Wear, new paths and long runs | — | — |

**Dependencies across tracks.** Complete earlier steps in each column. At these specific joins, also require the named trade proof. A fixture can exercise an operation before the full network exists. It cannot certify an untested release.

| First dependent step | Needs | What crosses the boundary |
|---|---|---|
| [C12](TRADE-ROUTE-IMPLEMENTATION.md#commercial-use) | C11 + 19 | Apply existing booking and receipt rules to an actual box. C13 also uses the travel proof at 16. |
| C15 | C14 + 28 | Compare a paid load, repair and recovery against the best legal alternative. Record a commercial verdict. |
| C16 | C15 + 38 | Compare a player workshop with an NPC provider after a conclusive C15 verdict and 38. A local fixture can run after C11 and 38. Only a positive verdict can enable intertown freight. |
| [W06](TRADE-ROUTE-IMPLEMENTATION.md#hiring-and-shared-budgets) | W05 + 12 | Share the worker's availability, including transit and existing commitments. |
| [W11](TRADE-ROUTE-IMPLEMENTATION.md#absent-play-and-trade-integration) | W10 + 16 | Rerun W05–W10 calendar fixtures with actual scheduling, one worker, one energy balance and one handover. |
| W12 | W11 + 26 | Reuse a bounded encounter already proven while away. |
| W13 | W12 + 28 | Apply sponsor, search and vacancy handling to a commissioned post. |
| W15 | W14 + 34 | Compare against an independently viable network. |
| W16 | W15 + 46 | Add voluntary player relief and other suppliers. |

When two tracks touch the same rule, identify the owner before work starts. Reuse [InventoryTransaction](../../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs), the existing actors and their actual inventory or ground placement. The first foot delivery needs working custody at 18 with cargo upgrades disabled. Cargo adds the physical configuration of a connected load. Wardens supply the assignment, response and confirmed service. Share the worker availability check, clock and transaction rules across callers. A local demonstration can use a small fixture in place of an unavailable caller. Never add a second scheduler, wallet, actor or business inventory to unblock it.

**Work within each ID.** Split 08 by resource, 15 by time source, 21 by product, C14 by interruption and W08 by settlement outcome. Keep the parent exit open until its proofs agree. W05–W10 may take explicit intervals from a fixture. A local provider demonstration never enables intertown hauling.

| First use | Shared decision to prove |
|---|---|
| 05–10 | Repeated previews change nothing. Claim before eventful vetoes. Check nested and separate transactions against one resource limit. Preserve ordinary shop fallback after a stalled idle attempt. |
| 12–16 | Hold the worker through return. Resolve simultaneous eligible work before a contested step, preserve ordinary tactical turns and charge actual effort once. Reverse registration and Continue. |
| 18–20, C05–C12 | The duty keeps worker and shared gear. Cancel only the affected order. Reconcile destruction against committed contents even during a rejected transfer. |
| 25–28, W12 | Preserve the difference between an actual event, local evidence and delivered news. No offscreen message, refund or roster update can reveal an unseen death. |
| 35–40, W16 | Test a revoked service and rejected payment. Preserve prior receipts. NPC lodging schedules a wake. A player on relief earns time while alert on the post or engaged in an authorized response. |
| 41–52 | Separate party permissions, reject duplicate reports and count real passages. Retain outstanding liabilities and replay protection through history cleanup. |

## Play one circuit

Use one named worker throughout. Keep a record by seed, stable service key, worker, lot, due tick, location and floor. Match a followed run to an unattended one with equivalent starting conditions and elapsed time. Keep deliberate player interference as a separate comparison. Where the player can see only a counter receipt, leave unseen locations private.

| Stop after | What to demonstrate | What would stop progress |
|---|---|---|
| 10 | An ordinary local need opens and closes once. Only real use can reopen it. | The booking exposes protected stock or invents purchasing power. |
| 16 | A traveler with no shipment crosses and returns under ordinary time, rest, map travel and Continue. | A missed step, second turn, reset energy or repeated landing effect. |
| 17 | A scribe can afford one oil. Quote the exact worker and prove the loaded walk out and a way home. | A quote moves money or accepts a crossing that works only when empty. |
| 18 | Accept the whole booking, then pick up one flask in a separate action. Interrupt between them. | A missing owner, duplicate flask or an unpaid commitment created by a failed booking. |
| 19 | Quillhold accepts one oil. Its eight held drams pay six to Sill and two to the porter once. | Arrival alone pays someone. A retry pays twice. A commercial lot resolves the lamp concern. |
| 20 | A separate ink order pays ten to Quillhold and two to the worker at Sill. Repeat empty and with a canceled return and competing employer. Protect current desk benefits. | Withholding ink undoes the oil receipt or strands the worker despite a safe empty return. |
| 21 | For oil and ink separately, prove use, paid replacement, another buyer and final-quarter delivery in a 30-day run. Remove each producer in turn. | One-way deliveries, opening stock or player-triggered supplies mask missing production. |
| 22 | Start a fresh world. Spend the first daily window on one committed departure, recognize the next bend and inspect a dated local receipt on returning after seven days. | No visible evidence of work, duplicate opening income or progress recorded through an unsupported obstruction. |

Use [trial prices](TRADE-ROUTE-DESIGN.md#money-has-to-come-back) only for the controlled comparison. Before other spending, the full loop changes Sill by −6, Quillhold by +2 and the worker by +4 drams. **Zero net creation still leaves Sill losing six per circuit.** At 21 show where its next six can come from. Remove that buyer, verify the legitimate slowdown, then restore actual paid work.

At 22 compare loaded and shortest legal paths in two seeds. Explain the chosen bend, include the trip home and check a fast return before the usual offset. Opening marks are cosmetic. A funded opening patrol also spends its own slot once.

At 22 an unsafe way may hold with a reason. At 23–25 obstruct the usual approach and compare an authorized detour, a strict order and a dated report. At 26–28 interrupt the worker, preserve the load and let a sponsor decide whether to fund recovery. Repeat after Continue. These extensions must leave the uncomplicated circuit intact.

## Bring up the six services

Match [historical dispatch](../Verification/TradeRouteStudy/dispatch.csv) and [replay](../Verification/TradeRouteStudy/replay-a68d88cbc.csv) by seed, parties and cargo. The study's numeric service IDs differ from rollout order. Keep them as evidence labels only.

| Introduce at | Study ID | Service | First-round check before adding the next line |
|---|---:|---|---|
| 17–20 | 1 | Sill ↔ Quillhold | At 06 plan for four ordinary oils including the three protected units. Check funding and eligible ink above the ordinary minimum of one or lit-desk floor of three. |
| 29 | 0 | Cinderhold → Gantry | With two protected spikes, three eligible units permit one export. Verify the repair really uses it. |
| 30 | 4 | Sill → Gantry | A second oil export raises the simultaneous target to five. Use the provisioner. Vary windows. Restore ten drams from a real buyer and show that the older affordable spike order gets served. |
| 31 | 2 | Sill → Tally | Three rations permit one export above two protected. Mark the actual receipt. Allow one unresolved exchange until salt arrives or the claim is resolved. |
| 32 | 3 | Tally ↔ Wellmeet | Exchange that ration at an eligible counter with ordinary salt. Protect ballast tender. A missing return blocks repeat intake. Require replacement salt without retail top-ups. |
| 33 | 5 | Tally → Marrowstye | Use the returned salt for a funded preservation job. Cap onward storage. Remove funding or the upstream exchange and explain the pause. |

These are staging checks for one round with no mid-round replenishment. The [archived opening counts](../Verification/TradeRouteStudy/CompositionReview/opening.csv) show three oils and two spikes in all 32 seeds. Ten have only two rations. The salt column describes Tally, so check Wellmeet separately. At each step fill only a documented shortfall through a budgeted opening allocation or actual production. Re-entry, enabling a second route or loading a save grants no supplies.

**Choose a small comparison first.** Seed 64 in both archived runs took 341 selected steps with zero exposed visits on the oil road, versus 329 steps and 44 exposed visits on the shorter walk. Its opening stock also lacks all three export surpluses. This makes it useful for separating safe geometry from an idle economy. Recheck seeds 10 and 20 for a shared Sill exposure and 16 for Wellmeet. Never require an old path length, specific threat or crossing to survive a generator change.

At [34](TRADE-ROUTE-IMPLEMENTATION.md#milestone-5--six-services) run all 32 seeds with optional equipment and watch hiring off. Classify ordinary, deliberately disrupted and unsupported inputs in advance. Keep all 192 results, including rejected cases. Target at least three distinct services per ordinary opening by day seven without visits. Count each line once on its first accepted outward delivery, with the barter line counted when salt returns to Tally. Return ink, repeat business and retries add no extra line. Compare the first and final quarters of the 30- and 100-day trials. Show accepted deliveries, consumption, paid replacement, age, losses and returns per line. Keep each case in its original category even if it fails. The first-week count alone cannot establish sustained trade.

## Combine only proven features

- **One heavy job.** At C11 screen the timber example against hand delivery and hauling the required empty box. At C15 compare a funded bulk customer, NPC repair and the best alternatives over 100 days. A proven benefit qualifies. A valid negative closes the decision with intertown hauling off and local work available. Missing evidence leaves C15 open.
- **One shared approach.** At W15 test a guard arriving late for an otherwise funded watch. Confirm who could learn of the gap. A stranded traveler needs an actual response. Each payer settles once even when several services use the road. Include an NPC-only control, then compare individual, pooled, town and player sponsorship. A single grant caps all its commitments, even nested ones.
- **Both together.** The later qualifying track at C15 or W15 records the [joint comparison](TRADE-ROUTE-IMPLEMENTATION.md#when-freight-and-wardens-meet). Apply it wherever people can physically meet, including an unrelated detour onto a watched stretch. If that area cannot be bounded, qualify the whole world. Use a locked load, late relief, one canceled allocation, authorized repair, Continue and shutdown mid-trip. Compare equal legal loads and identical hits separately from overweight refusal and hits prevented. Hold failed combinations while preserving safe independent configurations.

**End each iteration with one decision.** Follow the [handoff checklist](TRADE-ROUTE-HANDOFF.md#how-to-close-one-iteration). Record fixture, integrated proof or release decision. Save the ID, writer, readers, release condition, scope, revision, fixture, command, expected result, observation, control, interruption or refusal, Continue result when relevant, outstanding risk and next ID. A blocked result should name the first divergent fact and its owner. Keep unrelated work available. Only completed evidence advances a release decision.
