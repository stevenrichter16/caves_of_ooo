# Ten years of autonomous trade across 32 seeds

20 December 2026 · [Design record](../../../../DesignLab/TRADE-ROUTE-RENEWAL.md) · [Three-year study](../Benchmark/README.md) · [Audit script](../../../../../Tools/TradeRouteStudy/verify_decade.py)

**All 177 services still operating after three years kept trading through day 3,650.** Twenty-seven worlds sustained all six services. The other five sustained three each. Each working service completed 1,825 outward uses and 1,825 homecomings. All 192 pairs are visible in the [seed and service table](summary.csv).

## What changed over ten years

| Service | Sustained worlds | Outward uses | Return uses |
|---|---:|---:|---:|
| Sill → Quillhold | 28 | 51,100 | 51,100 |
| Cinderhold → Gantry | 28 | 51,300 | 51,272 |
| Sill → Gantry | 28 | 51,100 | 51,072 |
| Sill → Tally | 31 | 56,575 | 56,513 |
| Tally ↔ Wellmeet | 31 | 56,575 | 56,575 |
| Tally → Marrowstye Intake | 31 | 56,575 | 56,513 |
| **Total** | **177** | **323,225** | **323,045** |

Uses measure work on each leg. A ration forwarded by Tally and later eaten at Wellmeet participates in both services. Totals include 200 finite repairs in four partially connected worlds. Of 323,226 outward deliveries, exactly one ration was still unused at the close. The 34 accepted returns awaiting their next use comprised 31 preserved meals in the southern supply chains and three lunches in worlds with [one extra local refill](../Benchmark/local-fuel.csv). These outstanding quantities were stable at comparable checkpoints. The lots themselves turned over on operating lines.

**Output.** Each sustained service added exactly 15 departures, acceptances, homecomings, outward uses, returns and return uses in all 118 full 30-day windows starting on day 100. Each added another five in the last ten days. The [annual ledger](annual.csv) records 32,470 outward uses in year one. After the four 50-repair contracts ended, even years had 32,335 uses and odd years 32,270. The 365-day boundary alternates between halves of a two-day schedule. Every two-year span between anniversaries had 64,605 uses, including years nine and ten. No service lost throughput as it aged.

**Currency.** The [world ledger](worlds.csv) covers 4,352 checkpoints. Across the 32 starts the combined balance was 547,710 drams. Each world preserved its own total at every checkpoint and reload, counting creature wallets and committed escrow. The [individual accounts](accounts.csv) cover 554 participants across the worlds. After day 130 each matched their own spendable cash, wallet, escrow and carried weight at every sampled even cutoff. Odd anniversaries matched the same point in the earlier cycle. Freight wages totaled 1,179,460 drams and reconciled to table receipts plus carrier reserves. Paid counter work earned 3,948,574 drams after 14,136 one-dram discounts. These are cumulative payments made with circulating currency.

**Stock and work.** Direct inventories of participants and physical gathering sites contained 21,894 units at opening. On day 130 they held 8,093 units across 890 owners and sites. Those counts matched by owner and product at all 122 sampled even cutoffs from day 130 through the end. This check compares quantities, allowing fresh lots to replace consumed ones. Physical harvests and paid production continued. The number of cached zones never grew within a run. At most 90 live commercial orders remained in any world at a checkpoint. Across the 32 worlds, 530,462 receipts had been compacted by the end.

The [stock ledger](stocks.csv) uses day 130 as the reference. Earlier difference columns are zero because comparison has yet to start. `changedBalances` counts owner and product pairs with a different quantity, `netUnits` sums signed differences and `inputChanges` sums absolute differences. The check covers top-level inventory stacks. For the native ten-day continuations the comparison starts from the loaded day-3,640 quantities. It does not certify every item's durability, charge or contents. The [route ledger](routes.csv) records working stock, retained units, demand, actual consumption, paid prices, wages and returns separately.

## Why fifteen combinations were inactive

- **6, 16, 20, 1729.** A Soot Gremlin blocked safe access to Sill's provisioner. Eight oil roads failed to open. Cinderhold could still supply Gantry for its first 50 repairs. Without heating there were no roasts to require spits. All four final blanks came home by day 102. The four lines still reviewed their windows and recorded no further demand through day 3,650.
- **11.** None of Wellmeet's four eligible counters had a safe approach. The barter service could not start and its dependent Intake service did not enroll. Tally's paid ration occupied the dedicated slot. The benchmark verified the physical unit against its receipt and owner at every sample from day 30 onward.

The [previous paired controls](../Benchmark/approaches.csv) showed that moving one hostile before founding allowed all six services to operate in each affected world. The current run matched every shared three-year observation, excluding elapsed time. No unsafe approach was overridden. An established route can recover when a temporary closure ends. A route that never enrolled has no standing contract to resume.

## Recovery after ten years

The [intervention journal](recovery.csv) begins with each continuous economy at day 3,650. The [same sweep](../../../../../Tools/TradeRouteStudy/TradeRenewalStudy.cs) runs through day 4,130 in the 27 fully connected worlds and day 3,890 in the five partial worlds. These additional days are excluded from the benchmark totals. Each trial disables future bookings on one existing service for 30 days. The harness reloads after ten days, reopens the line after 30, allows 20 days to resume, reloads again and measures the next 30. The next closure starts from that resulting state. No goods, credit or missed sales are restored.

All 177 operating combinations were interrupted once. The selected service stopped in every trial. For every previously operating service in the same world, the final 30 days added exactly 15 outward uses and 15 return uses. Roasting, iron recovery, feeding the pan crew and returning salt were checked separately where available. Previously inactive services stayed inactive. Each snapshot preserved its world's pre-test currency total.

