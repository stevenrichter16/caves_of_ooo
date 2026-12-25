# Caravan protection on the trade roads

**Implementation plan · 25 December 2026 · `codex/caravan-protection`**

[Trade handoff](TRADE-ROUTE-HANDOFF.md) · [Road Wardens](TRADE-ROUTE-WARDENS.md) · [Design principles](../SYSTEMS-DESIGN-PRINCIPLES.md) · [Warden tests](../Verification/AutonomousTrade/Wardens.md) · [Renewable trade](TRADE-ROUTE-RENEWAL.md)

Follow Nell out of Sill carrying lamp oil to Quillhold. Recognize her escort. Watch a scrabbler approach, see the local warden leave the post to help, and see Nell seek safety. Walk on with the survivors, hear an account at the next counter, or take a paid escort job on a later trip. This must also work when the player never takes a job.

Start with one existing porter and one optional escort on foot. A stationary watch protects a place and can help any peaceful passerby. An escort protects a traveler over an agreed leg. Either can exist alone. The first playable milestone is **a working rescue attempt at Sill’s existing post**, before adding any escort hiring.

**Deferred — new economic consequences for lost shipments.** Preserve current death, cargo custody, missed delivery, payment and recovery rules. Leave new loss penalties, replacement goods, compensation and price or supply changes for a separate decision. Escort wages pay for work performed.

## Review findings

The seed 64 audit used a local Play Mode snapshot. One chunk north of Sill, a naturally occurring marlback scrabbler pursued Nell. She struck and stunned it, then died. In a separate test, a scrabbler placed beside her at the watch killed her while Rowan stood on duty one tile away. He made zero intervention attempts. The 130 passing tests from that audit did not cover this combination.

The second review checked plan `fd0b2ba44` against the code based on `6f9349af2` and the recorded turn positions. The geometry and payment examples below are design checks. Gameplay acceptance remains open.

| Gap in the original plan | Implementation decision |
|---|---|
| The [founding test](../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Wardens.cs) keeps traffic out of the post. The [combat test](../../Assets/Tests/EditMode/Gameplay/AI/RoadWardenEncounterTests.cs) gives the guard a larger patrol. Neither exercises a rescue on the generated road. | Keep the idle post off the road. Test the real appointment, guard, porter and response together. |
| A guard can spot a threat and still have no legal step. A response can also take longer than the traveler has left. | Test the first move, the strike and the outcome separately. Keep an authorized responder able to get home after shift expiry. |
| [Travel parties](../../Assets/Scripts/Gameplay/World/Travel/TravelPartyPart.cs) coordinate crossing permissions and waits. They do not maintain formation and their enrollment excludes players. | Give each NPC an independent journey. Track local proximity and separation explicitly. Keep players on manual controls. |
| Detours can change the next required stop’s step number without changing the road revision. | Identify the contracted leg by the actual duty, direction and required visit. Resolve current steps only when acting. |
| A recurring wage can drain a counter. Rounding can also penalize a guard for an ordinary crossing. | Protect operating reserves, price a clean trip and check that an uninterrupted escort can earn the advertised maximum. |
| News text can describe a body, but ordinary discovery does not currently create that report. The player may also find the counter blocked. | Test the chain from a real witness to an accessible speaker, including the case where the original carrier dies. |

## Delivery order

The checkboxes are acceptance tests for future work. Distances, time limits and pay examples are proposed pilot values. Put the terms on the assignment so other towns can vary them.

Prove the post response first. Visual work and reporting can proceed independently. Test an informal player rescue early. Before combining a watch and an escort, show how two different workers can be available and funded at the same time. Add player contracts after NPCs can complete a leg alone.

### 1. Make the stationary watch respond

Start an ordinary new game with roads and wardens enabled. Resolve the [published approach](../../Assets/Scripts/Gameplay/Economy/TradeFounding.Wardens.cs) from the booked road occurrence. Reproduce the incident on the implementation revision. Verify positions, clearance and action order. Keep seed-specific coordinates in the test.

