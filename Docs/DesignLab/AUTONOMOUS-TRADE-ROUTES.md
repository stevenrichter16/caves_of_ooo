# Trade roads that predate the player

Isolated gameplay study · 18 December 2026 · 32 seeds · No changes to the live game

See the [game design](TRADE-ROUTE-DESIGN.md) for the people, businesses and stories on these roads and the [implementation plan](TRADE-ROUTE-IMPLEMENTATION.md) for the replay comparison, rollout and tests.

**Keep the trading partners fixed. Let the seed decide which paths people have worn into the ground.** Give each route a usual crossing and a real buyer before the first turn. A traveler who follows a porter out of Sill should be able to learn which way around the river works in this world.

## Which routes to ship

Ship Sill–Quillhold first. Its two-way exchange lasted longest on existing funds. Next add Cinderhold–Gantry for a short supply run. Add the second line into Gantry and the three linked southern services once stock use and financing work while the player is away. Together the six routes connect seven settlements. The figures below come from the trial's one-unit loads. Each route made six round trips in each of the 32 worlds.

| Route | Outbound and return cargo | Median round trip in world ticks | Worlds with no exposed tile |
|---|---|---:|---:|
| Cinderhold → Gantry | Smith's iron spike to the exchange. Empty return. | 2,040 | 32/32 |
| Sill ↔ Quillhold | Lamp oil to the scribe. Ink back to the provisioner. | 6,950 | 30/32 |
| Sill → Gantry | Lamp oil to the exchange. Empty return. | 6,280 | 30/32 |
| Sill → Tally | Dried meat for Tally's southbound load. Empty return. | 3,620 | 30/32 |
| Tally ↔ Wellmeet | The incoming ration in exchange for pale salt. | 4,430 | 31/32 |
| Tally → Marrowstye | The returned salt to the scribe's counter. Empty return. | 5,310 | 32/32 |

The southern three are one supply chain. Tally's merchant started with no pale salt in all 32 worlds. The Marrowstye worker could leave only when an actual unit came back from Wellmeet. The food and salt counts had to exceed Tally's starting stock before either onward dispatch. A blocked trip can therefore stop another town's supply. For release, give the salt a use in Marrowstye's preservation trade and connect Gantry's imports to actual local orders.

## What the seed changed

**Sill to Tally is the best demonstration.** Both are on world column 10. In all 32 worlds four complete rows of liquid blocked a straight southbound freight walk through Sill. Even with a free choice of crossing tile, staying on the direct chain of chunks failed 32 times. Allowing the neighboring chunks succeeded 32 times. The chosen path left to the west in 21 worlds and to the east in 11. Seed 1 went east, seed 64 west.

**The destination building matters too.** In seed 64 the shortest walk to Wellmeet's merchant took 193 steps with 30 exposed cells. Steering around danger on the way to the same desk took 195 steps and still exposed six cells. The quartermaster held salt and took barter. Trading there instead took 231 steps with zero exposed cells. The planner chose that desk in six worlds. It must be selected before the order is funded, with its own stock and consent.

| One outward walk per route and seed | Exposed cell visits | Total steps |
|---|---:|---:|
| Shortest walk with passable footing | 5,230 | 44,721 |
| Prefer lower exposure, retain each original desk | 64 | 45,745 |
| Same preferences, allow the alternate Wellmeet desk | 30 | 45,802 |

That is 99.4% less exposure for 2.4% more walking in this sample. Of 192 paths, 185 avoided every observed hostile sightline under the test rule. The remaining seven share just two trouble spots. The three departures from Sill shared an exposed approach to the provisioner in seeds 10 and 20. The approach in Wellmeet stayed exposed in seed 16. These are good places for a different loading post or a guarded departure. A carrier facing a live threat should wait, retreat or seek protection.

An exposed cell here means the porter can see a hostile creature within the local porter's sight check, up to eight squares by Chebyshev distance. The counts include the standing squares at the shops. They measure initial exposure along a path, not attacks, survival or future danger. No creatures fought or pursued the carriers in the experiment.

## How the routes were chosen

