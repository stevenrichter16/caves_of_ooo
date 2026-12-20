# Autonomous trade equipment proofs

**Current coverage.** The sections below are chronological. The later commercial tests and [camp bench recipe for both pieces](Roadside.md#build-both-pieces-of-equipment) supersede the early equipment-only notes. The [combined record](README.md) covers native checks and the decision to keep the six intertown routes on foot.

20 December 2026. Initial working tree at `c1435edc6` with concurrent edits. Evidence is standalone .NET 10.0.5, one NUnit worker. Native Unity checks are recorded separately by the integrating agent.

## C01 · Existing equipment

The four control suites passed 110 tests before gameplay changes. This includes public capacity refusals, hidden and locked works locker, ordinary 60 lb beam at Speed 76, a 66 lb assisted beam at 87 and the same broken pair at 74 before other penalties. The test `ExternalCargoBaselineTests.SumpholdPublicCrateKeepsActualStockGripAndSledAfterContinue` passed separately. Seed 64's unlocked public shell weighs 72 lb, allows 24 lb of goods and starts with two boards. A Strength 16 player of Speed 100 pulls it at 71 before fitting. With a six-pound sled, the real assembly weighs 80 lb at Speed 84. Binary save and Continue preserve the same stock, grip, references and penalty. Release returns Speed to 100.

**Reproduce.** Use [the private runner procedure](../TradeRouteStudy/CompositionReview/README.md#repeat-the-observations) with `COO_REPO` set to this checkout, `python3 patch.py`, `dotnet build` and `dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 --where "class =~ /CargoSledTests|PublicCargoStorageTests|DragRulesTests|HaulableContentTests|ExternalCargo/"`. Select TestSupport/PartRoundTripHelper, World/FiftyWorldFixture, World/DensityLootCensusTests, World/SpreadHaulingSourceTests, World/HaulableContentTests, World/RouteWorkToolsTests, World/DragRulesTests, Inventory/PublicCargoStorageTests and Inventory/ExternalCargo*.cs. Include a private copy of World/CargoSledTests.cs excluding only `PileNamesNoFreightCostUntilTheTravelerSelectsTheLoadRatherThanTheSled`, which instantiates Unity UI. Keep that case in the native suite.

## C02 · Capacity query

119/119 selected standalone checks passed, including the eight new capacity cases. Inspection forecasts exact and excessive stack load, projected entry merges, grip, gross mass and hidden weight without touching either stack. Duplicate, cyclic, corrupted, overflow, undisclosed and locked loads return no preview. An unmodified public crate retains its 24 lb allowance. Physical weight remains independent of permission to inspect.

## C03 · Action grants

121/121 checks passed. The optional permit on each physical host records its principal, named worker, actions, site, expiry and revision. The named hauler could move a locked box without reading, withdrawing, depositing, coupling or trading. Existing porter reservations still blocked that worker. Expiry released the drag penalty. An owner change canceled retained board and sled choices without spending goods.

## C04 · Connections

123/123 checks passed. A saved reciprocal connection number changes on refitting. Independently moving either end, then moving it back removes both references. The same physical sled remains recoverable by an authorized worker. A replacement support works while the first is separated and the original owner's permit cannot authorize the replacement. Token graph round trips preserved the detached state. The C01 binary Continue control still passed. Local following now shifts the load and sled together before the load's landing callbacks. The full voluntary three-part step is a separate C07 gate.

## C05 · First frame and admission

129/129 selected checks passed. An explicitly enrolled 24 lb shell accepted 25 lb after Frame I, rejected 37 lb, blocked an unsupported direct insertion and a direct stack merge, and preserved both materials after an interrupted refit. Board and frame commands coexisted in both Part orders. The storage command checks the entire projection before a merge and rechecks it, the same access, and equipment state before commit. Forced destruction after either transfer direction, including a partial stack merge, retracted the open transfer before spilling. The later transaction refused to commit and its rollback produced no duplicate. Blocked placement recovery remains a C10 gate. No production host enrollment at this step.

## C06 · Support upgrades

134/134 selected checks passed. Strength 16 reproduces the unguarded empty weights of 72, 78, 80 and 82 lb and the corresponding payloads of 24, 24, 36 and 46 lb. Both tiers use real materials on the same portable support. Frame I under Frame II adds mass without stacking the benefit. The same support served three boxes. A stale recovery choice and voluntary detachment under 40 lb were refused. Forced separation preserved the entire stack. The overloaded box stopped until lawful unloading.

## C07 · Whole local movement

139/139 selected checks passed. Actor, box and support occupied their final cells at each observed movement and entry callback. A box without a sled also followed once. Both follower vetoes and the actual zone surface-access predicate refused the entire arrangement, preserving speed and grip. The protected coordinate was injected into the zone's existing access set to isolate its rule. Retrying after release succeeded. The existing independent shove and blocked forced follow tests still passed. This proof covers ordinary local, single-cell movement only.

## C08 · Physical protection

180/180 checks passed, now also selecting World/DamageRoutingTests, World/DestructionSystemTests and Combat/StructuralStrikeTests. Two upgrades cost two timber then a choir-iron ore at a working forge with its own station receipt. Fully equipped sled and shell totals were respectively 86 and 80 lb empty, each reaching 128 lb with 42 and 48 lb of cargo. Two 5-point physical blows left a 10 HP guarded shell at 4 HP. Mixed, raw, canceled and vetoed damage and a real landing hit were exercised. A 7-point blow broke plain runners and left Guard II runners functional. The runner fault persisted separately from BrokenEffect. Enrollment still fixture-only at this point.

## C09 · Local repair

184/184 checks passed. A Villager without a player or visibility repaired the same support under 33 lb of goods, using carried timber and cord with a hatchet and no spare pack capacity. Missing tools, interrupted work and a competing repairer spent nothing. Both orders of runner and generic breakage survived a token graph round trip. Wet frozen equipment refused repair until thawed. Repairing only the runners left unrelated breakage disabling assistance. The caller still owns the NPC's turn, job selection and any later paid agreement.

## C10 · Loss, custody and retention

188/188 selected checks passed. A vetoed destruction allowed the transfer to settle. Worker death during either stage restored pre-transfer ownership before inventory drops. A real barren-ground placement refusal left three timber on the physical wreck while cord landed elsewhere on the same square. Binary save and Continue preserved both IDs and custody links. The wreck refused removal and the otherwise evictable zone refused unloading. The second recovery attempt found no stock. Recovery of the last loose lot released the final cargo retention reason. The worker left with the original stock and the zone actually unloaded and regenerated without the old items or wreck. The empty control zone at Overworld.0.0.0 was evictable on seed 64. The first candidate at Overworld.2.7.2 had an independent retention reason and was unsuitable.

## C11 · Alternate profile and production enrollment

453/453 selected checks passed. Added ConnectedTimberPalletTests, Inventory/CarriedStorageTests and World/SumpholdFurnishingTests to the earlier filter, with dependencies World/SpreadGenerationReceiptTests, World/GrovelandsCompositionTests, World/SumpholdCompositionTests, World/SoddenDistrictIntegrationTests, World/SoddenDistrictGenerationTests and World/ShippedLiquidScope. The haulable content audit detected the new box on its first run. Its 12 lb shell and Strength 2 threshold are now pinned in the same table as every other non-carried prop.

Fresh Sumphold public crates and newly made sleds now opt into the shared fittings. Existing unmodified saves retain their previous components. The alternate FreightBox is a reusable physical blueprint with two entries, 16 lb base and a 28 lb ceiling. It has no random spawn or stock allocation. A private version supported an authorized haul without allowing the worker to inspect the contents. Both frame tiers, both guards and their combined mass were tested. With 26 lb of timber and no other burden, a real FirmMirePart admitted a dry 46 lb crossing and advised against 50 lb. Adding burden while crossing retained the existing finish-crossing allowance. The fixture supplies the two raised mats at their authored coordinates and uses the actual movement and contact paths.

The later [camp bench construction and equipment checks](Roadside.md#build-both-pieces-of-equipment) add a player source for the light box and exercise both hosts through their usual menus. [C16](Roadside.md#what-was-checked) compares a player workshop against self-supplied repairs in the commercial yard.

The 26 lb example does not establish a commercial benefit. A worker with 26 spare pounds can take the same two stacks by hand. Moving the empty 12 lb box separately while carrying the boards also stays below the 48 lb terrain threshold. Commercial selection, paid reservations and schedule ownership remain later gates.

## Integration review

457/457 standalone checks passed after reviewing restored grants and menu caches. Reissuing an identical grant cannot revive a retained fit or withdrawal. The pack omitted an unauthorized deposit destination. Both sled Part orders preserved the refit and recovery menus, stale recovery refused, and a direct shell refit used the ordinary cell menu. A worker physically carried the two 26 lb hand-delivery stacks and then hauled the empty box at a combined 38 lb. No automatic delivery advantage is assumed. Existing controls cover ordinary beams, bags, locked storage and protected installations.

Native verification should include the above suites and the omitted UI case. The 12 lb alternate blueprint has no placement or recipe yet. The present work does not implement contracts, route selection, cross-zone three-body crossings, commercial recovery or autonomous NPC dispatch. An existing saved plain sled without the new fitting Part retains normal hauling. The site and actor audits apply to the cargo feature only.

## C12 · Local commercial custody

20 December, after the integrated Sill–Quillhold foot receipt. The standalone one-worker runner passed 720/720 across the combined 636-check C11/14/16 filter plus CommercialOrderTests (including .Box, .Handoff and .Exchange), CommercialStockTests, CommercialNeedTests, FirstFreightCircuitTests, DragFollowTests, DragGrabTests and DragWeightAndEdgesTests. Use the same private runner as above with `COO_DIAGNOSTICS=1`. The first foot circuit kept all four cases passing.

- The ordinary funded quote can name an explicitly permitted, parked physical box. The worker retains one calendar appointment. The box and paired sled each identify the assigned worker. A buyer's claim consumes one slot and its exact payload once. Existing marked lot identity, title checks, purchase terms, merchant stock and deferred escrow settlement remain authoritative.
- The local fixture used a Strength 16 Gleaners porter with no free pack weight, 15 lb of timber and one pound of frost lichen in a 16 lb box. The worker hauled the actual loaded box and sled one square, released the grip, delivered only the lichen and earned two drams. The buyer ended at 88 and seller at 110. Binary entity graphs resumed before loading, while aboard and after payment. No duplicate receipt succeeded.
- The last available pound and entry admitted one buyer. Nested booking and rollback, opposite worker order, external permit changes, a relock just before payment and a competing employer were tested. Canceling B while A was aboard restored only B's funds. The appointment and both lease references survived until an explicit parked release.
- Destruction while loading rolled back to seller custody before spill. Destruction during receipt restored the marked cargo to the box before spilling it once. The outstanding 12 drams remained held. Recovery and write-off policy for a lost lot remain separate work.
- Local proof only. The foot dispatcher refuses an external quote. The paired test support starts connected, and the local fixture calls ordinary actions directly. No long-distance cargo activation follows from this result.

## C13 · Two occupied cells and a return

Seven CargoRouteTests passed with the same standalone runner. The projection holds both addresses and asks the ordinary ground, encounter, placement and load rules for each action. A return search starts with the actual planned worker and box orientation at the counter. No terrain, stock, sight, reservation or grip changes during the search.

- The four archived bends at seeds 314159, 6, 7 and 20 refused a direct transfer. Each found a paid-length approach and a turnaround on controlled empty ground at the recorded addresses. This isolates geometry independently of generator drift. A cul-de-sac rejected the round trip despite a clear outward walk.
- A real raised mire at (53,3) in the shelter admitted the 46 lb forecast. The 50 lb variation used a longer dry detour. Both kept their own lighter return. A footing at either intermediate square blocked the shortcut. A footing on the worker's final square did not.
- These tests do not certify the 192 historical walks for an actual world. They require loaded, known zones, ground-level single-cell hosts, a named loading stance and a named parking arrangement. Landings, active transitions and interrupted efforts are the next gate.

## C14 · Paid crossing and archived border audit

21/21 CargoRouteTests passed, including four competition cases with reversed registration and Continue. An opt-in CargoRoutePart uses the existing worker, itinerary, calendar and clock. Each grip and set-down costs an opportunity. Two efforts carry the whole arrangement across an eligible border. Between efforts a save retains the physical source positions and the paid effort. A blocked placement never grants a second action.

- With and without a linked sled, an active or distant porter crossed east, paid 1,300 energy on the landing, handed the resulting debt to the visible queue and returned west with the original cord. Movement observers saw the final locations, grip and links together. Local and boundary actors competing for the lead square retained equal residual energy, with one winner in both registration orders.
- A late occupant on either landing or a third-participant veto held the whole group. Retrying succeeded after clearance. A shove, actual loss of grip or reduced strength left no remote duplicate. These are ground-level single-cell transfers only.
- Run `sh Tools/TradeRouteStudy/run.sh --cargo` to regenerate [CargoCrossings.csv](CargoCrossings.csv) in a private output directory. The audit expands the 192 archived main paths into 45,802 steps and 876 borders, checking each address against fresh terrain for its seed in the standalone runner. An empty FreightBox and a Gleaners porter passed 794 forward and 794 reverse border checks. Four routes require realignment. A further 65 require at least one different border. The remaining 123 passed the border checks only.
- Every reversed foot list still points back into the box at the counter. The audit certifies no complete commercial turnarounds, payloads, ongoing permissions or profitable route. Native Unity generation may differ. A successful border probe is never used to activate a scheduled service.

## C15 · No advantage for the tested goods-only contract

The isolated two-chunk yard on seed 64 uses two controlled ground chunks, an actual boundary in both directions, a real supplier, finite customer and paid counter work. It starts with 100 ordinary timber in five stacks and 100 paid work tickets. The paying customer has 600 drams, the buyer has 150, the supplier has 100 and the porter has none. A board is worth three drams here. A trip pays two. The box, where present, is already owned. Purchase and installation expense is zero in this favorable equipment control. The job requires only the timber to move.

The player stayed underground for 100 days. Each configuration saved and continued with the first trip under way. Each delivered and actually consumed all 100 units before the end of the run, on time with zero loss. The customer spent 600, the supplier earned 300, and the difference between the buyer's receipts and outlays went to the buyer and porter.

| Arrangement | Completed round trips | Total ticks from pickup to receipt | Wages | Buyer net |
| --- | ---: | ---: | ---: | ---: |
| 20 at a time in the pack | 5 | 450 | 10 | 290 |
| 20 with Frame I, sled and light freight box | 5 | 590 | 10 | 290 |
| Split for an unmodified sled and box | 10 | 1,150 | 20 | 280 |
| Hand carry ten at a time | 10 | 900 | 20 | 280 |

A single board took 90 ticks by hand and 114 on the upgraded sled. With 15 lb already in the pack, a Strength 2 carrier could take 15 more and a Strength 16 carrier could take 20. Losing a buyer, cash, route or required capacity yielded no dispatch. C12's independent reservations and cancellations cover shared box allocations. The 100-day control does not combine multiple customers into a trip.

A six-point physical strike broke the exposed runners. One level of guard prevented that break. In the unguarded run a local service agreement reserved eight drams, survived Continue, consumed one real timber and one cord with a retained hatchet, paid the worker once and permitted the next window to ship. Revoking authorization before the action refunded the fee, preserved materials and left the fault. Killing a newly loaded hauler left the physical box in place. Destroying it then released the original twenty boards. A separately funded search using the witness's last sighting survived Continue, returned all twenty to the sponsor under the original hold and paid only its own three-dram fee. The original 62 drams stayed in escrow.

**Decision.** Hand carriage meets this job faster at the same landed cost as the best equipped run, even before any equipment purchase or repair. Leave intertown cargo dispatch unenrolled. Other requests, generated long-distance routes and the joint patrol trial remain unqualified. Reconsider only with an independently funded job and a complete new comparison.

The standalone runner passed 1,127 of 1,127 selected cases, including the new commercial, adventuring, search and founding checks. These counts exclude the native Unity UI. See `CommercialOrderTests.Business.cs` for the fixture and `BulkFreightPart` for optional dispatch.
