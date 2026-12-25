# Caravan protection on the trade roads

**Implementation plan · 25 December 2026 · `codex/caravan-protection`**

[Trade handoff](TRADE-ROUTE-HANDOFF.md) · [Road Wardens](TRADE-ROUTE-WARDENS.md) · [Design principles](../SYSTEMS-DESIGN-PRINCIPLES.md) · [Warden tests](../Verification/AutonomousTrade/Wardens.md) · [Renewable trade](TRADE-ROUTE-RENEWAL.md)

Follow Nell out of Sill carrying lamp oil to Quillhold. Recognize her escort. Watch a scrabbler approach, see the local warden leave the post to help, and see Nell seek safety. Walk on with the survivors, hear an account at the next counter, or take a paid escort job on a later trip. This must also work when the player never takes a job.

Start with one existing porter and one optional escort on foot. A stationary watch protects a place and can help any peaceful passerby. An escort protects a traveler over an agreed leg. Either can exist alone. The first playable milestone is **a working rescue attempt at Sill’s existing post**, before adding any escort hiring.

**Deferred — new economic consequences for lost shipments.** Preserve current death, cargo custody, missed delivery, payment and recovery rules. Leave new loss penalties, replacement goods, compensation and price or supply changes for a separate decision. Escort wages pay for work performed.

## Review findings

The seed 64 Play Mode audit used a local development snapshot. This review checked the branch based on `6f9349af2`. One chunk north of Sill, a naturally occurring marlback scrabbler pursued Nell. She struck and stunned it, then died. In a separate run, a scrabbler placed beside Nell at the watch killed her while Rowan stood one tile away on duty. He made zero intervention attempts. All 130 targeted tests passed in that audit. They did not cover this combination. Reproduce on the implementation revision before claiming a fix.

| Gap in the original plan | Implementation decision |
|---|---|
| The [founding test](../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Wardens.cs) keeps traffic out of the post. The [combat test](../../Assets/Tests/EditMode/Gameplay/AI/RoadWardenEncounterTests.cs) gives the guard a larger patrol. Neither exercises a rescue on the generated road. | Keep the idle post off the road. Test the real appointment, guard, porter and response together. |
| Widening threat detection alone leaves a distant threat unresolved. After stepping off the patrol, a guard can also lose eligibility to act, accrue service or get back. | Separate permission to respond, ability to strike now, service earned and availability for another call. Give the responder a legal return path even across shift expiry. |
| [Travel parties](../../Assets/Scripts/Gameplay/World/Travel/TravelPartyPart.cs) coordinate crossing permissions and waits. They do not maintain formation and their enrollment excludes players. | Give each NPC an independent journey. Track local proximity and separation explicitly. Keep players on manual controls. |
| One extra recurring wage can drain a counter that already pays for production, freight and watches. | Fund an optional appointment from an authorized surplus, preserve operating reserves and measure the effect on repeat trade. |
| News text can describe a body, but ordinary discovery does not currently create that report. The player may also find the counter blocked. | Test the chain from a real witness to an accessible speaker, including the case where the original carrier dies. |

## Delivery order

The checkboxes are acceptance tests for future work. Distances, time limits and pay examples are proposed pilot values. Put the terms on the assignment so other towns can vary them.

Start with the post response. Reuse the decision rules on a moving leg. Visual work and witness reporting can proceed independently. Test an informal player rescue in the first encounter and add contracts once NPCs can do the job alone.

### 1. Make the stationary watch respond

Start an ordinary new game with roads and wardens enabled. In seed 64, resolve the [published approach](../../Assets/Scripts/Gameplay/Economy/TradeFounding.Wardens.cs) from the booked road occurrence. The audit saw Rowan at (43, 1), Nell at (42, 1) and the introduced scrabbler at (41, 0) around tick 80. Log actual positions and duty times. Never encode those coordinates in gameplay.

Keep `PatrolArea` for routine visits, handover and withdrawal. Bind a short response area to the approach and road revision. In the first test, protect the approach square and its two neighboring road steps. Permit movement up to two legal walking steps from the post in the same zone and on the same floor.

Use [GuardResponsePolicy](../../Assets/Scripts/Gameplay/AI/GuardResponsePolicy.cs) to evaluate a visible peaceful traveler and an independently hostile creature seen attacking or threatening them within melee reach. Require a reachable position inside the response limit, even if the attacker is just outside it. Preserve self-defense, local authority, truces and personal hostility rules. A rumor or sponsorship cannot authorize violence. Break ties by shortest legal path and then stable ID.

