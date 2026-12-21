# Renewable trade verification

**[Marrowstye’s salt shortage](Marrowstye/Salt/README.md).** A player or local merchant can deliver salt when Tally misses a shipment. Includes the Unity interaction menu, payout and resumption of work.

**[Marrowstye’s salting rack](Marrowstye/README.md).** Follow a paid lot of pale salt from Tally through the provisioner’s trip to the pen and the sale of one preserved portion.

**[Wellmeet’s salt pan and Unity screenshots](Wellmeet/README.md).** The keeper harvests each replacement measure in return for a meal from Tally. [Sill’s rabbit pen and drying rack](Sill/Curing/README.md) supply the outgoing dried meat. The earlier benchmarks below used a 50-measure opening stock for the salt worker.

**[Sill’s reedfrog pen and Unity screenshots](Sill/README.md).** New renewable worlds gather the first two oil gourds at the pen. The three-year and ten-year archives below predate this change.

20 December 2026 · [Design and account flows](../../../DesignLab/TRADE-ROUTE-RENEWAL.md) · [Original finite study](../README.md) · [Audit script](../../../../Tools/TradeRouteStudy/verify_renewal.py)

**[Ten-year benchmark across all 32 seeds](Decade/README.md).** No additional service stopped after year three. The [annual ledger](Decade/annual.csv) separates work completed each year from the opening drawdown. The [closure results](Decade/effects.csv) show which businesses slowed when a connected service stopped and how quickly work resumed.

**[Three-year benchmark across all 32 seeds](Benchmark/README.md).** All 177 services with a working supply and demand chain sustained 15 uses per 30 days after the opening kit. The [192 individual results](Benchmark/summary.csv) include every refusal and downstream stoppage. All 32 continuous runs matched their save and reload counterparts.

**The original pilot ran for 3,650 days on healthy seed 64.** All six services completed 1,825 two-day cycles each. Every measured 30-day window after day 100 included 15 new uses on each line, 15 ink uses, 15 salt returns and 15 more of each paid return use. The [continuous ledger](continuous.csv) records 126 checkpoints. The player was absent. The stock, work and downstream sales that fund the next trip were all active at the end.

## What was measured

Seed 64, ordinary 50-round endowment, opening watch grant enabled, player underground. The isolated C# runner advances the real game clock using the same 400 [Unity surface addresses](../34/editor-addresses.csv) as the original control. It exercises generated routes, inventory, bookings, signed handoffs and customer work. All time series are observations of the game. They do not drive it. Native Unity tests are recorded separately below.

The [reproduced compact control](baseline-compact.csv) and [full control](baseline-full.csv) reached 250 paid outward dispatches, 50 ink returns, 50 barter returns and 300 paid uses by day 100. They stopped at 253, 51, 51 and 302. [The test](baseline.xml) still asserts this plateau. Independent [three-round](trace3.csv) and [50-round](trace50.csv) traces record the first and persistent misses every two days. Only a generated split-lot ID varied in the rerun. Dates in `due` columns are absolute ticks. On the barter row the pan worker is the supplier and use means consumption at Wellmeet.

| Original line | First missed work after day 100 | Persistent condition by day 104 |
|---|---|---|
| Sill → Quillhold | No new oil or ink batches. Lamp session 51 lacks a ticket. Ink 51 still sells. | Paid oil unused. No demand for another outward load, so no ink pickup. |
| Cinderhold → Gantry | No blank, no new cases, target zero | No demand and appointment disabled |
| Sill → Gantry | No more oil production. Torches filled, target zero | No demand and appointment disabled |
| Sill → Tally | Last spare ration goes out. Curer has no more. | Two retained, no surplus |
| Tally ↔ Wellmeet | Last salt comes home. Pan crew have no replacement for the next meal. | Meal 51 unused and barter closed |
| Tally → Intake | Salt 51 has no funded preservation job or meat | No next salt. The last paid delivery stays unused. |

## Completed work