**Why the first move matters.** At tick 80 Rowan was at (43, 1), Nell at (42, 1) and the scrabbler at (41, 0). With Nell holding her square, [cardinal patrol movement](../../Assets/Scripts/Gameplay/AI/PatrolArea.cs) and a two-step limit leave one candidate approach via (43, 0) to (42, 0), assuming both squares are legal. That last square is also Nell’s next step out of Sill. The earliest strike takes a third opportunity. Nell died at tick 110. A guard can react promptly and still be too late.

Keep `PatrolArea` for routine visits, handover and withdrawal. Bind a short response area to the approach and road revision. In the first test, protect the approach square and its two neighboring road steps. Permit movement up to two legal walking steps from the post in the same zone and on the same floor.

Use [GuardResponsePolicy](../../Assets/Scripts/Gameplay/AI/GuardResponsePolicy.cs) to check both parties. The guard must see a peaceful traveler and have independent grounds for hostility toward the visible threat. Require either a witnessed attack on the traveler or a creature hostile to that traveler within melee reach. The guard needs a legal position inside the response area, even if the attacker is just outside it. Preserve direct self-defense, personal hostility, local authority and truces. A rumor or sponsorship cannot authorize violence. Break ties by shortest legal path, then stable actor IDs.

Share the decision between [WatchVisitPart](../../Assets/Scripts/Gameplay/AI/WatchDispatchPart.cs) and [PatrolGoal](../../Assets/Scripts/Gameplay/AI/Goals/PatrolGoal.cs). The scheduled visit currently holds on a nonadjacent threat before the patrol can act. Distinguish a reachable closing step from an unsupported encounter. Recheck sight, hostility, fitness, duty and passage on every turn. Attempt one legal strike or take one checked step. On lost sight or authority, stop pursuit and return. Preserve existing self-defense and [committed attacks](../../Assets/Scripts/Gameplay/AI/CommittedMeleePart.cs).

Keep the assignment ID, phase, target and beneficiary IDs, return visit and cutoff on the worker. The scheduled patrol goal is temporary. Do not leave a pursuit target in the brain merely to remember it. That can block [scheduled turns](../../Assets/Scripts/Gameplay/World/Travel/JourneyEnvironment.cs). Clear only state owned by this response.

Update [coverage](../../Assets/Scripts/Gameplay/AI/GuardCoverageRules.cs) and [service accounting](../../Assets/Scripts/Gameplay/AI/GuardContractPart.cs) together. An authorized response off the idle square earns duty time. Count immediate help only when a legal strike is possible now. A busy responder cannot promise help elsewhere. End pay and response authority at expiry. The [return journey](../../Assets/Scripts/Gameplay/AI/GuardContractPart.Travel.cs) must still work after duty clears and from outside the patrol. `PatrolArea.NextToward` requires both squares on the walk. Provide a checked path back to the saved visit before normal handover resumes.

- [ ] Replay the seed 64 Sill incident with the actual post and roster. Log each eligible turn, beneficiary, chosen step or refusal, and the health of all three actors. On a clear approach the first eligible action closes distance or strikes. A sighting alone fails. If either candidate square is blocked, document the obstruction and test recovery.
- [ ] In a separate controlled encounter keep a reachable attacker in range. Verify the first eligible swing targets that attacker, with a deterministic hit case that damages it. Distinguish a miss and a veto from a hit. [The reaction code](../../Assets/Scripts/Gameplay/World/Travel/TravelerEncounter.cs) can spend an opportunity even when combat vetoes the swing. Verify no extra action or false hit report.
- [ ] Run a survivable encounter in both action orders. Allow a temporary fighting position on the road only when necessary. Once safe, the guard yields the lane at the first legal opportunity. Follow Nell across the boundary to one delivery. No displacement, false closure or repeated wait caused by the rescuer.
- [ ] Repeat with an unrelated peaceful traveler. A wall hiding the attacker, truce, neutral passerby, expired shift or unsupported destination prevents unauthorized pursuit. A second call cannot create a second action.
- [ ] Let the attacker flee, block the return and expire the shift mid-response. Unblock it after Continue. The guard returns, completes handover and becomes available exactly once. Check pay stops at expiry, a late return cannot displace relief, and the next shift can start.

