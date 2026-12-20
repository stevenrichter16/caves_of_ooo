# Confirmed journeys and physical crossings

20 December 2026. Isolated runner using native gameplay classes. The initial [planner](Survey.md) plus [binding controls](../../../Assets/Tests/EditMode/Gameplay/World/Travel/JourneyBindingTests.cs) passed 15/15. After crossing support, the expanded selection passed 82/82, including [crossing controls](../../../Assets/Tests/EditMode/Gameplay/World/Travel/JourneyCrossingTests.cs), planner, ownership, worker and [local watch](Wardens.md) cases. Native input, distant scheduler parity, default staffing and trade volume require their own qualification.

## 12 · Exclusive itinerary

A worker owns [one calendar](../../../Assets/Scripts/Gameplay/AI/WorkerCalendarPart.cs) and [one itinerary](../../../Assets/Scripts/Gameplay/World/Travel/JourneyPart.cs). Confirmed actions store the sequence and actual outcome. The path and stop indices are defensive copies. Required visits are ordered indices even when a location repeats. A separate paid turn and the same inventory transaction protect a required handoff. Missing, ambiguous or vetoing providers leave the stop pending. A denied step cannot skip a visit. Resuming two visits to (21,10) after reload produced two successful handoffs with distinct indices 1 and 3. A rejected payment rolled back exactly once. Displacing a worker onto the last square did not advance the cursor. A release while walking through the original home square was refused. The agreed final destination released both the calendar and journey together, including an outer rollback control. Unfinished travel retains the actual zone. No automatic enrollment was added. A suspended trip remains owned and stationary.

See [local exclusion](Wardens.md) for the two real local booking comparisons and the 17-tick native hotbar session correction. The calendar checks prior commitments at departure and prevents a delayed worker starting their next appointment. Arrival alone cannot settle a commercial order.

## 13 · One worker, one step

The [journey action](../../../Assets/Scripts/Gameplay/World/Travel/JourneyPart.Action.cs) uses ordinary worker turns. Within a zone the existing checked movement owns entry effects. At a seam a [ground transfer](../../../Assets/Scripts/Gameplay/World/Map/Zone.Travel.cs) claims both cells for one action, rechecks the exact landing and active authority after BeforeMove, then publishes both memberships, brain location and observers before ordinary landing effects. The registered turn owner alone spends energy. East and south crossings from a 1001 balance charged 1000 plus 120 footing, producing −119 after departure. Location, possession, movement revision, entry count and observable noise changed once. Veto, thrown callback, late occupant, duplicate identity and suspension left the actor registered on the source side. Each retry succeeded. A real grip prevented unsupported movement without separating the load. Death during entry dropped the same parcel at the destination. No route steps generated a zone or marked exploration. The supported scope here is a single grounded worker with carried inventory. Separate connected cargo qualification remains at C13–C14.

### Regaining a lost step

After a forced one-cell displacement, a foot traveler spends one ordinary action to return to the exact saved point. The turn rechecks the live passage and movement veto, records the landing and charges its footing. The cursor and parcel stay unchanged. An outstanding visit still needs another committed action. The [binding tests](../../../Assets/Tests/EditMode/Gameplay/World/Travel/JourneyBindingTests.cs) reproduced three stranded cases before the change. All three then charged 1,120 energy on rough ground and continued, including reloads before rejoining on a leg and at a stop. A veto or newly held grip prevented return. Longer displacements, different zones, external cargo and assigned patrol walks retain their own restrictions.

The focused rerun passed 115/115. Use the combined runner below with `FirstFreightCircuitTests.cs` and `FirstFreightCircuitTests.Detour.cs` from Gameplay/Economy and `CargoRouteTests.cs` and `CargoRouteTests.Crossing.cs` from Gameplay/World/Travel. The filter was `class =~ /Journey|RoadWardenDispatchTests|RoadWardenEncounterTests|WayReportsTests|CargoRouteTests|FirstFreightCircuitTests|TravelPartyTests|PassageGateTests/`.

A separate private probe used the seed-64 freight circuit. At tick 50 the actual oil porter was forced onto an available neighboring square away from the next step. With and without Continue, the next action returned the original lot to the same itinerary occurrence. The buyer accepted the oil, Sill accepted the returning ink, the worker earned four drams and the schedule emptied.

## Reproduce