Share the decision between [WatchVisitPart](../../Assets/Scripts/Gameplay/AI/WatchDispatchPart.cs) and [PatrolGoal](../../Assets/Scripts/Gameplay/AI/Goals/PatrolGoal.cs). Recheck sight, hostility, fitness, duty and passage on every turn. Strike if adjacent. Otherwise take one checked step toward melee range. When the threat leaves sight or the response becomes illegal, stop and return.

Store the assignment reference, response phase, target and beneficiary IDs, return visit and cutoff on the responding worker. A scheduled warden creates a temporary patrol goal each turn, so a goal alone cannot remember the response.

Update [coverage checks](../../Assets/Scripts/Gameplay/AI/GuardCoverageRules.cs) and [service accounting](../../Assets/Scripts/Gameplay/AI/GuardContractPart.cs) together. Allow an active response to continue off the idle square. A valid response earns duty time while the guard is busy. Report immediate help only when a legal strike is possible now. A responder cannot promise help elsewhere. On expiry, end response authority and pay at the boundary. Let the worker physically rejoin the [handover and return journey](../../Assets/Scripts/Gameplay/AI/GuardContractPart.Travel.cs) even if the duty has ended.

- [ ] With the generated post unchanged and a clear approach, the first eligible guard action is a legal closing step or strike. With a stationary reachable threat, the guard attempts a strike on the first eligible turn in reach. Record the protected traveler. A recorded sighting alone fails this test. The porter may still die.
- [ ] Repeat with an unrelated peaceful traveler. A wall hiding the attacker, truce, neutral passerby, expired shift or unsupported destination prevents unauthorized pursuit. A second call cannot create a second action.
- [ ] Let the attacker flee, block the return square and end the shift mid-response. The guard stops pursuit, waits or replans, then returns when clear. Verify service ticks, relief, final pay and release once. An idle guard leaves the lane clear.

### 2. Make the roles readable

Nell and Rowan share the blueprint `GleanersPorter`. Use an explicit role visual through the [visual catalog](../../Assets/Scripts/Presentation/Rendering/EntityVisualCatalog.cs) and existing art where suitable. Distinguish silhouettes or worn kit, including in motion. Keep appearance separate from combat permission. A uniform does not establish that someone is on shift.

- [ ] At normal zoom, identify the carrier and guard side by side without labels or color alone. Capture dawn and dusk in `Flat16x24` and `Previous`, including a handover and a moving escort. Check unrelated porters and disguises.
- [ ] Nearby [Look](../../Assets/Scripts/Gameplay/Economy/RoadReadout.cs) still shows the correct cargo, destination and direction on both legs. It distinguishes a posted warden, an accompanying guard and an off-duty worker when locally observable. No hidden cargo, remote positions or future schedules leak through the display.

### 3. Commission and walk one escorted leg

#### 3a. Offer and reserve

Start with a later Sill departure so the player can see an offer before travel. At a scheduled review ahead of a [service window](../../Assets/Scripts/Gameplay/Economy/TradeServicePart.cs), consider a request from a local sponsor with a known exposed stretch or fresh warning. A sponsor names the service, intended departure, traveler, rendezvous, destination, check-in deadline, maximum pay and separation terms.

Use an explicit grant against the sponsor’s existing purse. Protect the next production and freight costs before quoting. At the recruitment cutoff, consider willing local workers in stable order if the job remains open. An ignored or declined player offer holds no funds or worker. The founding watch’s grant and Rowan’s existing shift remain committed to their original purpose.

Use a separate escort agreement on the commissioning ledger. [GuardContractPart](../../Assets/Scripts/Gameplay/AI/GuardContractPart.cs) currently owns one fixed staffing slot. Reuse [worker availability](../../Assets/Scripts/Gameplay/AI/WorkerCalendarPart.cs), [work grants](../../Assets/Scripts/Gameplay/Economy/WorkGrantPart.cs), [bids](../../Assets/Scripts/Gameplay/Economy/SharedFundingPart.cs) and [receipts](../../Assets/Scripts/Gameplay/Economy/WorkReceipt.cs). In one transaction validate consent and terms, reserve the worker through expected release, and hold the maximum wage. Revalidate before commit.