A day ends just before the next day's first dispatch. The table counts actual uses and completed returns. It excludes open orders. Every full 30-day interval from day 100 through 1,090 added 15 to each of the twelve use and return counters. The five remaining days include parts of three staggered circuits. The first 50 two-day cycles still complete by day 100.

| Service | Use on day 100 | Use on day 1,095 | What came back by day 1,095 |
|---|---:|---:|---|
| Sill → Quillhold | 50 | 548 lamp sessions | 548 ink purchases used for records |
| Cinderhold → Gantry | 50 | 548 paid tools | 547 blanks bought back |
| Sill → Gantry | 50 | 547 torch refills | 546 cooked portions eaten |
| Sill → Tally | 50 | 547 rations passed to barter | 546 preserved portions eaten at Sill |
| Tally ↔ Wellmeet | 50 | 547 meals consumed | 547 salt returns |
| Tally → Intake | 50 | 547 preservation batches | 546 preserved portions collected for onward carriage |

[The route ledger](compact-routes.csv) distinguishes dispatch, acceptance, homecoming, actual use, prices and wages. Day 1,095 includes Sill ration 548 at Tally. The next barter trip has departed and still owes its return. The last spike is with the cook. Two return shipments separate Intake preservation from the final meal. A tool purchase after the first 50 cases supplies a spit. It does not count as another repaired case.

By day 3,650 the 200 opening gourds and 7,100 harvested gourds had supplied 3,650 batches of oil across the two roads. The ink maker had two pulp and one resin left. The pans had furnished 1,775 more salt measures after their first 50. The kitchen had prepared 1,824 roasts and returned 1,824 iron blanks. One paid spike and a fuel measure await the next shift. The final southern buyer had eaten 1,823 returned portions. Two preserved portions were in the two-step supply chain. No accumulated backlog was required. The deadline for the next harvest is a real dependency, especially at the oil press with no spare gourds.

## Conservation and funding

Each checkpoint reconciles **17,360 drams**, including 4,150 in the 18 participating accounts. The account files give the holder's ID, spendable drams, wallet, committed escrow and carried pounds. Add wallet and escrow once. Spending permissions are excluded. At tick zero two drams are already in escrow at Sill and twenty at Quillhold. Opening balances below include them. For each of the 18 people, the purse, escrow balance and pack weight stay constant across the sampled even days from 130 onward. Comparing the same point in each two-day cycle avoids mistaking goods in transit for losses.

| Holder | Opening | Settled even day |
|---|---:|---:|
| Sill | 200 | 194 |
| Strainer | 0 | 18 |
| Quillhold | 100 | 100 |
| Ink maker | 0 | 0 |
| Cinderhold | 300 | 300 |
| Smith | 0 | 10 |
| Gantry | 500 | 502 |
| Equipment buyer and cook | 1,600 | 1,568 |
| Tally | 500 | 496 |
| Wellmeet | 150 | 150 |
| Intake | 100 | 88 |
| Provisioner | 700 | 700 |
| Curer | 0 | 10 |
| Pan worker | 0 | 0 |
| Nell, Bram, Minn | 0, 0, 0 | 4, 2, 2 |
| Warden | 0 | 6 |

At day 1,095, the carriers had earned 12,036 and paid 12,028 in total for table service. Their eight remaining drams are spendable along the roads. The Warden's six drams are for the three opening shifts. The first 136 repeat discounts reduce both sides of the Intake sale. No external fund is used. The [steady cash flows](../../../DesignLab/TRADE-ROUTE-RENEWAL.md#funding-at-steady-operation) explain who pays each participant.

[The fixture](../../../../Tools/TradeRouteStudy/TradeRenewalStudy.cs) balances opening stock plus cumulative harvest against actual use plus held inventory at settled checkpoints. Each starapple pantry reconciles harvests with sales and held servings. It separately checks both sides of the iron cycle. The smith still has 49 blanks and a hammer, weighing 163 pounds, at settled late checkpoints. Recovery requires the exact spike, even after a saved repair. The 50 cases keep their contents and working catches.