Use the combined [warden runner commands](Wardens.md#reproduce). The [latest isolated selection](Wardens/composed.xml) passed 406/406 including the journey and supporting fixtures, news, passage, counter requests and shared worker controls. See [scheduler verification](TravelTime.md) for the time owner and [release record](PROGRESS.md) for native checks and fresh-start enrollment.

## 41 · Independent members

[Travel party](../../../Assets/Scripts/Gameplay/World/Travel/TravelPartyPart.cs) and [tests](../../../Assets/Tests/EditMode/Gameplay/World/Travel/TravelPartyTests.cs). The local EditMode selection `TravelPartyTests|JourneyCrossingTests` passed 12/12. A merchant, guard, porter and specialist kept separate journeys and inventory. A refused specialist stayed behind while others continued either immediately or after the agreed seam deadline. Disbanding and Continue retained all four possession records and jobs. With the leader absent, no replacement was silently elected. A separate local gate tested permission under 42. The focused 41 build excluded an unrelated, then-incomplete roadside-offer file in a private runner. The later combined run included the restored roadside source.

## 42 · Individual passage

[Passage gate](../../../Assets/Scripts/Gameplay/World/Travel/PassageGatePart.cs) and [tests](../../../Assets/Tests/EditMode/Gameplay/World/Travel/PassageGateTests.cs). An issuer on the physical crossing checks host, principal, territorial token and tender. A paid or free guest agreement belongs to that traveler and duty until expiry or revocation. Replacing the host or changing the quote refuses an outstanding request. Another party member cannot borrow it. The controls retained player protection, debt, inventory and separate worker leases. The crossing checks both the current authority and permission, including a previously planned walk.

## 43 · Carried news

[Courier](../../../Assets/Scripts/Gameplay/World/Travel/CarryReportPart.cs) and [tests](../../../Assets/Tests/EditMode/Gameplay/World/Travel/CarriedReportTests.cs). Two workers received the same observation. A third carried a correction that reached the next town at tick 20, ahead of two older copies at 30. The listener knew nothing beforehand. Delivery retained observation time and source, discarded the duplicate and did not displace the correction, with and without Continue. Stale copies earned no payment and could not be passed on.

## 44 · Personal memory

[Travel memory](../../../Assets/Scripts/Gameplay/World/Travel/TravelMemoryPart.cs), [counter proof](../../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Wardens.cs) and [guard proof](../../../Assets/Tests/EditMode/Gameplay/AI/RoadWardenEncounterTests.cs). The carrier remembered six committed visits across two return trips and Continue. Initial pickup already takes place at tick zero. A guard remembered the actual host, box location and paid serving, or no meal if healthy. A familiar local host can be asked first under a fresh grant. The guard remembered answering a casualty. A replacement could hear the sighting while retaining an empty personal history. Bounded memory has no payment or permission authority. Counter conversations transfer only permitted recent observations, never a host's private receipt.

The isolated runner included all production sources for 41–44 after the roadside offer became available. The selection `CarriedReportTests|PassageGateTests|TravelPartyTests|JourneyCrossingTests|RoadWardenEncounterTests|TravelCareTests|WayReportsTests` plus `WardensPersonalMemoryHasOneEntryPerCommittedStopAcrossRepeatedTrips` passed 43/43.

## 45 · One witnessed incident in conversation

[Road news](../../../Assets/Scripts/Gameplay/Conversations/RoadNews.cs) adds a single optional question during the trader's actual greeting. The evidence must be a recent permitted observation that reached this trader, with no newer contradiction. An answer distinguishes a witness from a retelling. Closing the conversation clears it. Removing the hearer or delivering a correction invalidates the old reply, without entering another node or executing its actions. The isolated `CarriedReportTests|ConversationTests` run passed 50/50, including [direct and relayed accounts](../../../Assets/Tests/EditMode/Gameplay/World/Travel/CarriedReportTests.News.cs). This addresses a settlement reaction and leaves authored House Drama resolutions untouched.

## 46 · A funded market request

[One market appointment](../../../Assets/Scripts/Gameplay/Economy/MarketSupplyPart.cs) can open a [player request](../../../Assets/Scripts/Gameplay/Economy/MarketRequestPart.cs) one band before its local supplier is due. Sill's provisioner offers five escrowed drams for one ordinary dried meat when stock is below the configured target. Acceptance and delivery are separate explicit actions. Each revalidates the meeting, counter, job, price and deadline. A successful delivery uses the same dated sale record and stock. The next market review cannot replay that sale. Expired reservations return their escrow first, so the local curer can still sell real stock that day. No money or equipment comes from the player without an action. Existing Regional Request and Concord contracts stay separate.

The four isolated [request cases](../../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Requests.cs) passed with abandonment, an ignored offer, player single and stacked servings, a stale protected-item refusal, duplicate claims, and Continue before and after delivery. The combined filter `WatchNetwork|AllSixTradeAcrossTheSameCalendar|PaidPreservationUsesReturnedSaltAndReopensAllThreeLines` passed 14/14, including day 6, 30 and 100 and matching watches under each staffing condition.