1. Generate the current overworld with exploration enabled. Resolve the named places through [WorldMapAuthoring](../../Assets/Scripts/Gameplay/World/Map/WorldMapAuthoring.cs) and find the actual trader by role. Use the generated shop's adjacent clear squares. Copying shop coordinates between worlds fails.
2. Test the nominated sequence of chunks first at edge midpoints, then with any aligned entry and exit. For the network comparison, both planners may also enter the chunks immediately north, east, south or west of that sequence. Exclude unrelated points of interest. Search actual 80 × 25 cell grids, with cardinal moves and exact opposite-edge landings.
3. Reject unsafe footing with [LocalPorterPart.ClearStep](../../Assets/Scripts/Gameplay/AI/LocalPorterPart.cs), check the proposed weight on firm mire, and exclude invalid arrival squares. Compare shortest steps with a weighted search. Each step costs one, an exposed cell adds 40, a zone crossing adds six, and an edge cell adds one to discourage long walks along the map boundary. These are experimental preferences. Only the measured walk, footing surcharge and handling actions advance time.
4. Choose the less exposed eligible Wellmeet counter if needed. Fix the six paths at tick zero, before an active zone or player exists. Reuse them on every trip, checking each move and transfer. Save the chosen crossing pairs and route bends in a live implementation so later visits and Continue preserve the same road.

**Other candidates.** The farmer's seed run from Sill to Gantry reached the selected merchant in 27/32 worlds. The provisioner's oil reached the same town in 32/32. Gantry–Posy reached the inn in only 23/32, and only 11 Posy inns had ordinary honeycomb. Tine–Quillhold had a walk in all 32 but no ordinary roast perch at opening. Sumphold's selected merchant also lacked the proposed timber for Tine. Tine's special roast depends on a working weir. Keep those routes conditional. Morrowfast–Cinderhold had opening goods and a path in all 32, but 31 of those first walks had exposure and this study did not establish recurring cord exports. It is the next candidate to trial.

## What has to keep running

The trial created dedicated GleanersPorter actors, with no player, escort, booking or visit. It used the project's inventories, transaction snapshots, stack splits, shop stock, currency transfers, movement vetoes, cell-entry effects and zone transfers. A worker had to reach the shop, carry the same cargo over every seam, and return with an empty inventory after settlement. On every successful circuit the sum of participating wallets stayed constant. The main trial moved 2,688 drams in wages over 1,152 round trips and 549,624 individual steps.

**Experimental rules.** Each buyer pays the item's base commerce value and a two-dram delivery fee. Tally pays its barter carrier two drams for the round trip. Wellmeet swaps one ration for one salt without exchanging drams. Those terms are proposed contracts. Normal retail quotes for the test porter gave a 55-dram ask for a Cinderhold spike and a one-dram bid in Gantry. The game also has separate, player-facing ballast demand at Wellmeet and a manifest-gated Gantry salt consignment. Neither was used to pay for the trial.

Each world ran six cycles, with one departure slot per game day in dependency order. A day is 12,000 ticks. The clock was advanced in batches using the worker's walking cost and ten ticks per stop. The longest round trip took 8,560 ticks. The workers ran in turn, with other actors stationary. This establishes independent movement and custody under a controlled schedule. Concurrent traffic, changing hazards, combat, save and reload during a trip, and native performance remain untested.

The trial explicitly ran opening stock upkeep and regular staple replenishment for suppliers. It allowed one new imported unit above baseline per customer and modeled local use by consuming a unit before the next cycle. These assumptions matter because the game currently runs normal shop upkeep on entry.

### When the trade dries up

Two fresh worlds, seeds 64 and 1729, gave identical results under three additional conditions. A hold below means the next dispatch could not start.

| Condition | Observed behavior in each world |
|---|---|
| Leave every import on the receiving shelf | Five routes made one trip each. Sill sent a second ration to Tally, which then sat unsold. |
| Use imports each cycle, keep the initial cash supply | In 30 cycles, Sill–Quillhold completed all 30. Gantry paid for 28 spikes and 27 oil shipments before its shared purse ran low. Marrowstye afforded seven salt deliveries. The eighth sat in Tally, which then held a ninth ration. |
| Use imports and call ordinary zone restocking once per cycle in the trading towns | All six services completed 30 cycles. The participating purses gained 528 new drams per world from upkeep, and barter stock could refill. This would change the economy if applied to every town offscreen. |

**Recommendation.** Fund each departure from a specific order. Let a local use or sale free space for the next delivery. Give Gantry a shared purchasing budget and Marrowstye income from preservation jobs. Hold when the order, goods, budget or carrier is missing. Reserve a minimum for local players before exporting the last staple. Avoid running full town restocks on each caravan arrival. Keep Wellmeet's swap independent of its four-measure ballast project, and leave Gantry's gated salt import intact.