## Persistence and cost

| Day | Compact bytes | Full bytes | Compact live + archived | Full live |
|---:|---:|---:|---:|---:|
| 30 | 55,184,030 | 55,336,267 | 90 + 55 | 145 |
| 100 | 54,917,862 | 56,057,904 | 90 + 405 | 495 |
| 365 | 54,931,347 | 60,036,120 | 90 + 1,731 | 1,821 |
| 730 | 54,917,069 | 65,473,389 | 90 + 3,555 | 3,645 |
| 1,095 | 54,931,648 | 70,950,046 | 90 + 5,381 | 5,471 |

[Compact](compact.csv) and [full](full.csv) reload at day 0 with a pending order and again at 30, 100, 365 and 730. The [continuous run](continuous.csv) keeps compact history without reload. The checker compares economic observations across all 38 common checkpoints. It compares the individual route, yield and account rows too. Clock advance took 183.103 seconds in compact mode and 215.453 in full mode through year three. Median active 30-day intervals after day 100 took 4.945 and 5.604 seconds, respectively. Concurrent runs shared the machine. These are indicative standalone timings, excluding save and load. The old idle years are not an active performance comparison.

The continuous run advanced the full ten years in 538.015 seconds of measured clock time. Its day 3,650 save was 54,905,347 bytes with 90 live and 18,155 archived orders. All healthy runs held 27 cached zones. The initial 33 appointments become 35 including ongoing work and watch records. 30 or 31 are due for future work at the annual checkpoints. Save size is the uncompressed session stream. The full-history option removes receipt compaction for the experiment only.

| Run | NUnit | Cash | Shipments | Yields |
|---|---|---|---|---|
| Compact | [Test](compact.xml) | [Accounts](compact-accounts.csv) | [Routes](compact-routes.csv) | [Sources](compact-sources.csv) |
| Full | [Test](full.xml) | [Accounts](full-accounts.csv) | [Routes](full-routes.csv) | [Sources](full-sources.csv) |
| Continuous | [Test](continuous.xml) | [Accounts](continuous-accounts.csv) | [Routes](continuous-routes.csv) | [Sources](continuous-sources.csv) |

## Disruptions