### 2. Make the roles readable

Nell and Rowan share the blueprint `GleanersPorter`. Use an explicit role visual through the [visual catalog](../../Assets/Scripts/Presentation/Rendering/EntityVisualCatalog.cs) and existing art where suitable. Distinguish silhouettes or worn kit, including in motion. Keep appearance separate from combat permission. A uniform does not establish that someone is on shift.

- [ ] At normal zoom, identify the carrier and guard side by side without labels or color alone. Capture dawn and dusk in `Flat16x24` and `Previous`, including a handover and a moving escort. Check unrelated porters and disguises.
- [ ] Nearby [Look](../../Assets/Scripts/Gameplay/Economy/RoadReadout.cs) still shows the correct cargo, destination and direction on both legs. It distinguishes a posted warden, an accompanying guard and an off-duty worker when locally observable. No hidden cargo, remote positions or future schedules leak through the display.

### 3. Commission and walk one escorted leg

#### 3a. Offer and reserve

Use a later Sill departure. Before the [service window](../../Assets/Scripts/Gameplay/Economy/TradeServicePart.cs), a local sponsor can offer protection for a known exposed stretch or a fresh warning. Name the service, intended departure, traveler, meeting point, endpoint, check-in deadline, maximum pay and separation terms.

Offer only against an explicit grant on the sponsor’s own purse. Use [spendable funds](../../Assets/Scripts/Gameplay/Economy/WorkEscrowPart.cs) after protecting the next production and freight costs across services sharing that purse. Count pending and committed holds once. The opening watch has its own finite grant. For the pilot authorize one later escort from actual surplus. Recurring hires require a named source of continuing income and fresh authority when the grant runs out.

Leave time for a player to accept. At the recruitment cutoff consider willing local workers in stable order. Allow enough lead time for the approach and eventual return. An unanswered offer holds no money or worker. Use an off-duty qualified worker for the first escort. If Rowan is the only candidate and already booked, keep the watch staffed and the shipment independent.

Use a separate escort agreement on the commissioning ledger. [GuardContractPart](../../Assets/Scripts/Gameplay/AI/GuardContractPart.cs) currently owns one fixed staffing slot. Reuse [worker availability](../../Assets/Scripts/Gameplay/AI/WorkerCalendarPart.cs), [work grants](../../Assets/Scripts/Gameplay/Economy/WorkGrantPart.cs), [bids](../../Assets/Scripts/Gameplay/Economy/SharedFundingPart.cs) and [receipts](../../Assets/Scripts/Gameplay/Economy/WorkReceipt.cs). In one transaction validate consent and terms, reserve the worker through expected release, and hold the maximum wage. Revalidate before commit.

A proposal refers to an upcoming departure. Bind it to the actual worker, owner, work ID, direction and destination visit only after [freight commits](../../Assets/Scripts/Gameplay/Economy/FreightCircuit.cs). If the window passes without a match, the carrier changes or a pickup replaces the agreed delivery, cancel the escort. Refund the unearned balance and release or return the worker. Do not attach it to the next shipment.

Give each pending agreement a unique [scheduled review](../../Assets/Scripts/Gameplay/Turns/TurnManager.Appointments.cs). The scheduler sorts due reviews by ID and runs them before traveler actions. Use a committed booking result and recheck at check-in. A review cannot move an actor or assume a later callback already ran. Define intervals as start-inclusive and end-exclusive. At the same tick, close the old interval before the next one earns time.

- [ ] Observe a funded NPC pairing in an ordinary game without player hiring. Record the reason, payer, cash reserve, willing worker, duty and wage hold. Verify a second request against the same purse cannot spend that reserve.
- [ ] After acceptance, suppress the intended departure or substitute a pickup. Run the escort review on either side of the freight review at the same tick. Repeat across Continue and a clock jump. Expect one refund, no phantom escort and no attachment to a later duty. A failed escort booking cannot undo valid freight.
- [ ] In separate runs remove funding, deny consent, overlap a watch in both booking orders, race two applicants and veto after reservation. Only one valid assignment can commit. Failed attempts leave no partial claim, calendar entry or debit. Otherwise viable freight can depart unescorted.