### What a player should encounter

- **At spawn**, the usual paths and counters already exist. Stagger departures deterministically. For a worker starting mid-trip, book the real load and funds first, move the worker to the elapsed step on the validated route, and save that single state. Do not award a history of sales during world creation. Worn ground, a sign at the actual turn and a counter's last receipt can make the local path discoverable without exposing unexplored terrain.
- **Away from the player**, a world-owned schedule should advance on the [saved tick count](../../Assets/Scripts/Gameplay/Turns/WorldClock.cs), including rest and map travel. Store each worker's identity, current leg, next event, cargo, source, receiver and outstanding payment. Charge once for pickup and settle once at receipt. Bound catch-up after long absences. Cache the path through each crossing and the underlying generation version. The prototype eagerly generated corridor chunks for measurement. Profile and bound that work before putting it on a game's startup path.
- **On the road**, use one worker and one inventory whether or not the player is present. Recheck nearby ground and hostiles before each active step. Prefer a short local detour, then a known alternate crossing. Pause at the last confirmed safe tile if the bank floods, the destination is blocked or the receiver has died. Rejoin the usual road when possible. A newly dug trench should change tomorrow's traffic, and an open bridge should attract it.
- **Before release**, test two carriers sharing a crossing, a save made with cargo at a seam, a blocked landing after Continue, a dead worker, and a multi-day jump while the player stays underground. The same receipt, goods and money must be accounted for once. Exercise a newly generated, never-visited town as well as a modified one.

[WorldTravellers](../../Assets/Scripts/Gameplay/World/WorldTravellers.cs) produces entry encounters. [EconomyUpkeep](../../Assets/Scripts/Gameplay/Economy/EconomyUpkeep.cs) works on entry too. [WestBankFieldRun](../../Assets/Scripts/Gameplay/World/WestBankFieldRun.cs) provides a useful example of a physical boundary transfer for a specific local order. The [trade route proposal](../TRADE-ROUTES.md) covers player freight and payment terms. The autonomous schedule above is a separate proposal for ordinary town business.

## Reproduce the investigation

From the project root, run `Tools/TradeRouteStudy/run.sh` for the survey and network. Run `Tools/TradeRouteStudy/run.sh --controls` for the two-world economic checks. Each run prints its private output directory. Set `STUDY_SEEDS=64,1729` to select worlds, or `STUDY_MASKS=1` for terrain grids along the traversed chunks. The source is in [RouteStudy.cs](../../Tools/TradeRouteStudy/RouteStudy.cs) and [Dispatch.cs](../../Tools/TradeRouteStudy/Dispatch.cs).

The study used the local project at 5bb63daff with existing uncommitted edits and the [standalone runner](../../Tools/EditModeRunner/README.md) on .NET 10.0.5. The runner uses a deterministic string hash and Unity stubs. Exact terrain for a given seed can differ in Unity. Fresh-process repeats for seeds 64 and 1729 matched the survey, paths and dispatch records byte for byte. Neither Unity nor Unity MCP was used.

- [Survey](../Verification/TradeRouteStudy/survey.csv) contains ten candidate pairs per seed. Zero steps means no eligible path in that test. Opening supply excludes protected special stock. Price columns are per-unit retail quotes for comparison, including hypothetical goods and barter values.
- [Dispatch](../Verification/TradeRouteStudy/dispatch.csv) compares the shortest walk with the selected path. Exposure counts include both endpoints. Times are for one round trip. [Original counters](../Verification/TradeRouteStudy/fixed-counter.csv) retain the original Wellmeet merchant on the same seeds.
- [Walks](../Verification/TradeRouteStudy/paths.csv) records the turning points of each path and every exposed square. A pair `X.Y` uses whole-world cell coordinates, with X equal to 80 times the chunk column plus local x and Y equal to 25 times the chunk row plus local y. Adjacent points connect horizontally or vertically.
- The three economic controls record [unused imports](../Verification/TradeRouteStudy/unused.csv), [finite purses](../Verification/TradeRouteStudy/finite.csv), [restock on a timer](../Verification/TradeRouteStudy/upkeep.csv) and [additional currency](../Verification/TradeRouteStudy/upkeep-drams.txt).