- [The first sequential test](before-pickup.xml) and its [rows](before-pickup.csv) retain a real failure. By day 470 Intake had used 181 salt lots. It still had 181 at day 500. A blocked export and a paid unused input each prevented the other from clearing.
- The [repair](../../../DesignLab/TRADE-ROUTE-RENEWAL.md#r8--a-missed-connection) uses a funded collection with an empty outward walk. [The pickup tests](pickup.xml) save the order before pickup and exercise both continuation and cancellation. Canceling releases the exact serving and escrow. Completing it requires collection and a later arrival.
- [The rerun](RenewalRecovery.xml) uses three opening rounds and 15,198 drams throughout [500 consecutive days](recovery.csv). Each service closes for 30 days. A reload ten days into the closure preserves the hold. A second reload twenty days after reopening precedes another thirty active days. All fourteen work counters increased by 15 in each of those six final windows. Intake finished at 205. Missed trade stayed lost. The same actors kept their goods and balances between disruptions.
- [The game tests](../../../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Renewal.cs) also cover a wall, a 60-day network stop, a closed source, an unavailable or booked worker, a broken or missing press, missing hammer, a reserved blank or pry, full inventory, an unfunded purchase and a forced veto. The observer comparison supplies one of the two gourds, allows one more, reloads, leaves and advances 200 days without a second crop on the full shelf. The player fills the five-dram bid before the curer. A separate test buys an ordinary serving and follows the untouched committed lot through Continue to its final buyer.

## Seed surveys and limits

Both [unstaffed](absent.csv) and [staffed](watches.csv) runs use the original 32 seeds and identical 50-round budgets. See [unstaffed test](absent.xml) and [staffed test](watches.xml). Each records 635 deliveries and 633 homecomings across 182 of 192 combinations, with no cash discrepancy. Twenty-seven seeds support every service. Two ration carriers are still away at the cutoff. Staffing books 84 opening shifts against zero in the control. There is no automatic extension of a Warden grant.

| Seed | Hold |
|---|---|
| 6, 16, 20, 1729 | Danger prevents founding both oil services |
| 11 | Danger prevents the Wellmeet exchange, so the dependent Intake service cannot enroll |

The [60-day survey](range.csv) starts every seed with three rounds and watches enabled. The [test](RenewalRange.xml) counts downstream use, including compacted receipts, on days 6, 30 and 60. All 27 fully connected seeds reached 30 uses on every outward service, plus 30 ink uses and 30 barter returns. Every sampled world conserved its opening drams. Partial networks show consequences beyond the immediate danger. Without Gantry's fuel road the smith fulfills three repair jobs and stops when there is no funded spit work. Without the Wellmeet road Tally receives one ration and has no outlet for it. The other three services in each of these five worlds can still work.

The [1,095-day benchmark](Benchmark/README.md) confirmed both failure chains with ordinary opening stock. Both persisted through [day 3,650](Decade/summary.csv). A road that could never be founded has no standing contract to resume. A missing worker, stolen tool, permanently unsafe crossing, depleted purse or loss of the circulating metal can still stop a business. Sustained spending outside the circuit can change those balances. There is no substitute worker or external bailout in the renewal code. Renewable terms require a new game. Continue preserves existing finite saves, including exhausted and in-flight orders. See [the ownership rationale](../../../DesignLab/TRADE-ROUTE-RENEWAL.md#r6--integration-and-persistence).

## Compatibility with the previous build

[The cross-build test](legacy.txt) uses two independent .NET processes and the original assembly retained from the baseline. It writes actual version 9 session streams with three opening rounds. At tick 10 order `sill-quillhold.0` is in transit with lot 17058, worker 5244 at step 2. Tick 143,999 is after exhaustion. The updated loader matches both original reports at load and through day 30, including the 15,198-dram total. This tests real old-format data in the private runner. No production save was opened. [The finite test rerun](finite-rerun.xml) with the updated code also matches the original economics in [compact mode](finite-rerun.csv). Added fields increase the old configuration's session size by 243 bytes with the pending order and 230 at the later checkpoints.

With directories from the original pre-renewal and new private builds, run `python3 -B Tools/TradeRouteStudy/legacy_save.py "$finite" "$current"`. The [audit](../../../../Tools/TradeRouteStudy/TradeLegacyAudit.cs) rejects a writer with renewal code or a loader without it. Temporary sessions are removed after the comparison. Running the new code in finite mode alone cannot demonstrate this compatibility.

## Reproduce from the project root

Each command prints a private directory. The historical `--soak` still expects the finite plateau. The three renewal history modes use the ordinary configuration and the 500-day recovery method fixes three opening rounds. The census alone takes `--renewal` to select the new composition.

```sh
study_trade_network() {
  python3 -B Tools/TradeRouteStudy/network.py \
    --unity-addresses Docs/Verification/AutonomousTrade/34/editor-addresses.csv "$@"
}
study_trade_network --seeds 64 --soak
study_trade_network --method FiniteTrace
study_trade_network --renewal
study_trade_network --method RenewalEndurance --history compact --days 1095
study_trade_network --method RenewalEndurance --history full --days 1095
study_trade_network --method RenewalEndurance --history continuous --days 3650
study_trade_network --method RenewalRange
study_trade_network --method RenewalRecovery
study_trade_network --method AWaitingReturnCanHireAnEmptyOutwardWalk
python3 -B Tools/TradeRouteStudy/verify_renewal.py
```

For a replay, combine the survey and three history runs' CSVs in a fresh directory and pass it as the last argument to the checker. The checker audits the replay and the archived controls and test reports. The evidence here renames the three `RenewalEndurance.xml` files by history mode. The study can also run methods from a single private build by reusing the environment variables and NUnit command in [network.py](../../../../Tools/TradeRouteStudy/network.py).

## Native Unity verification

Unity 6000.3.4f1 ran against a private project copy. The [235-case selection](native.xml) covers commercial work and escrow, local recipes, barter, freight, retail and roadside regressions alongside renewable gameplay tests. The [subsequent pickup selection](native-pickup.xml) exercises the final collection change and repeats relevant freight cases. The second selection passed 28 cases. It shares 23 with the first for 240 distinct passes. This is a subset of the game's EditMode tests.

The [private Play Mode record](play64.txt) uses the [batch driver](../../../../Tools/TradeRouteStudy/TradeRenewalSmoke.cs) in the actual main scene. It selects New Game with a synthetic key probe at the boot menu, checks the isolated quicksave, advances the world, reopens the menu and selects Continue in the same Play session. It checks that the world was replaced, the tick and carrier cursor returned to their saved values and the same twelve shifts resumed. It then advances to the end of day two and verifies five paid uses, a salt return and the first recovered pry. The selection is automated. It does not test screen rendering or manual input.

Two initial test assumptions needed correction. [In batch mode](picker-assumption.txt) the starting build picker can be skipped. The smoke driver now handles either state. The [first observer run](observer-assumption.xml) found the porter can occupy the only selling position beside a busy counter. The observer test now uses a nearby free square and leaves that selling position occupied. Both paths use real occupancy rules.

To repeat on macOS, set `editor` to the Unity executable. The following commands create a temporary project and copy the driver there only. Use ordinary recursive copies if the volume does not support cloning. Run one Unity process at a time on this copy. Keep the generated logs in that directory.

```sh
editor=/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity
p=$(mktemp -d "$TMPDIR/trade-unity-XXXXXX")
cp -cR Assets Packages ProjectSettings "$p/"
mkdir "$p/Library"
cp -cR Library/PackageCache "$p/Library/"
cp Tools/TradeRouteStudy/TradeRenewalSmoke.cs "$p/Assets/Editor/"
run_trade_tests() {
  "$editor" -batchmode -nographics -projectPath "$p" -runTests -testPlatform EditMode \
    -testFilter "$2" -testResults "$p/$1.xml" -logFile "$p/$1.log"
}
run_trade_tests native 'HarvestRequiresAccessTimeLaborSpaceAndCommit;BilateralWorkSurvivesBothOpeningKits;EquipmentWorkAndActualReturnLoads;BothFoodMarketsTradeTheExactPreservedUnit;RenewableControls;OneLocalCropWithOrWithoutAnObserver;KitchenNeedsTheOriginalPryAndLeavesTheRepairedCaseIntact;UsefulTraderRestockTests;UsefulTraderRestockAdversarialTests;DrainBeforePickupAndFinishAnActiveLoadWithoutNewPurchases;RepeatWorkRequiresRecentPaidUseAndReserve;SupplyRequestPaysOnlyForOneRealServingAfterContinue;PaidPreservationUsesReturnedSaltAndReopensAllThreeLines;RetailCanSellAnotherServingWithoutTakingACommissionedLot;CommercialOrderTests;LocalSupplyTests;CommercialNeedTests;CommercialStockTests;WorkEscrowTests;BarterDealTests;FirstFreightCircuitTests;TraderStockTests;TraderStockDeterminismTests;TraderStockContentTests;RoadsideTests'
run_trade_tests native-pickup 'AWaitingReturnCanHireAnEmptyOutwardWalk;LateCarrierDeliversOnlyAlreadyCollectedGoodsAfterContinue;DeathBeforePickupReleasesUncollectedCargoAfterSchedulerWithdrawal;FirstFreightCircuitTests;BothFoodMarketsTradeTheExactPreservedUnit;DrainBeforePickupAndFinishAnActiveLoadWithoutNewPurchases'
"$editor" -batchmode -nographics -projectPath "$p" \
  -executeMethod CavesOfOoo.Editor.TradeRenewalSmoke.Run -logFile "$p/smoke.log"
```