The [effects by service](effects.csv) include only worlds where both the closed and measured services were active. These are counts of outward work in the given sequence of closures. The ordinary 30-day count is 15.

| Suspended for 30 days | Consequence elsewhere during suspension | First 20 days after reopening | Next 30 days |
|---|---|---|---|
| Quillhold oil | Other operating lines kept their normal schedule | 10 uses per line | 15 per line |
| Gantry spikes | Gantry used zero or one further delivery of fuel | 10 fuel uses | 15 |
| Gantry fuel | Two more spike uses | 9 spike uses | 15 |
| Sill rations or Wellmeet barter | Both other southern lines stopped | 10 uses each | 15 each |
| Intake salt | One additional ration forwarded and one meal consumed at Wellmeet | 9 uses on each upstream line | 15 each |

The pressure on suppliers is visible before recovery. For example, the kitchen cannot keep spending fuel without spits. Tally cannot keep buying rations after the outlet for salt closes. The affected suppliers returned to 15 uses during the next 30 days.

## Scope and replay

For fresh worlds where separate map work changed the numeric IDs of trade participants, see [comparing independently generated worlds](../Benchmark/README.md#comparing-independently-generated-worlds). Run `python3 -B Tools/TradeRouteStudy/compare_economy.py "$compact" --days 3650` to compare the four economic journals. The strict replay and native continuation checks below retain the original IDs.

The ordinary 50-round setup, opening watch grants and underground player stayed the same. The [runner](../../../../../Tools/TradeRouteStudy/network.py) uses a fresh .NET process per seed and the [400 Unity surface addresses](../../34/editor-addresses.csv). Both variants retain compact commercial history and use actual game clock advancement. Each run reaches tick 43,799,999. The [fixture](../../../../../Tools/TradeRouteStudy/TradeBenchmark.cs) records 136 checkpoints, including every anniversary.

1. Run with in-memory save and reload at opening, days 30 and 100, every anniversary through year nine, and day 3,640. That is 13 round trips per world.
2. Run continuously without a reload through day 3,650. Save a private test session on day 3,640 and keep advancing the original world. Apply the separate recovery sweep after the last benchmark measurement.
3. Load each exported session in Unity 6000.3.4f1 EditMode, measure the day-3,640 state, then advance the final ten days in Unity and measure again. The [native world totals](native/worlds.csv), [routes](native/routes.csv), [accounts](native/accounts.csv) and [stocks](native/stocks.csv) match the main journals on both dates. Unity covers this continuation. The full decade runs use the isolated runner.

The [recorded test cases](runs.xml) include one digest per seed and mode. This covers the four ordered journals except elapsed time. Matching continuous rows are retained once. The audit also checks every shared measurement against the [three-year archive](../Benchmark/README.md) and the comparable fields from [the earlier seed 64 study](../continuous.csv). Commercial receipts include both live orders and summarized history.

Run the archived checks from the repository root with Python 3.9 or later.

```sh
python3 -B Tools/TradeRouteStudy/verify_benchmark.py
python3 -B Tools/TradeRouteStudy/verify_decade.py
```

To reproduce, run both commands below and set `compact` and `continuous` to their respective private directories, printed first. Adjust the number of concurrent seed processes to fit the machine. The second command needs space for roughly 1.7 GB of disposable sessions.

```sh
python3 -B Tools/TradeRouteStudy/network.py --benchmark --days 3650 --jobs 8
python3 -B Tools/TradeRouteStudy/network.py --benchmark --history continuous --days 3650 \
  --jobs 8 --test-recovery --unity-continuation
python3 -B Tools/TradeRouteStudy/verify_decade.py --replay "$compact"
```

For native continuations use only the generated sessions in a private test project. The export build uses the game's assembly name for serialized component references. The session bytes go directly to the game loader. On macOS, the commands below use APFS clones. Ordinary recursive copies work on other volumes. The recorded comparison used successive batches on one project as sessions became available. This command runs the same selection in one batch after all worlds finish.

```sh
editor=/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity
p=$(mktemp -d "$TMPDIR/trade-decade-native-XXXXXX")
cp -cR Assets Packages ProjectSettings "$p/"
mkdir "$p/Library" "$p/native"
cp -cR Library/PackageCache "$p/Library/"
cp Tools/TradeRouteStudy/TradeBenchmark.cs Tools/TradeRouteStudy/TradeRenewalStudy.cs \
  "$p/Assets/Tests/EditMode/Gameplay/Economy/"
export STUDY_INPUT="$continuous" STUDY_OUTPUT="$p/native" STUDY_DAYS=3650
export STUDY_SEEDS=$(awk -F, 'NR>1 && !seen[$1]++ {print $1}' "$continuous/worlds.csv" | paste -sd, -)
"$editor" -batchmode -nographics -job-worker-count 2 -projectPath "$p" \
  -runTests -testPlatform EditMode \
  -testFilter CavesOfOoo.Tests.TradeFoundingTests.BenchmarkUnityContinue \
  -testResults "$p/native/batch.xml" -logFile "$p/continuation.log"
python3 -B Tools/TradeRouteStudy/verify_decade.py "$p/report" \
  --record "$compact" "$continuous" "$p/native"
```

These observations apply to the measured worlds and conditions. The test leaves the player underground and imposes no outside spending or resource loss during the ten years. Permanent damage, theft, loss of workers or interference by the player can change these outcomes.