#### 3b. Meet, accompany, separate and return

Require a physical meeting before the check-in deadline. Use separate reachable squares clear of loading and through traffic. A ready traveler waits only within the agreed departure window. If nobody checks in, close the assignment and refund it. An escort already walking to the meeting still has to return.

Keep an NPC escort’s [journey](../../Assets/Scripts/Gameplay/World/Travel/JourneyPart.cs) independent of the carrier’s [freight stops](../../Assets/Scripts/Gameplay/Economy/FreightStopsPart.cs). Each actor pays for their own steps and has their own passage rights. Never add another visit owner to the porter.

Use party crossing checks only after both NPC journeys are enrolled and both consent. The issuer can hold only one travel party. If the issuer already has a party, decline the pairing and preserve the existing group. `MayProceed` can allow a crossing while the second traveler is still far away. Check actual contact separately. Bound each wait by the reunion and freight deadlines, clear the landing for the follower and end the wait if either loses permission. Handle regrouping before the [blocked step check](../../Assets/Scripts/Gameplay/World/Travel/JourneyPart.Action.cs) so waiting cannot create a false obstruction.

Give the agreement a stable ID and record phases and paid intervals there. Reuse the response rules from step 1 around the visible traveler. Neither role grants authority over the cargo.

| Phase | Behavior and exit |
|---|---|
| Accompanying | Require sight on the same floor within three legal steps for the pilot. Keep the next step, doorway and counter clear. Adjust to a witnessed detour. Never chase a threat across zones. |
| Separated | Suspend protection and pay immediately. Try the last agreed meeting point or far side of the crossing until the original reunion deadline. Resume on renewed contact with the same traveler on the same leg. A failed search cannot extend the deadline. |
| Service ended | Stop accrual on arrival, expiry, timeout, cancellation or death. Detach the matching party links and settle once. Closing a record cannot tell an absent NPC what happened. A living NPC may still owe a physical return. |
| Worker released | Close the NPC’s own journey at a valid endpoint, then free its calendar reservation. A late return blocks a conflicting start. A dead worker cannot be scheduled again. |

[Journey release](../../Assets/Scripts/Gameplay/World/Travel/JourneyPart.cs) normally requires arrival or an unstarted trip. On early termination, plan a legal return from the actual position under the same work claim. If blocked, retain the claim and retry. The agreement must still close and settle if the [scheduler](../../Assets/Scripts/Gameplay/Turns/TurnManager.ScheduledWork.cs) removes a dead participant before their next turn.

- [ ] Cross a zone boundary in both movement orders. Take a narrow detour and pass another traveler. The escort responds to a threat after rejoining on the same leg. Verify neither actor moved the other. The escort cannot duplicate the load or sign for freight.
- [ ] End the agreement mid-route by timeout and separately by each participant’s death. Verify party cleanup on the surviving worker and issuer. After a blocked return clears, a living guard can accept a new job. A dead carrier’s existing custody and recovery rules still apply.
- [ ] Refuse passage to the escort alone. Verify absence of protection and pay during separation, then test reunion before cutoff and independent onward travel after timeout. Neither actor teleports, follows a hidden position or gains the other’s permissions.
- [ ] Hand over to a separately booked relief guard at the agreed time and place. A late replacement leaves a real gap. No overlapping pay for one slot.
- [ ] Repeat on a second generated route. Demonstrate a watch with no shipment, an unescorted shipment, an escort without a watch and a simultaneous watch and escort staffed by different people. Label any fixture used to supply the second worker.

#### 3c. Settle service once

Quote NPCs and players the same way. Estimate the eligible time for an uninterrupted trip using the legal path, both travelers’ pace, load and footing. Exclude unavoidable gaps while crossing zones in sequence. Show the maximum wage, eligible ticks and early-ending rule. Require positive pay and positive eligible time. Freeze the terms at acceptance.

