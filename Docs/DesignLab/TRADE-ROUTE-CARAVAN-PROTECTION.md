# Caravan protection on the trade roads

**Planned work · 25 December 2026 · `codex/caravan-protection`**

[Trade handoff](TRADE-ROUTE-HANDOFF.md) · [Road Wardens](TRADE-ROUTE-WARDENS.md) · [Warden verification](../Verification/AutonomousTrade/Wardens.md) · [Roadside services](../Verification/AutonomousTrade/Roadside.md)

A player leaving Sill should be able to follow Nell carrying lamp oil to Quillhold, recognize her escort, watch a hostile creature attack and see a nearby guard respond. The player can stand back, help on the spot or take a paid escort job. The same decisions should work for other travelers and towns without the player arranging the encounter.

**Deferred decision — additional economic consequences for lost shipments.** Preserve existing rules for death, cargo custody, missed deliveries, payment and recovery. Leave new loss penalties, compensation and price or supply changes for a separate design decision. This work can proceed without it.

## What prompted this plan

In the seed 64 Unity Play Mode audit, Nell walked the route as an individual porter. One chunk north of Sill, a naturally occurring marlback scrabbler pursued her. She hit and stunned it, then died. In a separate test, we placed a scrabbler beside Nell at Sill’s post. Rowan was on duty one tile away and made zero intervention attempts.

[Sill’s watch setup](../../Assets/Scripts/Gameplay/Economy/TradeFounding.Wardens.cs) keeps the post clear of traffic. It assigns a single square beside the road. [GuardResponsePolicy](../../Assets/Scripts/Gameplay/AI/GuardResponsePolicy.cs) normally requires both guard and threat to be inside that area. The [combat test](../../Assets/Tests/EditMode/Gameplay/AI/RoadWardenEncounterTests.cs) uses a larger area. The [founding test](../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Wardens.cs) checks that the post stays off the road. Both can pass while the traveler receives no help.

## Implementation checklist

- [ ] **1. Make a stationary watch protect its stretch of road.** Reproduce the failure with the generated watch before changing behavior. Separate where a guard stands from where they may respond. Check duty, sight, hostility, reach and local authority. Help peaceful travelers regardless of who paid. Limit pursuit, return to the post and keep the lane clear when idle.
- [ ] **2. Give carriers and wardens distinct sprites.** Make the roles recognizable side by side at normal zoom, including at dawn and dusk. Keep names, duty and cargo details available through Look. Preserve the existing visibility rules.
- [ ] **3. Let guards escort a traveler between towns.** Reuse [guard contracts](../../Assets/Scripts/Gameplay/AI/GuardContractPart.cs), the [worker calendar](../../Assets/Scripts/Gameplay/AI/WorkerCalendarPart.cs) and actual journeys. A willing, funded escort meets the traveler and walks the agreed leg, including zone crossings and detours. Separation, injury and relief affect who can help. A guard cannot staff a post and escort a shipment at the same time.
- [ ] **4. Let threatened travelers seek safety.** Extend [traveler reactions](../../Assets/Scripts/Gameplay/World/Travel/TravelerEncounter.cs) to consider a reachable guard, escort or refuge the traveler knows about. Preserve self-defense when cornered. Spend normal turns moving or fighting, retain the actual cargo and [rejoin the journey](../../Assets/Scripts/Gameplay/World/Travel/JourneyPart.Action.cs) when safe.
- [ ] **5. Let survivors report attacks and casualties.** Use [witness memories](../../Assets/Scripts/Gameplay/World/Travel/WayReportsPart.cs), [counter handovers](../../Assets/Scripts/Gameplay/Economy/FreightStopsPart.cs) and [“What happened on the road?”](../../Assets/Scripts/Gameplay/Conversations/RoadNews.cs). Distinguish witnessing an attack, seeing a death, discovering a body and hearing a report. Give a useful location when known. A body alone cannot identify the killer. Preserve freshness, corrections and secondhand attribution.
- [ ] **6. Support player rescues and paid escorts.** Allow spontaneous intervention without prior enrollment. Offer optional contracts with an identifiable traveler, rendezvous, destination, fee and clear completion or separation terms. Settle once from the sponsor’s funds. Declining a job must leave NPC arrangements functional.

## Related findings to track

- [ ] Keep a customer approach open after handover. In the audit, Nell occupied the only free square beside Sill’s provisioner. Quillhold’s scribe was accessible and relayed her blockage report.
- [ ] Check how travelers learn about a reopened passage after an ordinary obstruction clears. Require a fresh observation before correcting an earlier warning.
- [ ] Investigate natural thirst for eligible travelers and how a tired traveler could reach an offered bedroll. The drink offer currently requires a parched worker. Bed use requires standing on the roll after dark. Preserve working meal purchases, bench treatment and receipts.

## How to verify the work

1. Repeat the Sill encounter with the generated post intact. Record who saw the attack, the first response, movement, combat and return to duty. Repeat with an obstructed view, an off-duty guard and a peaceful passerby. Success means a legitimate attempt to help. The traveler can still die.
2. Follow an escorted trip across a zone boundary and a detour. Test separation and reunion, then save and reload during pursuit and before payment. Check actor identity, cargo, time, bookings and both purses for duplication. Repeat on another route and with the player away.
3. In ordinary play, verify the player can identify both roles, witness combat, intervene or abstain, and hear only news that reached a speaker. Capture screenshots and distinguish staged threats from naturally occurring encounters. Recheck the existing trade, warden, roadside and reporting tests.