Link the accepted slot to the actual freight duty and leg when booked. A canceled departure or failed match closes that offer without claiming a later shipment. Keep the [freight booking](../../Assets/Scripts/Gameplay/Economy/FreightCircuit.cs) independent of escort success.

- [ ] Observe a funded NPC pairing during ordinary play with no player hiring. Verify the assigned guard’s check-in and wage hold.
- [ ] In separate runs remove funding, deny consent, overlap a watch in both booking orders, race two applicants and veto after reservation. Only one valid assignment can commit. Failed attempts leave no partial claim, calendar entry or debit. Otherwise viable freight can depart unescorted.

#### 3b. Meet, accompany, separate and return

Check in only when both parties meet at the agreed departure point before cutoff. If the traveler is ready first, wait only until the agreed departure deadline. A no-show releases the slot and refunds the unearned wage.

Keep an escort’s [journey](../../Assets/Scripts/Gameplay/World/Travel/JourneyPart.cs) separate from the carrier’s [freight stops](../../Assets/Scripts/Gameplay/Economy/FreightStopsPart.cs). Never attach another visit owner to the carrier. Coordinate permitted crossings through a consenting NPC travel party when applicable. Each actor pays for their own movement, uses their own access rights and occupies a different square.

Give the agreement a stable ID. Record phase changes and service intervals there. Derive protection from current positions and ability to act. The post supplies a fixed area to the response rules. The escort supplies a local area around the visible traveler. Neither grants ownership of the cargo or permission to open a sealed load.

| Phase | Behavior and exit |
|---|---|
| Accompanying | Test same-floor contact within three legal walking steps and sight of the traveler. Keep the next step, doorway and counter clear. Adjust after a witnessed detour. Respond within the agreed reach. Never chase a threat across zones. |
| Separated | On lost contact, suspend protection and accrual. Try the last known meeting point or agreed far side of the crossing until a fixed deadline. Resume only after seeing the same traveler on the same leg. A failed search cannot reset the deadline. |
| Released | Close service at the agreed endpoint, timeout, cancellation or death. Settle once. A surviving NPC still traveling home remains occupied until actual return or explicit physical release. |

- [ ] Cross a zone boundary in both movement orders, take a detour through a narrow lane and pass a third traveler. The escort responds to a real threat on the new leg without displacing the carrier, duplicating cargo or signing a freight receipt.
- [ ] Refuse passage to the escort alone. Verify absence of protection and pay during separation, then test reunion before cutoff and independent onward travel after timeout. Neither actor teleports, follows a hidden position or gains the other’s permissions.
- [ ] Hand over to a separately booked relief guard at the agreed time and place. A late replacement leaves a real gap. No overlapping pay for one slot.
- [ ] Repeat on a second generated route with different actors. Confirm a watch can operate with no shipment, a shipment with no watch and an escort alongside a separate watch.

#### 3c. Settle service once

For both NPCs and players, quote a maximum wage and a positive number of paid ticks based on the planned leg. Within the signed window, count alert accompaniment and authorized response on the traveler’s behalf. Exclude approach, separation, sleep, incapacity, obstructing the traveler and travel home. Close the current interval before changing eligibility.

The proposed wage in whole drams is `floor(maximum wage × min(eligible ticks, quoted ticks) / quoted ticks)`. Sum non-overlapping intervals and round once per assignment. Show the estimate and early-ending rule before acceptance. Keep existing post wages unchanged.

- [ ] For a test quote of 6 drams over 60 paid ticks, 40 eligible ticks earn 4 and return 2 to the payer. Zero service returns all 6. Full or longer service earns at most 6. Split the same service across a save and a reunion. The totals must match.
- [ ] A failed credit remains a claim against the original hold. Reconcile the initial hold with wages paid, refunds returned and amounts still held. Repeated close, refund and collection attempts cannot pay twice.

### 4. Give the traveler a way out

Extend [traveler safety](../../Assets/Scripts/Gameplay/World/Travel/TravelerEncounter.cs) and the existing [retreat and detour rules](../../Assets/Scripts/Gameplay/World/Travel/JourneyPart.Detour.cs). Use a bounded local search for a reachable guard, accompanying escort or known refuge that reduces exposure. Recheck the next square and destination each turn. If no safer move exists, retain self-defense or wait as appropriate. A posted shift alone tells the traveler nothing about the guard’s current ability to help.