Count alert accompaniment and authorized response on the traveler’s behalf within the signed window. Close an interval before changing eligibility. Exclude approach, separation, sleep, incapacity, blocking the traveler and travel home. A detour cannot raise the cap.

Pay `floor(maximum wage × min(eligible ticks, quoted eligible ticks) / quoted eligible ticks)` whole drams. Sum disjoint intervals and round once using wide integer arithmetic. Keep existing post wages unchanged.

- [ ] For a test quote of 6 drams over 60 eligible ticks, 40 eligible ticks earn 4 and return 2 to the payer. Zero service returns all 6. Full or longer service earns at most 6. Split the same service across a save and a reunion. The totals must match.
- [ ] For a clean 60-tick trip with one planned tick apart at a crossing, quote 59 eligible ticks. At a cap of 6, all 59 earn 6 and 58 earn 5. The tick apart earns nothing. Compare with an uninterrupted trip on a generated route and verify full pay is attainable.
- [ ] If a credit fails, retain the amount against the original hold, including wages owed to a deceased worker. Reconcile the initial hold with wages paid, refunds returned and amounts still held. Repeated close, refund and collection attempts cannot pay twice.

### 4. Give the traveler a way out

Extend [traveler safety](../../Assets/Scripts/Gameplay/World/Travel/TravelerEncounter.cs) and the existing [retreat and detour rules](../../Assets/Scripts/Gameplay/World/Travel/JourneyPart.Detour.cs). Use a bounded local search for a reachable guard, accompanying escort or known refuge that reduces exposure. Recheck the next square and destination each turn. If no safer move exists, retain self-defense or wait as appropriate. A posted shift alone tells the traveler nothing about the guard’s current ability to help.

The journey reaction loop currently tries Parts in attachment order. Choose one safety response before optional shopping or reporting. A committed step, strike or charged wait ends that opportunity. Respect existing incapacitation and rest rules.

Prefer retreat along the itinerary. The existing visit owner alone approves diversions and handovers. Respect pending exchanges, attached cargo and workers without diversion authority. For temporary flight, save the departure occurrence, duty, direction, next required visit and return intent. Use [ordinary rejoining](../../Assets/Scripts/Gameplay/World/Travel/JourneyPart.Action.cs) for small displacements and a checked path back for longer retreats.

A committed detour can [move the counter index](../../Assets/Scripts/Gameplay/Economy/FreightStopsPart.Roads.cs) while preserving the road revision. Resolve the agreed visit by its order on the same duty and leg. Revalidate the remaining path after a change or Continue. Never rewind the freight cursor to a stale index. Only an escort in contact can learn a changed path from the carrier.

- [ ] Compare the same attack with reachable protection, a wall, an absent guard and no escape. The traveler takes the safer legal route when available and can still fight when cornered. A new threat or locked door invalidates a planned step.
- [ ] Block the return path, save, reload and clear it. Verify the same person resumes the right occurrence with the same lot and deadline. Verify one handover, one charge per step and no oscillation between danger and refuge. Test a path that visits the same coordinate twice and a cargo assignment that forbids diversion.
- [ ] Adapt the [small obstacle test](../../Assets/Tests/EditMode/Gameplay/World/Travel/WayReportsTests.cs) to the escorted trip. Move the same required stop from index 4 to 6 without changing the road revision. Save after the change. Service must continue past 4, end at the actual stop and leave one freight receipt. A rolled-back detour keeps the original stop. No second payout on the return leg.

### 5. Turn witnessed events into road news

Use committed [combat events](../../Assets/Scripts/Gameplay/Combat/CombatSystem.cs) and local perception. Capture the death location before removal. The existing shaken reaction is limited to passive witnesses. Both active guards and travelers need a chance to record what they saw. On an ordinary local observation, check visible corpses for a valid source identity. Keep work bounded to nearby candidates.

