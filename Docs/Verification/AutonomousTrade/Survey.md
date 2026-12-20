# Autonomous trade survey and feature-off baseline

20 December 2026 · [Iterations 03–04](../../DesignLab/TRADE-ROUTE-IMPLEMENTATION.md#milestone-0--generation-safety) · [Runner](../../../Tools/TradeRouteStudy/survey_safety.py)

**Retain zero live zones for speculative surveys.** Keep summaries separate from the save graph. In the seed-64 endpoint control an ordinary fresh world took one cached zone and 2.57 MB to save. Materializing Sill and Quillhold raised that to 7.53 MB. All seven endpoint towns raised it to 18.46 MB and selected format 9. None of these controls staffed a service.

## 03 · Isolated inspection

The [terrain probe](../../../Tools/TradeRouteStudy/SurveySafety.cs) starts a private process per role. The two survey processes use `CreateDetached(factory, seed, true)` with current exploration. One requests candidate zones in service order and the other in exact reverse. The third uses the ordinary world constructor and candidate order. The candidate set covers the six study corridors, a cardinal ring excluding unrelated points of interest, and the native upper-floor regression coordinate (8, 7).

An [initial unrestricted run](03/ownership-drift.json) found eight mismatches across seeds 5, 11, 12 and 15. [LocalPeople.Apply](../../../Assets/Scripts/Gameplay/Conversations/LocalPeople.cs) awards the first generated shrine its unique keepers. Later claims are suppressed before upper floors are fitted. On seed 5 the shrine at (5, 6) had different ground obstacles and upper cells depending on which shrine claimed them first, even though the total number of legal landing cells and exposed cells agreed.

[Terrain eligibility](../../../Assets/Scripts/Gameplay/World/Travel/TravelPlanner.cs) checks the biome's eligible wilderness stamps against the unique-resident catalog. A possible claim requires a canonical owner. The rule excluded three optional candidates on every seed, (6, 5), (5, 6) and (5, 7). All 96 exclusions appear in the evidence. Every required corridor remained eligible. Both the shortest and selected walks were checked against the rule, including detours. Live ownership remains unchanged.

Only per-zone scalar counts and a digest leave the generator. Generation can create actors and shops internally. The probe never binds an actor to a trip, selects a post, restocks a counter or enters a zone. It samples an unplaced, unloaded porter profile. `CreateDetached` avoids publishing the new settlement registry. **Process isolation** protects live IDs, clocks, global factories, callbacks and random streams. The method on its own provides no such guarantee.

Each digest covers coordinate-ordered ground and upper cell presence, foundations, movement and sight blocking, terrain penalties and four directed step destinations including stairs. Ground cells include the study's unloaded porter clearance, border eligibility after arrival exclusions, and the same eight-cell hostile sight test. The comparison uses exact masks, so swapping two landing positions with identical counts changes the result. Border eligibility means one side of a possible crossing. The control walk checks both sides. Visibility counts include cells that may be blocked. They are distinct from visits by a selected walk.

- In the [32-seed record](03/survey.csv) all 1,914 candidate requests matched across forward, reverse and canonical processes. 1,913 generated zones matched, including 333 with upper layouts. Only seed 20 failed to generate an optional wilderness chunk, `Overworld.15.10.0`. All three runs recorded it as unavailable.
- For seed 65, the [live control](03/verification.json) kept Sill active while the three generator processes ran. It read their agreed geometry summaries including an untouched Quillhold and an upper layout, then visited Gantry for the first time. Before and after reading, the entity and body ID counters, active zone, attached zones, upper layouts, entity counts, visited flags, settlement references, trader RNG reference, tick and message serial were unchanged. A separate control skipped the read. The third merchant agreed in ID, position, stock selection, purse and per-item IDs and payload. No live entry path was called. The check observes these effects and the process boundary, with no instrumentation of every event dispatcher.
- An unavailable candidate has no geometry and no legal landing. Keep it out of the graph. Fail a missing endpoint separately. If a real zone differs when materialized, hold or replan locally.

## 04 · Geometry controls

The [192 controls](04/geometry.csv) use the archived six service definitions and the study's existing ground walker, current generated posts, one-unit cargo and return loads, and the original alternate-counter rule at Wellmeet. Join rows by seed, service, towns and both goods. A clear result means no observed hostile exposure at generation time. A walk says nothing about demand, payroll or a guaranteed safe future departure.

| One outward pass per service and seed | [Original](../TradeRouteStudy/dispatch.csv) | [Historical replay](../TradeRouteStudy/replay-a68d88cbc.csv) | Current |
|---|---:|---:|---:|
| Shortest steps | 44,721 | 44,721 | 44,721 |
| Selected steps | 45,802 | 45,754 | 45,754 |
| Shortest exposed visits | 5,230 | 5,301 | 5,368 |
| Selected exposed visits | 30 | 30 | 30 |
| Selected walks with zero exposure | 185 | 185 | 185 |

Comparing step counts, exposure fields and receiving role, 41 rows differed from the original and 26 from the replay. All 192 combinations had both posts and a walk. Seven selected walks retained exposure.

| Seed | Approach | Exposed visits |
|---:|---|---:|
| 10 | Sill → Quillhold | 1 |
| 10 | Sill → Gantry | 1 |
| 10 | Sill → Tally | 1 |
| 16 | Tally → Wellmeet | 6 |
| 20 | Sill → Quillhold | 7 |
| 20 | Sill → Gantry | 7 |
| 20 | Sill → Tally | 7 |

Two synthetic flat zones use coins as unstaffed coordinate markers. A path exists between their adjacent stances with no buyer. A full-height wall between them removes every path. These are geometry controls only. The independent walker and real duty checks remain separate work.

## Cost and persistence

[Measurements per seed](04/baseline.csv) use ordinary `FreshGameStart.TryPlace`, a player and a turn manager. Timing starts after loading the catalogue and before world construction. It includes generating the starting zone, placing the player and adding the player to the clock. Capture and save to a memory stream, then load and reconstruct the graph, are timed separately. The [controls](../../../Tools/TradeRouteStudy/SurveySafetyControls.cs) check seed, active zone, player identity and position, floor, cached zone and upper counts, discoveries and actual wire version on restore. Each save is repeated in a separate process that reads the isolated summaries first. All 34 pairs matched in wire size, version and the recorded world and player fields. This compares save length and restored semantics, without requiring identical serialized bytes.

| Median across 32 ordinary starts | Time | Cumulative managed allocation on the test thread |
|---|---:|---:|
| Generate and place | 233.39 ms | 123.15 MB |
| Capture and write | 6.14 ms | 9.04 MB |
| Restore | 57.16 ms | 21.04 MB |
| Isolated forward survey including mask computation | 7,915.46 ms | 3,924.33 MB |

Each ordinary start cached one ground-only zone. The median save was 2.55 MB. The forward survey generated 59–60 zones per seed and retained 58–59 after requesting ordinary unload for each. 6–14 were upper layouts with an explicit retention rule. Other retained zones remained subject to the existing [world unload rules](../../../Assets/Scripts/Gameplay/World/Map/OverworldZoneManager.cs). The survey's complete temporary cache would have selected format 9 for 32 of the 32 worlds. The live world kept its own format.

| Control | Cached | Raised | Format | Bytes on wire | Generate and place | Restore |
|---|---:|---:|---:|---:|---:|---:|
| 65 · (13, 5) | 1 | 0 | 8 | 1,956,596 | 66.4 ms | 35.2 ms |
| 65 · (6, 6) | 1 | 1 | 9 | 2,219,594 | 187.0 ms | 37.4 ms |
| 64 · ordinary start | 1 | 0 | 8 | 2,565,250 | 1,253.7 ms | 254.1 ms |
| 64 · start and two endpoints | 3 | 0 | 8 | 7,533,171 | 2,371.9 ms | 521.1 ms |
| 64 · start and seven endpoints | 8 | 1 | 9 | 18,464,813 | 3,104.3 ms | 770.8 ms |

The two configured seed-65 cases exercise actual generated ground and raised zones. The endpoint cases each begin in a fresh process. Startup for those cases includes generating the named endpoints. Existing settlement content dominates those costs. This is a sizing control with no new job state. The timing samples include runtime warm-up and competing machine load. The three terrain processes ran concurrently. Allocation totals include temporary work and measurement buffers. They do not measure resident memory. All MB use decimal units.

**First operating budget.** For the initial service materialize the two required endpoints and only the intermediate zone currently needed by the worker or a pending physical handoff. Respect existing retention owners, release the travel claim as soon as its job ends and measure actual retained counts again. Materializing a full candidate ring with the live manager would defeat that budget even after ordinary unload. Production needs compact read-only terrain information, revalidation at the crossing, and explicit ownership of any real changes. Repeat the unrelated-shop check with one and six bound services when they exist.

## 11 · Independent ground planner

[TravelPlanner](../../../Assets/Scripts/Gameplay/World/Travel/TravelPlanner.cs) searches a bounded set of zone IDs. Candidate standing squares and the traveler are independent of merchants and jobs. A Manhattan lower bound to the rectangle containing the valid goals prioritizes search. Each move costs one plus 40 for an exposed cell, six for a crossing and one for a perimeter destination. This is a route score. The turn owner still owns elapsed time and energy.

[TravelGround](../../../Assets/Scripts/Gameplay/World/Travel/TravelGround.cs) reads real cached terrain first. It applies the porter's clearance check, projected mire load, ground step destinations and opposing edge positions. It refuses visible threats at the start, adjacent hostile contact, known immediate danger, unsupported floors, towing and multi-cell bodies. Other exposure can influence the chosen walk. [WalkRules](../../../Assets/Scripts/Gameplay/World/Travel/TravelPoint.cs) can add an access veto or a known danger. A supplied read-only survey can describe a missing eligible zone for the specified world, traveler and load. Without suitable evidence, passage stays closed. The planner never calls `GetZone`.

`AreNeighbors` checks address continuity. `CanStep` checks one edge against real cached terrain and the supplied permissions again. It cannot generate a missing zone or let a survey authorize a live step. The action owner must verify the actual worker, position, duty, current turn and movement callbacks. No travel feature was activated by this probe.

[16 focused tests passed](11/tests.log). [Five independent Sill–Quillhold runs](11/walk.jsonl) used seeds 64, 5, 11, 12 and 15. They found five crossings and zero exposure each. Reversing the available zones, starts and goals produced identical steps. Each edge passed the actual-terrain preflight. Seed 64 required 341 steps. The first search took 30.94 ms and allocated 1.34 MB after 19 test zones were prepared. Preparing those zones took 3.30 seconds and allocated 2,532 MB cumulatively. This separates the cost of search from the much larger cost of obtaining terrain. Run `python3 -B Tools/TradeRouteStudy/survey_safety.py --phase 11 --seeds 64,5,11,12,15` to repeat the [generated walk check](../../../Tools/TradeRouteStudy/SurveySafetyWalk.cs).

## 17 · Bounded founding before the first turn

[RoadFounding](../../../Assets/Scripts/Gameplay/World/Travel/RoadFounding.cs) establishes a real two-way walk during explicit new-world setup. The starting zone and both businesses must already exist. The caller supplies a worker, candidate standing squares, the corridor and both cargo weights. The [search](../../../Assets/Scripts/Gameplay/World/Travel/SparseTravelSurvey.cs) first treats unknown eligible terrain as open to estimate the cheapest possible path. Only the next unresolved zone ID is exposed. Each call to `Advance` may generate one actual zone. A refused site becomes impassable in both directions. The search repeats against the actual cells. Once a selected walk uses only verified terrain, making any remaining unknown cells worse cannot make another path cheaper. Ties use sorted zone and cell addresses so the result is independent of other equal-cost frontier entries.

The default budget is eight requests including refusals. Exhaustion, a missing endpoint, no return, an immediate danger or even one remaining exposed visit holds publication. A failed attempt can leave deliberately generated world content. Never call this from a quote or an existing save. `TryPublish` rechecks each edge against the current cells. [EstablishedRoadPart](../../../Assets/Scripts/Gameplay/World/Travel/EstablishedRoadPart.cs) on the world entity saves the ID, world seed, policy version and both ordered ground walks. It stores no speculative tiles and grants no right of entry. A changed load, threat, worker or passage still needs validation at booking and on the worker's action. The supplied segment ID is `sill-quillhold`. The bootstrap caller controls enrollment.

The [C# experiment](../../../Tools/TradeRouteStudy/SurveySafetyFounding.cs) uses the production eight neighboring counter squares, a one-pound lamp oil load and an empty return to the same starting square. The 11 control used cardinal counter squares, explaining the seed-64 difference of two steps. All three seeds chose exactly the same cells as full generation on both legs. The chosen walk worked with an unplaced worker and with that worker on the actual starting square. In each case four intermediate zones joined the three existing zones. A full candidate sweep would have cached 19. No player visits, entry messages, clock advances or existing player, worker or counter inventory changes were observed. Gantry's resulting ordinary and special stock payload matched a separate control. Intentional world building consumes real IDs.

| Seed | Steps each way | Build time | Longest advance | Thread allocation | Sampled heap increase | Retained increase | IDs used |
|---|---:|---:|---:|---:|---:|---:|---:|
| [64](17/founding/64.json) | 339 | 1,057 ms | 712 ms | 719 MB | 75.2 MB | 22.90 MB | 9,109 |
| [2026](17/founding/2026.json) | 347 | 939 ms | 689 ms | 637 MB | 58.4 MB | 22.97 MB | 9,028 |
| [938721](17/founding/938721.json) | 344 | 900 ms | 660 ms | 658 MB | 75.7 MB | 22.80 MB | 9,013 |

| Seed | Control save | Founded save | Format | Write | Restore |
|---|---:|---:|---:|---:|---:|
| 64 | 7,612,528 B | 15,589,171 B | 9 | 37 ms | 286 ms |
| 2026 | 7,585,475 B | 15,516,209 B | 9 | 34 ms | 271 ms |
| 938721 | 7,619,682 B | 15,517,494 B | 8 | 34 ms | 266 ms |

Save and load checks compared exact addresses, policy, world, player, worker, cached zones and discoveries. Heap figures use `GC.GetTotalMemory` before and after collection, with a sample after each advance. Transient peaks inside a generation pass may be higher. Build times exclude endpoint setup. The full sweep allocated 2,187–2,297 MB incrementally and took 2.21–2.38 seconds. The one-zone limit is a work bound. **Keep this in loading.** Even one measured advance substantially exceeds an interactive frame. Repeat timing and memory measurements natively before enabling more segments.

Run `python3 -B Tools/TradeRouteStudy/survey_safety.py --phase founding --seeds 64,2026,938721` to compare three fresh processes per seed. The control and full sweeps are test fixtures. Production founding runs entirely in C# in the game world.

### Alternative measured in isolation

The [cold producer experiment](../../../Tools/TradeRouteStudy/SurveySafetySparse.cs) started without a seed cache. A separate worker process built one detached zone at a time and supplied one byte per cell per load profile. Four intermediate samples provided 16,000 bytes of raw terrain for each of [64](17/sparse/64.json), [2026](17/sparse/2026.json) and [938721](17/sparse/938721.json), retaining no intermediate zones in the consumer. Each full comparison verified the supplied masks and both walks. The worker required 2.30–2.44 seconds end to end including process startup. This uses the earlier cardinal stances. Repeat with `--phase 17 --seeds 64,2026,938721`.

Omitting stock, containers and hauling changed five loaded cell readings on seed 64 including one risk reading. The [private per-builder profile](17/sparse/profile.csv) for zone (11, 9) on seed 64 attributed about 599 MB of allocations to the Spread exploration pass. The trace wrapped each builder in its existing order, with columns zone, builder, milliseconds and cumulative managed bytes. Keep the complete generation rules. The prototype's external worker is unnecessary for actual founding.

## Reproduction and limits

Run `python3 -B Tools/TradeRouteStudy/survey_safety.py --workers 3` from the repository root. The default of one worker runs the three roles serially. Add `--seeds 64,20` for a smaller run. The script builds a private runner under `/tmp`, verifies exactly one passing NUnit case per process and retains the raw logs, comparison files, summaries and XML there. The archived CSVs are read-only inputs. The runner reports geometry changes separately from parity failures.

This measurement used the shared working tree based on `c1435edc6`, including the stock-origin repair and concurrent work, with .NET SDK 10.0.105 on Apple silicon. [The runner's hash patch](../../../Tools/EditModeRunner/patch.py) makes zone generation reproducible between processes and can change the layout for a given native seed. Native Unity timing, memory, scene initialization, rendering, active encounters, save files on disk and shipping preview integration remain unmeasured. The private process boundary is a diagnostic technique. It does not establish that an in-process preview or background Unity generation is safe.