The journey reaction loop currently tries Parts in attachment order. Choose one safety response before optional shopping or reporting. A committed step, strike or charged wait ends that opportunity. Respect existing incapacitation and rest rules.

Prefer a permitted retreat along the itinerary. Let the existing visit owner decide whether a diversion is legal. For an authorized excursion save the route revision, exact occurrence, next required visit and return intent. [Ordinary rejoining](../../Assets/Scripts/Gameplay/World/Travel/JourneyPart.Action.cs) handles limited displacement. Give longer retreats a checked path back. Respect existing restrictions on pending handovers, attached cargo and workers without diversion authority.

- [ ] Compare the same attack with reachable protection, a wall, an absent guard and no escape. The traveler takes the safer legal route when available and can still fight when cornered. A new threat or locked door invalidates a planned step.
- [ ] Block the return path, save, reload and clear it. Verify the same person resumes the right occurrence with the same lot and deadline. Verify one handover, one charge per step and no oscillation between danger and refuge. Test a path that visits the same coordinate twice and a cargo assignment that forbids diversion.

### 5. Turn witnessed events into road news

Use committed [combat events](../../Assets/Scripts/Gameplay/Combat/CombatSystem.cs) and local perception. Capture the death location before removal. The existing shaken reaction is limited to passive witnesses. Both active guards and travelers need a chance to record what they saw. On an ordinary local observation, check visible corpses for a valid source identity. Keep work bounded to nearby candidates.

| Evidence | What a speaker may say |
|---|---|
| Saw an attack | Known location and time, with identities only for participants the witness recognized. No claim of death. |
| Saw someone die | Observed death. Attribute a killer only with direct supporting evidence. |
| Found a body later | Where the body was found and an identity if established. No inferred attacker, cause or time of death. |
| Heard another account | Preserve the original observation time and source. Mark the account as secondhand. |

Version [WayReportsPart](../../Assets/Scripts/Gameplay/World/Travel/WayReportsPart.cs) and its saved record validation together. Keep incidents distinct from road conditions and ordinary sightings so a later sighting cannot erase news of an attack. Read older records without changing their meaning. Preserve existing `Seen` and `Fallen` search behavior. Deduplicate repeated observations of the same incident.

Use physical [meetings](../../Assets/Scripts/Gameplay/World/Travel/CarryReportPart.cs) and handovers to relay news, including from a returning guard when the carrier died. At a meeting, prefer a fresh, unshared warning over a routine sighting and retain the existing limit on transfers. In [“What happened on the road?”](../../Assets/Scripts/Gameplay/Conversations/RoadNews.cs), give a recognizable stretch or landmark when known.

- [ ] Let an NPC witness an attack, survive it and reach a merchant. Repeat with a death and separately with a later corpse discovery. In each case enter the conversation through the ordinary player interface. Verify the day, location, event and attribution against the witness’s actual knowledge.
- [ ] An unseen event, private report or failed handover creates no new public account. Hearing news never authorizes violence. Relay and reload do not refresh the one-day lifetime. An older report cannot overwrite a newer correction. Repeated discovery creates no duplicate incident or memorial.

### 6. Let the player rescue someone or take the job

Spontaneous intervention uses ordinary combat, aid and faction rules. For paid work, expose a funded opening through an accessible local counter. Preview the traveler, meeting point, deadline, destination, maximum wage, qualifying service and what happens on separation. Recheck the offer on selection. Show check-in, loss of contact, reunion, completion and the final payment or outstanding claim.

Use [player relief](../../Assets/Scripts/Gameplay/AI/PlayerWatchPart.cs) as a reference for availability and interrupting paid time. Track player presence through movement and turn events. Never enroll the player as an AI walker. Close eligibility before successful sleep or world travel advances time. A failed rest or canceled action leaves the interval unchanged. Crossing a local zone edge on foot follows the same reunion terms as an NPC crossing.

- [ ] Rescue a stranger without a contract. Verify the survivor can resume travel and the player receives no contract wage. Decline or ignore a paid offer and let an eligible NPC take it.
- [ ] From a normal save, accept, meet, travel across a boundary, help or stand watch on a quiet leg, and collect once. Repeat with a missed meeting, abandonment, death, sleep and a stale offer already taken by someone else. The displayed receipt must match the time served and purse changes. No paid action may force player movement or advance a freight stop.