| Evidence | What a speaker may say |
|---|---|
| Saw an attack | Known location and time, with identities only for participants the witness recognized. No claim of death. |
| Saw someone die | Observed death. Attribute a killer only with direct supporting evidence. |
| Found a body later | Where the body was found and an identity if established. No inferred attacker, cause or time of death. |
| Heard another account | Preserve the original observation time and source. Mark the account as secondhand. |

Version [WayReportsPart](../../Assets/Scripts/Gameplay/World/Travel/WayReportsPart.cs) and its validation together. Preserve version 1 records and [searches](../../Assets/Scripts/Gameplay/Economy/SearchCommissionPart.cs) for `Seen` and `Fallen`. Track an incident separately from the subject’s whereabouts and the state of the road. Use the same topic rules for observation, correction, sharing and conversation. Two witnesses can remember the same incident without inventing two attacks. Retain each source’s limits on disclosure.

Relay through a [physical meeting](../../Assets/Scripts/Gameplay/World/Travel/CarryReportPart.cs) or freight handover. A surviving guard needs a reachable listener and a chance to speak on return, even if the carrier died. Prefer a fresh, unshared warning over a routine sighting. Share at most one report per exchange. A missing listener cannot delay release.

[“What happened on the road?”](../../Assets/Scripts/Gameplay/Conversations/RoadNews.cs) currently falls back to a reopened passage for other kinds. Give each supported event explicit text, skip unknown kinds and recheck the selected report when asked. Name a recognizable stretch or landmark when known. Keep internal IDs private.

- [ ] Let an NPC witness an attack, survive it and reach a merchant. Repeat with a death and separately with a later corpse discovery. In each case enter the conversation through the ordinary player interface. Verify the day, location, event and attribution against the witness’s actual knowledge.
- [ ] Give two witnesses different views of one attack. Relay both accounts. A newer sighting of the traveler and a closure on the same square retain their own meanings. The attack cannot reopen the passage, identify an unseen killer or authorize violence.
- [ ] An unseen event, private report or failed exchange creates no public account. Refuse a stale dialogue choice. An older account cannot override a newer correction. Relay, reload and revisiting the same body cannot refresh the original one-day lifetime or create a second memorial. After the body moves, a new witness can report only the new discovery site and any known identity. Without a visible corpse there is no discovery.

### 6. Let the player rescue someone or take the job

Spontaneous intervention uses ordinary combat, aid and faction rules. For paid work, expose a funded opening through an accessible local counter. Preview the traveler, meeting point, deadline, destination, maximum wage, qualifying service and what happens on separation. Recheck the offer on selection. Show check-in, loss of contact, reunion, completion and the final payment or outstanding claim.

Use [player relief](../../Assets/Scripts/Gameplay/AI/PlayerWatchPart.cs) as a reference for availability and interrupting paid time. Track player presence through movement and turn events. Never enroll the player as an AI walker. Close eligibility before successful sleep or world travel advances time. A failed rest or canceled action leaves the interval unchanged. Crossing a local zone edge on foot follows the same reunion terms as an NPC crossing.

- [ ] Rescue a stranger without a contract. Verify the survivor can resume travel and the player receives no contract wage. Decline or ignore a paid offer and let an eligible NPC take it.
- [ ] From a normal save, accept, meet, travel across a boundary, help or stand watch on a quiet leg, and collect once. Repeat with a missed meeting, abandonment during a fight, death, sleep and a stale offer already taken by someone else. A player who runs ahead earns nothing while waiting out of contact. The displayed receipt must match the time served and purse changes. No paid action may force player movement or advance a freight stop.

## Related work and acceptance criteria

Treat these as separate changes. Address access and news corrections alongside the relevant player tests. Keep hospitality optional for caravan protection.

