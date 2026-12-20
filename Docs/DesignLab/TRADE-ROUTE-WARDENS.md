# Road Wardens

**Design proposal · 19 December 2026 · Scheduled protection for a place**

[Start here](TRADE-ROUTE-HANDOFF.md#picking-up-road-wardens) · [Life on the roads](TRADE-ROUTE-DESIGN.md) · [Composition](TRADE-ROUTE-COMPOSITION.md) · [Iterations W01–W16](TRADE-ROUTE-IMPLEMENTATION.md#road-wardens) · [Initial review](TRADE-ROUTE-REVIEW.md#road-warden-integration-checks) · [Cross-system review](TRADE-ROUTE-84-REVIEW.md#movable-cargo-and-road-wardens)

A traveler reaches a bend at Dusk. The outgoing warden has left. Someone has paid for relief, but a flooded approach has delayed the new guard. A porter can wait with other travelers, try an agreed detour or turn back. Someone who saw the guard leave can tell the next party why the road is quiet.

**A booking promises work. A guard has to get there.** A watch can run on a day without a single shipment. Several services can benefit from the same patrol. The player can find that arrangement already working, pay into it, change it through ordinary play or leave it entirely to the inhabitants.

## What a sponsor buys

Anyone can ask a willing, available worker to protect a particular stretch for a particular time. Apply the same eligibility, consent, expense and authority rules to an individual NPC, a merchant, an association, a town and the player. A group appoints a coordinator with a limited mandate. A town spends a specific authorized budget. Each payer controls their own purse.

| Assignment | What stays with the assignment | When protection ends |
|---|---|---|
| Road watch | A post or a short patrol between named landmarks, in either direction. | The warden leaves, becomes unable to respond or reaches the end of duty. |
| Escort | A particular traveler, party or load and a contracted leg. | Separation or the agreed end of service. An escort cannot cover a simultaneous watch. |
| Premises watch | A specific yard, store or loading point with its own entry rules. | The worker can no longer serve that site. Passing the door on patrol gives no staffing credit. |
| [Cargo guard](TRADE-ROUTE-CARGO.md#physical-protection) | A physical fitting on a box or support. | Only its host, connection, condition and applicable hit determine its effect. |

Default to aiding peaceful travelers, including strangers and rival traders, within local law, perception and ability. A paying merchant gains no power to order an attack, clear a rival, inspect a sealed box or commandeer a companion. Someone wanting the next leg protected can buy an escort separately.

### A shift outside Sill

Use a **verified approach** in a seed where several services overlap. The original study saw shared exposure in seeds 10 and 20. Inspect current terrain before choosing a fixture. [Sill's tithe](../../Assets/Resources/Content/Data/Concerns/Sill.json) concerns a bridge that never existed at the bend. Never add a crossing there to stage a watch. Preserve the lantern, its warden, the elder's letter and both concerns.

The following is an illustrative roster of **sponsors**. Each filled slot still needs an eligible worker. A dash leaves an opening.

| Short section | Dawn | Height | Dusk | Dark |
|---|---|---|---|---|
| Approach to the settlement | Town | Town | Town | Town |
| Exposed bend | Two merchants | Two merchants | — | — |
| Path to a permitted stop | — | Local trader | Local trader | — |

The player might fund the Dusk opening for three days, contribute a capped share with the two merchants, or leave it vacant. If the watch arrives late, both the merchant who paid and the passerby still face the same exposed bend. A successful reception at the far counter cannot certify that anyone stood watch.

## Compose a watch

```text
Known road or local site ──► PatrolArea ─────────────┐
Principal's schedule ──────► next opening ───────────┤
Payer grants and purses ───► funded terms ───────────┼─► one accepted shift
Worker availability ───────► consent and travel ─────┘           │
                                         ┌──────────────────────┴─────────┐
                                         ▼                                ▼
                              GuardDutyPart on worker           Agreement keeps funds
                               │        │                            and receipts
                               ▼        ▼                                ▲
                            Journey    Patrol and response ── worked time ┘
                                         │
                        presence, sight and local evidence
                                         ▼
                              independent traveler choices
```

The names below are proposed boundaries. Keep a definition small, store mutable facts with their owner and derive the rest. A local post can be the first useful implementation.

| Piece | Owns or answers | Another use |
|---|---|---|
| `PatrolArea` | Immutable, versioned area with endpoint occurrences, allowed path, observation posts, handover point, safe withdrawal and pursuit limits. References the road or a local site. | A yard perimeter, farm track or search assignment. |
| `ShiftSchedulePart` | The commissioning principal's recurrence, dates, desired staffing, openings, requested spending limits and next review. A one-off request can identify an opening without recurrence. | Scheduling a cook, ferryman or repairer. |
| `GuardContractPart` | One durable agreement, its parties, exact accepted shifts, terms, assignment IDs, earned service, single-payer escrow, refunds and receipts. Keep reachable from the world even if the employer disappears. | A hired sentry at an independent installation. |
| `SharedFundingPart` | Optional on the agreement. Records the grant references and per-payer contributions that form the sole held balance for a pooled shift. The contract reads the sum. Each payer owns their grant and remaining authority across agreements. | Jointly funding repairs or a search. |
| `GuardDutyPart` | The worker's accepted assignment, current phase, bound area revision, patrol cursor and last verified position for resuming. Read the actual cell from the actor. | One worker can change from yard duty to road duty after release. |
| `PatrolGoal` | Chooses the next legal post, pause or return from current duty. Rebuildable from saved progress. | A circuit of local inspection points with no caravan. |
| `GuardResponsePolicy` | Evaluates a specific observed incident, beneficiary, threat, pursuit limit and permitted response. | A host protecting a visitor under local rules. |
| `GuardCoverageRules` | Answers whether a particular actor can respond here and now. Exposes permitted forecasts and reports separately. | An independent traveler can evaluate a stop. |

Use the proposed `KnownRoadsPart`, `JourneyPart` and `JourneyClockPart` for geography, transit and due work. `DispatchPart` may request a watch or use public knowledge of one. `ShipmentLedgerPart` keeps freight obligations only. `IShipmentGuard` checks commercial permissions. Neither the clock nor a route needs to know who sold the guard a spear.

### Binding to a changing road

1. Pick a contiguous stretch of current ground between recognizable points. Identify locations by zone, X, Y and `WalkLevel`. Distinguish repeated visits to the same square. Verify both directions, permitted standing cells, the relief approach, a safe exit and a realistic return time. A post can be a single point.
2. Give a shared physical section one identity across the lines using it. Separate concurrent slots require distinct workers and wages. A road ID alone cannot identify a watch. Patrol bounds confer no right of way, private door access or exclusive possession of a cell.
3. Recheck the actual terrain before each action. A temporary detour can leave the watched stretch. If it does, the detour gets no inherited protection. If the original patch remains safe and useful, keep the contracted patrol there.
4. If the post becomes unreachable, report the break, withdraw safely and pause unsupported service. Changing endpoints, duties or cost requires a permitted revision or fresh consent. Retain prior terms and earned pay. A missing or incompatible section suspends only the affected assignment.

## From an opening to a paid shift

### Hiring and renewal

A sponsor can ask for a one-off shift or recurring coverage. Show the section, hours, duties, number of posts, pay, travel requirements, renewal window, end date, total cap and the sponsor's maximum share. Distinguish a pledge, an accepted shift and a confirmed arrival. A standing request may have no takers.

**One way to hire.** Ask an available worker directly or speak with the coordinator of a known watch. Choose the landmarks and hours, then offer to cover a vacancy, add a second worker or share the bill. Before acceptance, show what will be charged now, any future limit, unmet contributions and who has agreed to work. Afterward, the same conversation can show the next appointment, the last report, receipts and an option to stop renewal. An NPC evaluates the same offer without opening a player menu.

**One opening, several proposals.** Identify the opening by issuing post, area revision, absolute window and staffing slot before selecting any agreement. Direct, coordinated and pooled bids for it share this key. Check overlapping intervals on the same post and slot even across revisions. Rank viable bids by the principal's needs, arrival feasibility, terms and a stable tie break. Joining a booked watch changes only an authorized future allocation. A simultaneous extra hire needs a distinct slot and budget.

- **Inspect.** A player menu or NPC bid reads consent, fitness, equipment, access, reachable departure, other commitments, tender, protected spending and grant headroom. Read only existing facts. Leave site creation, time reconciliation, callbacks and claims out of the quote. Mark unresolved vetoes as conditional. At hire and renewal check willingness using [underlying allegiance](../../Assets/Scripts/Gameplay/AI/FactionManager.cs#L175). Protection under the cloth can prevent a fight without making an enemy willing to serve.
- **Book.** Revalidate parties, versions, positions and time conflicts. Claim the opening, worker interval, agreed equipment and funding together in the caller's short transaction. Run any veto callbacks under those claims and recheck facts without callbacks at commit. An expired quote, withdrawn share or competing hire leaves no partial booking. Never reserve the patrol area.
- **Travel.** Include approach, handover, recovery, rest and return in the shared worker availability check. The accepted duty keeps the worker and agreed equipment committed through safe return or explicit physical release. A roster reads that commitment. Canceling a shipment on a shared trip cannot free the hauler for a watch. Block conflicting porter, party, post, escort, care and local jobs in either order. Recheck a later job's reachability after delays.
- **Serve.** Check in by physically reaching a valid post, inside the agreed interval, ready for duty. Record interruptions and resumptions when they occur. A late arrival serves only the time remaining. A guard may decline unsafe work. Another eligible guard can accept a separately identified replacement for the unserved remainder.
- **Close.** End command authority at expiry and release the slot. Settle earned pay and unused shares when the terms allow, keeping disputed amounts held. The worker still has to get home. Ending renewal prevents further bookings. It cannot erase a booked shift, move the worker or reclaim earned wages. Use explicit cancellation for an accepted booking.
- **Review.** Revisit at the next window or when a relevant blockage changes. Require a fresh affordable booking within remaining consent and budget. Expired, insolvent or understaffed requests remain visibly vacant. A missed opportunity creates no retroactive labor.

### Time, handover and actual service

Use [WorldClock](../../Assets/Scripts/Gameplay/Turns/WorldClock.cs) and the project's [one timeline](TRADE-ROUTE-IMPLEMENTATION.md#one-timeline). The current day has four equal bands of 3,000 ticks. Authoring can offer named bands. Store validated absolute start and end ticks for each accepted shift, including Dark across dawn. The start counts and the end is exclusive. Adjacent shifts share one boundary. Process every due boundary during rest or map travel, even if the final band equals the initial band.

```text
                      Dusk starts                         Dark starts
Old watch    ────────────┤                                    │
Relief walks       ──────┼──────────┐                         │
Post                     │ vacant   ├── relief on duty ───────┤
                         │          │                         │
Pay for relief           │          └── qualifying work only ─┘
```

At each boundary credit elapsed service from the prior state. Close the ending interval before admitting a successor. Recheck the relief's actual position and readiness after committed movement. Two workers can be present, but only one earns the same slot at a time. The old guard can stay only under an authorized, affordable extension with time to return. Otherwise the post lapses. If combat extends beyond a shift, finish committed effects and preserve self-defense. Extra paid time requires its own agreement.

**Changing guards.** Give each accepted assignment a start, agreed end, check-in deadline, cancellation terms and an effective release tick. A missed deadline can end an appointment under its terms. If a replacement starts at tick T, the previous assignment must end by T. Reject a stale check-in from the original worker. Recheck the current assignment before voluntary actions, including a queued return to post. Early release never shortens the original duration used to price that assignment. Treat an extension as a new authorized interval. Record a return journey separately.

Keep three distinct answers.

- **Scheduled** means the post has a booking. A dispatcher may plan around a communicated schedule and expected arrival.
- **Serving** means the guard is doing agreed work. A quiet watch spent alert and an authorized response both earn pay. Commute, sleep, unexplained absence, incapacity and time after expiry earn none under the trial terms. A guard helping a casualty can still be working while temporarily unavailable to another traveler.
- **Able to help** depends on actual position, perception, reach, current action, fitness, local rules and the specific danger. A patroller at the far end cannot immediately protect both ends. Never apply an area-wide defense bonus, automatic interception, damage reduction or replacement for safe footing.

### Pay and shared funds

Start with whole drams and a fixed maximum wage for the shift. Reject unsupported terms at quote. An approval limits the payer, purpose, amount and term. Combine contributions by actual purse, validate each grant and total gross affordability, and reject duplicate pledges or self-dealing. A town requires a designated funded account and authorized signer. No draw from ordinary residents, quest money or a player's wallet by implication.

At booking debit once into the applicable held balance. Include each payer's refundable share in its retail floor and exclude it from spendable funds. A guard stays outside merchant upkeep unless independently eligible. Enforce both per-shift limits and a cumulative cap over the authorized term. Count outstanding holds, pending refunds and incurred costs once across posts, renewals and replacements. An earned but uncollected wage is still a cost. Only a returned, unearned share restores that much headroom within the grant.

At close, take the union of qualifying intervals inside the original window, clipped at release. Multiply the agreed maximum by the fraction served and round down **once per assignment** under the trial rule. Divide the earned cost proportionally among contributors using whole drams, largest remainders first and stable payer keys for ties. Refund each unused share to its source. Never pay per kill or successful delivery.

| Example · one 3,000-tick shift | Merchant A | Merchant B | Warden | Held |
|---|---:|---:|---:|---:|
| Reserve six drams | −4 | −2 | 0 | +6 |
| Serve the last 1,500 ticks and settle | +2 | +1 | +3 | −6 |
| Net change | −2 | −1 | +3 | 0 |

These are proposed test values. A full quiet shift earns six. A no-show returns six. If the worker instead leaves after serving the first half, the same three drams are earned. Once the other three are returned, up to three can fund a separately approved replacement for the remainder under a six-dram cap. A consent change cannot enlarge another sponsor's contribution.

Use [InventoryTransaction](../../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs) for final checks, deferred purse changes, reversible agreement writes and post-commit news. Link each accepted assignment to the opening and agreement. A replacement gets its own assignment. Key each settlement by assignment, obligation and beneficiary, reusing that key on retry. If a payee dies, a payer vanishes or a wallet cannot accept credit, retain the sum once as a named unpaid liability for lawful collection. Preserve unrelated payments and never rebook held money. A failed transaction leaves prior claims and balances intact.

**Two bids can share one transaction.** A ten-dram purse can fund two three-dram bookings, but a three-dram grant can cover only one. Each owner counts provisional uses across nested callers or rejects a conflicting second use. Include purse, grant, opening, worker interval, equipment, escrow and receipt key. A repeat [claim by the same transaction](../../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs#L87) is possible, and [net wallet validation](../../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs#L183) cannot enforce a grant. On outer rollback discard all provisional uses.

## Patrol, response and news

A guard walks between assigned positions, pauses to observe, warns approaching travelers and returns after a bounded response. Existing health, injuries, treatment, food, shade, rest, visibility, hostility, truces and movement rules still apply. A threatened guard can flee. A displaced guard must physically return before claiming presence.

1. Observe a local threat, casualty, abandoned load or credible call. Record who perceived what, where and when. A missing-person report is a lead. A friendly stranger carrying a crate is insufficient evidence of theft. Treat a sponsor's accusation as testimony. [Ally alerts](../../Assets/Scripts/Gameplay/AI/CombatTacticsPart.cs#L331) can mark a personal enemy. Never copy a caller's feud into a guard's lasting hostility. Preserve existing independent grudges.
2. Choose one legal action on the guard's own turn. Recheck current peace, truce and local authority for each intervention. Warn, call an available neighbor, intervene, assist, guide someone to the edge, withdraw or seek care. Require actual supplies and consent for treatment. Aid grants no title, opening right, search power or cargo recovery permission.
3. Pursue only an observed target within the assigned limits. Recheck voluntary steps, tactical sidesteps, door use and child goals. A separate self-defense or escape action can leave the area. Once a threat escapes, use its last observed position, tell someone or return. A neighboring patrol responds only to its own perception or a report that reaches it.
4. Rejoin the patrol if fit and still employed. Report an injury, absence or vacancy through witnesses and existing communications. Loss of a guard can trigger a funded search or replacement. Lost cargo and a missing porter still have their own outcomes.

A warden who saw the missing oil porter turn west could redirect a real searcher. The player might later hear a correction from a traveler who met the porter on the old route. Keep the original incident, source, observer, time, delivery and correction links. Two retellings of one sighting count as one source. A stale lead arriving after a correction cannot reopen a settled rescue, move the flask or pay a second reward.

**Who knows about a gap?** A roster can publish an unfilled opening. A missing guard stops providing help immediately. A remote coordinator learns only from a delivered report or a missed check-in. The latter establishes that confirmation is overdue. Apply that distinction to renewal, replacement and settlement. Hold a disputed remainder until the agreed deadline or a verified early release. A refund, vacancy or replacement bid must never announce a hidden casualty.

From the first offscreen action, separate what happened from what each witness can see or hear. Check the audience of immediate and deferred messages, sounds, effects, map changes and announcements. [Combat messages](../../Assets/Scripts/Gameplay/Events/MessageLog.cs#L126) and [spills](../../Assets/Scripts/Gameplay/World/DestructionSystem.cs#L423) can reach the global log independently of the roster. Keep real attribution, visible results and local testimony even when no player receives the news.

### Independent choices and player businesses

At a review, a merchant compares known attacks, delay, lost goods, traffic and affordability with waiting, pooling resources, lighter loads, escorts and a different route. Towns can prioritize shared bottlenecks or essential arrivals. Compare marginal benefit once per physical stretch. Keep agreed expenses separate from estimated risk. A decline in traffic can make renewal unaffordable. A later harvest, paid job or safer approach can justify reopening. Run these decisions with no player present.

For example, two merchants learn about attacks at the same turn. Each can afford part of the wage. The first requests contributions and names a coordinator. The second sees the remaining cost, checks when its porter would pass and pledges only if the hours help. An unaffordable shortfall leaves the request open until its deadline. A town can cover it if the terms and public budget permit. If the parties disagree, either merchant can send a later delivery instead. Keep guard identities, home, equipment, injuries and other work through each review.

A porter checks expected coverage **when they would reach the section**. Use published hours and dated local intelligence, then react to actual conditions on arrival. A known staffed post can affect the choice between otherwise viable walks. A rumor cannot authorize a lethal crossing.

Offer the player the same one-off and recurring purchases, a capped contribution and a way to stop future funding. Show the last confirmed check-in with its age, never a hidden live location.

**Taking relief.** The player serves on ordinary player turns only. Waiting alert on duty counts. Before a successful [rest](../../Assets/Scripts/Gameplay/Settlements/RestSystem.cs#L133) or map departure advances time, close the player's eligible interval at that boundary. A veto or failed payment leaves service unchanged. Sleeping on the post itself earns nothing. Require a fresh physical check-in to resume an eligible assignment. Never hand player actions to the absent-worker simulation.

**Supplying the watch.** Offer equipment, meals, beds or a guardhouse under separate grants. A paid treatment shares the caller's transaction for permission, supplies, effect, receipt and fee. Keep the outcome tied to the saved action on retry. NPC lodging schedules a wake time through the shared clock without advancing the world. A private provider needs real workers and authority to sublet their time. Removing a provider leaves existing liabilities, safe returns and independent hiring intact.

## Absence and continuity

- **World start.** After the seed survey bind an opening patrol to one real, funded occurrence. It uses that slot's first window. Save its deadline and next review. Set location, patrol cursor and remaining action cost from the same validated approach. Begin service only with verified presence. If placement fails, keep the worker at the actual departure point or hold the appointment without double booking. Stagger relief. Keep old saves opt-in with no backpay, fabricated reports or forced personnel.
- **Shared approach.** When work competes for one square, compare eligible requests together using saved priority, waiting age and stable keys. Revalidate the winner on its own action and release the short claim on success, failure or interruption. Preserve tactical order. A player or hostile taking the square can force a wait or replan. Never hold a crossing through unrelated combat or conversation.
- **One simulation.** Transfer the same NPC, energy or debt, decision state and last action between active and distant authorities. Distinguish actual movement, a blocked attempt that spent energy and a refusal before acting. Apply base cost, maximum applicable footing surcharge and consequences once. Resolve each due change chronologically, including repair expiry. If combat lacks offscreen support, use a supported wait, retreat or unresolved incident. An unresolved interval yields no automatic protection, deaths or pay.
- **Continue.** Preserve assignment IDs, revisions, slot claims, admitted worker windows, open and closed service intervals, next due time, funds and receipts. Resolve cells, references and the calendar before rebuilding due indexes. [SaveSystem](../../Assets/Scripts/Gameplay/Save/SaveSystem.cs) can restore goal stacks. Reconcile an existing patrol and its children with their assignment before rebuilding a missing goal. Keep unrelated behavior. Preserve deterministic decisions independently of a newly initialized brain random stream.
- **Retirement.** Keep workers, possessions, pending reports, recovery references and unsettled claims reachable through unload, regeneration and death. Compact resolved detail only when durable evidence still rejects old payments, refunds and rewards after Continue. Disable new hiring and renewal independently. Keep the shared clock, settlement and recovery available until the last duty and claim are resolved.

## Proving a watch works independently

Use one sentry at a yard without a trade ledger, then move the same worker onto a road shift after release. Add two merchants, delay relief and let a third party ask for help. Cancel the shipments, keep the sponsors and repeat. The guard can still earn a quiet wage. Remove the watch and run ordinary freight. Use the [iteration exits](TRADE-ROUTE-IMPLEMENTATION.md#road-wardens) for acceptance.

| Stage | Decisive comparisons |
|---|---|
| W01–W04 | Start with the [pursuit and passive guard cases](../../Assets/Tests/EditMode/Gameplay/AI/ComposableEncounterTests.cs#L15). Compare a fixed guard, worksite guard and unassigned worker. Try the right coordinates on the wrong floor, a child pursuit beyond the limit, withdrawal and return. |
| W05–W10 | Drive explicit intervals in a local fixture without a second scheduler. Compare quiet service, interruption, exact relief and successive replacements. Try an unwilling applicant under truce. Race direct, group, town, player and mixed bids. Test nested and separate bookings in both orders, duplicate closes, two signers, outer rollback and Continue. Split W08 into earned, refunded and uncollectible outcomes. Repeat the budget checks on an unrelated repair. |
| W11–W14 | Repeat the timing and renewal cases on the shared clock. Reverse worker registration at a contested landing. Compare a long rest, split travel and Continue. Divert a guard to a casualty as two strangers arrive. Compare a false accusation with witnessed aggression and reload after truce expiry. Leave a cached zone before a kill, delayed injury or spill. Check the saved log and roster before and after news arrives. A road revision alone cannot move the watch. |
| W15–W16 | Repeat 34 and the staffed, delayed, interrupted and vacant cases without player support. Compare player sponsorship separately. At W16 test alert waits, sleep in place, vetoed paid rest and map travel across Continue. Remove each supplier mid-commitment and verify other traffic, earned pay and safe returns. |

**When freight and patrols meet.** Keep foot patrols eligible for independent release. After C15 and W15 both qualify, the later qualifying track records the [joint comparison](TRADE-ROUTE-84-REVIEW.md#one-end-to-end-test-of-composition) before enabling both wherever they could meet, including detours and unrelated sponsors. Qualify the entire world if that area cannot be bounded. A guard still helps a lawful stranger regardless of route ID.

Compare the same legal load with no watch, staffed duty and late relief. Strand a locked sled during handover, Continue and delay the report. The guard may help without a key. Repair requires separate authority. Under identical equipment the same blow has the same physical result, although help could avert the blow. Use a payload legal with and without fittings for that comparison. Record an overweight refusal separately. Stop new hiring and freight mid-trip and verify existing obligations can finish.