## Related work and acceptance criteria

Treat these as separate changes. Address access and news corrections alongside the relevant player tests. Keep hospitality optional for caravan protection.

- [ ] **Counter access.** Nell occupied the last free approach to Sill’s provisioner after returning. Check [counter stances](../../Assets/Scripts/Gameplay/Economy/ShopSupplyPart.cs) at handover. Let an idle worker step aside when legal and walk back for the next booking. Reach the provisioner without moving an NPC through debug tools. Leave the next departure viable. With every exit blocked, wait and retry without displacing anyone.
- [ ] **Reopened passages.** On a later visible visit, recheck a known blocked square. With the original obstacle removed, a witness can carry a dated correction to a merchant who knows of the blockage. Removing it out of sight produces no announcement. A passing creature cannot create a false closure.
- [ ] **Water.** Investigate limited travel exposure for susceptible workers. Preserve adapted residents and current player rules. Observe an eligible traveler become parched and buy one drink from a stocked [roadside offer](../../Assets/Scripts/Gameplay/Installations/RoadsideHospitality.cs). Verify the water charge, relief, payment and receipt. A healthy traveler passes by.
- [ ] **Overnight rest.** Investigate an optional short walk to a known offered bedroll. Test an eligible night arrival from off the roll, a competing guest, withdrawal and a blocked door. Charge once on successful check-in. A refused or unavailable roll earns no fee. Resume at dawn after Continue. Retain existing meal and dressing transactions.

## Verification before release

| Check | Evidence required |
|---|---|
| Turn ownership | Exercise the [active](../../Assets/Scripts/Gameplay/Turns/TurnManager.cs) and [scheduled](../../Assets/Scripts/Gameplay/Turns/TurnManager.ScheduledWork.cs) paths. Make defense, movement, aid and shopping mutually exclusive per opportunity, independent of Part order. Veto a step and cross a zone boundary. Charge time and footing once. |
| Distant play | Compare identical supported contacts with the player present and away, then split a time advance at check-in, contact and expiry. Match actions, remaining energy, location, service and funds. Unsupported [distant encounters](../../Assets/Scripts/Gameplay/World/Travel/JourneyEnvironment.cs) must hold without invented attacks, wages, witnesses or outcomes. Resume when supported. |
| Save integrity | Reload before check-in, during response, while separated, during return and immediately before and after settlement. Compare against uninterrupted runs. Restore identities, terms, claims, reports and deadlines before scheduling the next action. Revalidate missing or dead participants without substituting another actor. Load an older save without creating new bookings, reports or retroactive pay. |
| Network health | Compare enabled and disabled runs on the same seeds with no player help. Track all six services, delivery gaps, guard utilization, available funds, holds and refunds. Explain every new stall. Reject permanent stalls caused by recurring fees, leaked reservations or stranded workers. |
| Long-run comparison | If recurring hiring will be on by default, repeat the [32-seed study](../Verification/AutonomousTrade/Renewal/Benchmark/README.md) through day 1,095 and the [long-run comparison](../Verification/AutonomousTrade/Renewal/Decade/README.md) through day 3,650. Use a fresh control on the same revision. The historical runs sustained 177 of 192 service and seed pairs, so record pre-existing closures separately. |
| Player experience | Capture the generated post, traveling pair, intervention, aftermath, accessible conversation and contract receipt. Label introduced threats separately from natural encounters. Include an ordinary trip without forcing NPC positions, dialogue choices or report creation. |

Extend the existing [watch](../../Assets/Tests/EditMode/Gameplay/AI/RoadWardenResponseTests.cs), [travel party](../../Assets/Tests/EditMode/Gameplay/World/Travel/TravelPartyTests.cs), [traveler](../../Assets/Tests/EditMode/Gameplay/World/Travel/TravelerEncounterTests.cs), [news](../../Assets/Tests/EditMode/Gameplay/World/Travel/CarriedReportTests.News.cs), [roadside](../../Assets/Tests/EditMode/Gameplay/World/Travel/RoadsideTests.cs) and [network](../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.WatchNetwork.cs) tests.

For each completed step record the revision, seed, setup, expected and observed outcomes, relevant turn or payment trace and remaining limits under [AutonomousTrade](../Verification/AutonomousTrade/README.md). Check a box only when its evidence is available.