- [ ] **Counter access.** Nell occupied the last free approach to Sill’s provisioner after returning. Check [counter stances](../../Assets/Scripts/Gameplay/Economy/ShopSupplyPart.cs) at handover. Let an idle worker step aside when legal and walk back for the next booking. Reach the provisioner without moving an NPC through debug tools. Leave the next departure viable. With every exit blocked, wait and retry without displacing anyone.
- [ ] **Reopened passages.** On a later visible visit, recheck a known blocked square. With the original obstacle removed, a witness can carry a dated correction to a merchant who knows of the blockage. Removing it out of sight produces no announcement. A passing creature cannot create a false closure.
- [ ] **Water.** Investigate limited travel exposure for susceptible workers. Preserve adapted residents and current player rules. Observe an eligible traveler become parched and buy one drink from a stocked [roadside offer](../../Assets/Scripts/Gameplay/Installations/RoadsideHospitality.cs). Verify the water charge, relief, payment and receipt. A healthy traveler passes by.
- [ ] **Overnight rest.** Investigate an optional short walk to a known offered bedroll. Test an eligible night arrival from off the roll, a competing guest, withdrawal and a blocked door. Charge once on successful check-in. A refused or unavailable roll earns no fee. Resume at dawn after Continue. Retain existing meal and dressing transactions.

## Verification before release

| Check | Evidence required |
|---|---|
| Turn ownership | Exercise the [active](../../Assets/Scripts/Gameplay/Turns/TurnManager.cs) and [scheduled](../../Assets/Scripts/Gameplay/Turns/TurnManager.ScheduledWork.cs) paths. Change Part order, veto a step and cross a zone boundary. Allow one action per opportunity. Charge time and footing once. |
| Distant play | Use a stationary observer and an absent player in matched supported contacts. Split a clock advance at check-in, contact and expiry. Match decisions, energy, location, service and funds under the same inputs. For [unsupported encounters](../../Assets/Scripts/Gameplay/World/Travel/JourneyEnvironment.cs), pause action and accrual, preserve deadlines and resume when supported. No invented attacks, witnesses or outcomes. Record any change in threat behavior caused by the player. |
| Save integrity | Compare continuous play with Continue before check-in, during response and separation, on return and either side of settlement. Restore identities, terms, claims, reports and deadlines before the next action. Handle dead or missing participants without substitution. Load an older save without new bookings, reports or retroactive pay. |
| Network health | Compare escorts on and off with the same watches and no player help. For all six services track delivery gaps, consumption, homecomings and each payer’s reserves. Reconcile wallets plus committed holds. Explain each new stall. Reject leaked claims, stranded workers and recurring fees that starve viable services. |
| Actual use | Count offers, hires, check-ins, separations, settlements, returns and overdue releases. Show a funded trip from offer through release and a no-hire control. For recurring hires show completed jobs early and late, bounded saved history and no buildup of unresolved claims. A run with no hires tests only the fallback. |
| Long-run comparison | Before enabling recurring hires by default, repeat the [32-seed study](../Verification/AutonomousTrade/Renewal/Benchmark/README.md) through day 1,095 and the [long-run comparison](../Verification/AutonomousTrade/Renewal/Decade/README.md) through day 3,650. Compare each service and seed with a fresh control on the same revision. Historically 177 of 192 pairs sustained trade. Report new stalls and recoveries separately, even if totals match. |
| Player experience | Capture the generated post, traveling pair, intervention, aftermath, accessible conversation and receipt at normal zoom. Label staged and natural encounters separately. Include an ordinary trip with no forced positions, reports or dialogue and an NPC rescue attempt without player help. |

Extend the existing [watch](../../Assets/Tests/EditMode/Gameplay/AI/RoadWardenResponseTests.cs), [travel party](../../Assets/Tests/EditMode/Gameplay/World/Travel/TravelPartyTests.cs), [traveler](../../Assets/Tests/EditMode/Gameplay/World/Travel/TravelerEncounterTests.cs), [news](../../Assets/Tests/EditMode/Gameplay/World/Travel/CarriedReportTests.News.cs), [roadside](../../Assets/Tests/EditMode/Gameplay/World/Travel/RoadsideTests.cs) and [network](../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.WatchNetwork.cs) tests.

For each completed step record the revision, seed, setup, expected and observed outcomes, relevant turn or payment trace and remaining limits under [AutonomousTrade](../Verification/AutonomousTrade/README.md). Check a box only when its evidence is available.
