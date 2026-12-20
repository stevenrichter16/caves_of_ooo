# 52 · Cold gameplay and elapsed trade costs

**Recommendation. Keep broad activation experimental until the startup, save and catch-up costs are addressed.** All three are large even with one road. The [proposed review targets](../../../DesignLab/TRADE-ROUTE-IMPLEMENTATION.md#diagnostics-and-performance) compare the same seed with the switch disabled. A failed or blocked route still incurs setup and retention costs.

There were 45 successful runs. Restricting the comparison to seeds 64, 1 and 16, where all six services enrolled, gives nine exact off / six pairs. For each pair the time and size increase uses its own disabled value as denominator. Turn cost uses the difference between each run's p95 player-turn time.

| Proposed target | Observed on the nine six-service pairs | Result |
|---|---|---|
| At most 10% additional time to first input | +1,096% median, +1,888% worst | All nine over |
| At most 10% additional save size | +2,163% median, +2,643% worst | All nine over |
| Under 1 ms additional p95 turn work | +1.620 ms median, +3.225 ms worst | Six of nine over |
| At most 4 ms uninterrupted catch-up | 500–1,167 ms for one week, 72–133 ms to next band | All nine over |

Ordinary turn results were sensitive to scheduling noise. The same aggregate over all 15 pairs, including the four-service seeds, gave a median p95 difference of +0.554 ms and seven cases over 1 ms. The paired comparison measures incremental gameplay cost. Subtracting independent medians from the next table can give a different answer.

## Matched results

Each cell gives median / p95 across 15 fresh processes per mode. For a row marked p95 or median, first compute that statistic within each run. The outer p95 is nearest rank, which with 15 runs is the largest measured value. The [raw rows](Costs.csv) retain all modes, calls, allocations, individual maxima and measurements on blocked seeds. Binary memory units use 1,048,576 bytes per MiB.

| Metric | Off | One attempted | All attempted with watches |
|---|---:|---:|---:|
| Opening through creature registration, ms | 361.6 / 708.9 | 2,618.3 / 3,937.1 | 5,853.2 / 7,299.8 |
| Trade founding alone, ms | 0.0 / 0.0 | 2,166.9 / 3,182.4 | 5,367.1 / 6,811.0 |
| Opening through first input, ms | 376.6 / 747.1 | 2,631.8 / 3,970.4 | 5,869.2 / 7,312.2 |
| Median player turn, ms | 0.398 / 0.945 | 0.367 / 0.744 | 0.956 / 1.677 |
| p95 player turn, ms | 2.977 / 9.775 | 2.703 / 7.066 | 4.041 / 7.636 |
| p95 single elapsed tick, ms | 0.00038 / 0.00054 | 0.00137 / 0.03225 | 0.04104 / 0.08642 |
| p95 map-sized advance, ms | 0.0005 / 0.0190 | 0.0655 / 0.3626 | 0.7412 / 1.4752 |
| p95 short-rest advance, ms | 0.0004 / 0.0020 | 0.1991 / 4.8305 | 5.3422 / 10.4936 |
| Next-band advance, ms | 0.0038 / 0.0056 | 2.8433 / 12.4132 | 76.6629 / 133.4247 |
| Seven-day advance, ms | 0.0004 / 0.0005 | 185.4049 / 435.4674 | 673.0381 / 1,166.9385 |
| Save to memory, ms | 15.4 / 33.8 | 64.8 / 128.2 | 207.4 / 343.6 |
| Load from memory, ms | 69.1 / 147.6 | 434.8 / 721.2 | 1,327.8 / 2,416.3 |
| Save stream, MiB | 2.42 / 2.44 | 17.18 / 19.02 | 55.27 / 66.12 |
| Allocated through first input, MiB | 120.5 / 121.8 | 905.8 / 1,188.1 | 2,021.9 / 2,283.7 |
| Allocated per ordinary turn, KiB | 29.9 / 31.9 | 31.1 / 33.1 | 38.2 / 39.7 |
| Allocated per seven-day advance, MiB | 0.0 / 0.0 | 17.6 / 20.8 | 44.1 / 91.6 |
| Managed heap growth at first input, MiB | 8.6 / 8.6 | 53.0 / 58.8 | 174.8 / 220.1 |
| Managed heap growth before save, MiB | 11.0 / 11.2 | 59.3 / 64.2 | 172.2 / 218.6 |
| Highest observed managed heap growth, MiB | 25.2 / 40.4 | 99.0 / 132.1 | 213.8 / 279.9 |

### Per seed

The three runs per seed and mode are summarized by their medians. Times in ms. A 0.0 week with a refused single road indicates the empty schedule took less than 0.05 ms.

| Seed | Input off | Input one | Input all | Turn p95 off | Turn p95 one | Turn p95 all | Week one | Week all |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 64 | 377 | 2,632 | 3,887 | 2.24 | 2.47 | 3.86 | 214.3 | 1,042.4 |
| 1 | 447 | 2,638 | 6,127 | 5.82 | 3.28 | 5.96 | 240.0 | 566.3 |
| 10 | 653 | 3,244 | 6,282 | 5.12 | 3.30 | 2.60 | 0.0 | 394.9 |
| 16 | 368 | 2,643 | 6,472 | 2.06 | 2.91 | 4.82 | 196.0 | 738.1 |
| 20 | 330 | 690 | 3,173 | 2.70 | 2.34 | 3.26 | 0.0 | 452.9 |

The first two data columns below show one / all. The remaining columns describe only the all-services attempt. Dispatch and receipt counts span the entire run, including the opening departure. A returning ink shipment is part of its outward consignment here. A barter return counts once. The final snapshot can still have freight in transit. A crossing is one single-step elapsed clock call during which at least one physical freight worker changed zones. The timing includes other work due in the same tick.

| Seed | Lines enrolled | Loaded zones | Dispatches | Receipts | Bookings | Peak journey workers | Peak guards on duty | Crossing ticks | Slowest crossing, ms |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 64 | 1 / 6 | 7 / 26 | 29 | 27 | 3 | 3 | 1 | 54 | 2.111 |
| 1 | 1 / 6 | 8 / 27 | 6 | 5 | 3 | 3 | 1 | 6 | 4.740 |
| 10 | 0 / 4 | 9 / 31 | 19 | 19 | 0 | 1 | 0 | 38 | 4.360 |
| 16 | 1 / 6 | 9 / 33 | 29 | 28 | 3 | 3 | 1 | 58 | 0.893 |
| 20 | 0 / 4 | 3 / 21 | 19 | 18 | 0 | 2 | 0 | 34 | 2.229 |

The longest observed crossing tick was 4.740 ms on seed 1, repetition 1 at tick 3949, from (7,6) to (7,7). The largest individual elapsed tick across all-services attempts was 35.950 ms. The slowest map-sized advance was 1.733 ms and the slowest short-rest-sized advance was 10.494 ms. Seed 64 had the longest seven-day call at 1,166.939 ms. These are measured calls on a shared development machine. They include any runtime pauses during the call.

### Why seed 1 delivered less

A separate instrumented replay with all services found a dog on the shared carrier’s next square in the active starting zone. [Friendly traffic yields](../../../../Assets/Scripts/Gameplay/World/Travel/JourneyPart.Detour.cs). Elapsed clock advances move scheduled workers while local pets wait for a tactical turn. The porter was alive, registered and scheduled. The shared Sill worker could accept no other job while occupied. The independent spike line kept moving. A second replay resumed ordinary turns after tick 111000. The dog moved by 111010 and the porter advanced at 111020. This is a real delay during long rests. It also reduces measured throughput on that seed. [Diagnostic excerpts](Costs-traffic.txt) come from the extra run and do not contribute to the timing summaries.

**Later correction.** The table preserves the original timings. Authorized pedestrians can now try a local reconnect after a sustained nonplayer obstruction. In the seed 1 replay Nell passed the dog and both goods were received by tick 10950. The [movement controls](../Unity/traffic.xml) include failure, player blocking, reopening and Continue. The [boot check](../Unity/play64.txt) also confirms that an ordinary Continue choice no longer needs a disposable six-road world. New world generation, memory and the synchronous skip remain significant costs.

## Scope and controls

- Apple M5, 10 active CPUs, 32 GiB RAM, macOS 26.0, .NET SDK 10.0.105 and runtime 10.0.5, Release build of the existing net8.0 runner with its stable surface identifiers. Other development activity continued on the machine. Treat timing as an order-of-magnitude check. Absolute Unity load and frame times require a native run.
- One process per seed, mode and repetition. Mode order rotates over three repetitions. First use of gameplay code includes JIT work. Compilation, process startup, NUnit discovery, blueprint and loot setup, and faction initialization occur before the stopwatch.
- The [fixture](../../../../Tools/TradeRouteStudy/TradeCosts.cs) creates a new detached overworld, narrative, gas and crop parts, ordinary player, classic loadout, recipe book, automatic fresh start and active turn list. It seeds creature brains by registration order. Every sample starts with the player in `Overworld.11.10.0` with nine registered active actors. No renderer, build picker, scene startup, input polling, extra bootstrap kits, farm plot changes or storylet dispatch. First input means the first real player turn returned by the game core.
- Off skips founding. One calls the standalone Sill–Quillhold service with 50 rounds. All calls full enrollment with watches and 50 rounds. The two oil routes hold on standalone seeds 10 and 20, leaving four working services without a watch. Each run measures actual enrollment. The attempt is included even when one yields zero lines.
- Each run measures 64 player end-turn cycles including registered AI, 32 map-sized advances of 10 ticks, 12 short-rest-sized advances of 60 ticks, then 24,000 individual elapsed ticks covering a two-day service period. It follows with the next-band jump of 1,310 ticks and one uninterrupted 84,000-tick advance starting at tick 27,000. Map and rest samples price the clock component only. They exclude player movement, healing, threat checks and display.
- Crossing observations cover only the two-day single-step phase. A worker that crossed during the preceding tactical or batched phases can have zero recorded crossings. The raw rows use −1 for absent crossing samples. Journey and guard peaks count separate memberships sampled at call boundaries. Their maxima need not coincide. They exclude unscheduled bench workers and may miss a start and finish wholly inside a batched call.
- Zone counts cover successfully materialized live cache entries. Each run starts with one at placement, and counts match at enrollment, observed peak, before saving and after loading. Detached scratch terrain and rejected candidates outside that cache are excluded. Allocation figures count current-thread bytes and include transient objects. They cannot be interpreted as retained memory. Managed heap growth is measured relative to a forced collection before world construction. Opening and end live samples use collections outside timed sections. The peak is sampled after opening, player turns, elapsed batches and every 128 individual ticks. It is a lower bound that excludes save and load, unmanaged allocations and unobserved transient spikes.
- Save timing covers capture and serialization to a new memory stream. Load timing covers deserialization into another session while the original is still live. The test verifies loaded clock, number of commercial services and zone count. There is no file I/O or rendering in these timings.

## Next performance work

1. Profile by generated zone and by search pass first. Reuse validated terrain within a single founding pass and preserve the same accepted paths and refusal reasons.
2. Measure the save cost of each retained zone. Before omitting any zone, prove restoration of stock, terrain changes, occupants, offscreen duties and persisted identities under both save paths.
3. Bound the elapsed-work loop at deterministic tick boundaries. Compare clocks, balances, crossings, deliveries and queued work against an unsliced control before timing the new slices. A synchronous week in this study occupies the caller for its full measured duration.
4. Recheck the friendly-obstacle case with an authorized local bypass after repeated waiting. Retain the obstruction and all scheduled visits. Never move the blocker to facilitate a shipment.

## Reproduction

Run from the repository root in Bash or zsh. The shell creates a disposable project. The runner reads current project source, applies its deterministic test-only hash substitution there, and writes one CSV per repetition and a separate NUnit result per process. The archived CSV prepends a repetition number and combines those three files.

```bash
export COO_REPO="$PWD" COO_QUIET=1
project="$COO_REPO/Tools/EditModeRunner"
work=$(mktemp -d /tmp/trade-cost.XXXXXXXX)
echo "$work"
cd "$work"
cp -R "$project"/{Stubs,Program.cs,EditModeRunner.csproj,patch.py} .
printf '%s' '<Project><ItemGroup><Compile Include="$(RepoRoot)/Tools/TradeRouteStudy/TradeCosts.cs"/><Compile Include="$(RepoRoot)/Assets/Tests/EditMode/Gameplay/World/DensityLootCensusTests.cs"/><Compile Include="$(RepoRoot)/Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.cs"/></ItemGroup></Project>' > tests.props
python3 -B patch.py || exit 1
dotnet build -c Release -nologo -v q > build-release.log 2>&1 || { grep 'error ' build-release.log | head; exit 1; }
for round in 1 2 3; do
  export STUDY_COSTS="costs-$round.csv"
  case $round in
    1) order=(off one all);;
    2) order=(one all off);;
    3) order=(all off one);;
  esac
  for STUDY_SEEDS in 64 1 10 16 20; do
    export STUDY_SEEDS
    for STUDY_MODES in "${order[@]}"; do
      export STUDY_MODES
      name="$round-$STUDY_SEEDS-$STUDY_MODES"
      dotnet bin/Release/net8.0/EditModeRunner.dll --workers=1 --result="$name.xml" --where "method == TradeCostStudy" > "$name.log" 2>&1 || { tail -45 "$name.log"; exit 1; }
      printf 'Completed %s\n' "$name"
    done
  done
done
```

For a native comparison, include the fixture beside `TradeFoundingTests.cs` in a disposable Unity test project. Set `STUDY_COSTS` to a writable absolute CSV path and run `CavesOfOoo.Tests.TradeFoundingTests.TradeCostStudy` with one worker. Supply one seed and one mode per process for cold results. The multiple-mode default is useful as a functional smoke test and reuses process state.
