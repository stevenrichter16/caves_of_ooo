# Three years across 32 benchmark worlds

20 December 2026 · [Renewable trade](../README.md) · [Per-service results](summary.csv) · [Audit](../../../../../Tools/TradeRouteStudy/verify_benchmark.py)

**27 worlds sustained all six services. Five sustained three each.** Of 192 service and seed pairs, 182 made a delivery and 177 kept trading. Every one of those 177 recorded 547 outward uses and 547 homecomings by day 1,094. In each of the 33 complete 30-day intervals starting at day 100, each added 15 departures, acceptances, homecomings, outward uses, returns and return uses. The remaining 15 pairs trace to nine dangerous roads and their dependencies.

## Through the end of day 1,095

| Service | Delivered in | Sustained in | Outward uses | Homecomings | Return uses |
|---|---:|---:|---:|---:|---:|
| Sill → Quillhold | 28 | 28 | 15,344 | 15,344 | 15,344 |
| Cinderhold → Gantry | 32 | 28 | 15,544 | 15,544 | 15,516 |
| Sill → Gantry | 28 | 28 | 15,316 | 15,316 | 15,291 |
| Sill → Tally | 32 | 31 | 16,957 | 16,987 | 16,923 |
| Tally ↔ Wellmeet | 31 | 31 | 16,957 | 16,957 | 16,957 |
| Tally → Marrowstye Intake | 31 | 31 | 16,957 | 16,957 | 16,926 |
| **Total** | **182** | **177** | **97,075** | **97,105** | **96,957** |

These are service events. A lot can support more than one leg. For example, Tally uses an incoming ration for barter and Wellmeet feeds it to the pan crew. The [route ledger](routes.csv) counts actual use separately from acceptance. Return uses cover ink, blanks, lunches, suppers, the use of returned salt at Intake and use of preserved meals at Tally. Homecomings count outbound deliveries for which the porter came home. An empty walk to collect a return earns no second outward delivery.

The cutoff splits a two-day cycle. Active oil and spike customers at Quillhold and Gantry respectively had already used unit 548. All 31 active barter porters had set out again. Two Sill ration porters were still coming home in seeds 2026 and 19. Seed 17 had an accepted supper awaiting consumption. The same timing appears at day 365 and clears by day 370. We repeated those three seeds and control 64, reloaded at day 1,095, and [advanced one day](extra-routes.csv). Every service then had 548 uses and 548 homecomings. The [extra accounts](extra-accounts.csv) and [world totals](extra-worlds.csv) are kept separate.

## Diagnosing the five partial networks

**Seeds 6, 16, 20 and 1729.** Both oil roads share Sill's provisioner. A Soot Gremlin exposed the only usable approach. The ration line could contract with a different seller. Cinderhold could still reach Gantry, and the smith completed 50 real repairs by day 100. No fuel contract meant no roasting and no reason to order spits. The 50th recovered blank came back and was used by day 102, after the last outward order. At day 104 the target was zero, all 50 tickets were complete and the line reported `NoDemand`. It continued to check windows. The other three services kept working.

**Seed 11.** At Wellmeet all four eligible counter approaches were exposed. The exchange failed to open, so the dependent Intake service never enrolled. Tally paid seven drams and two for carriage on a single ration. With no outlet, that ration occupied the dedicated slot. The first post-opening sample at day 30 already showed `NoDemand`. The paid lot remained unused at the final sample. A separate custody test followed the same receipt, lot ID and single physical ration at Tally from day two to day 160. The three northern services kept working.

**Cause check.** The [paired tests](BenchmarkApproaches.xml) warmed the affected endpoint in both copies of each seed. They queried [ordinary walking rules](../../../../../Assets/Scripts/Gameplay/World/Travel/TravelGround.cs) with the appropriate load and every permitted edge crossing in that endpoint zone, even beyond the authored corridor. No fully clear path reached the affected counters in the required direction. The tests then compared a fresh founding with a single hostile repositioned in the same zone. The [measurements](approaches.csv) show a safe approach in every pair, including three of Wellmeet's four desks. Each changed world reached 80 uses on every service by day 160. The extra businesses bring their own opening assets, so conservation is checked against each world's own start. These are controlled new worlds. No hazard, budget or contract was changed in the 32 benchmark runs. The test makes no claim that a never-founded service will enroll later in an existing save.

**An extra refill.** In seeds 704860946, 12 and 19 the refill counter consistently exceeded freight uses by one. A [first-day test](BenchmarkLocalFuel.xml) traced the exact ordinary lamp oil already at Gantry and the 20-dram fee before a fuel porter departed. [Seed 64 had no such unit](local-fuel.csv). Counting jobs alone would overstate deliveries.

## Conservation and repeatability

- The [world ledger](worlds.csv) covers 45 checkpoints per seed. Physical creature wallets and committed escrow in cached zones ranged from 14,940 to 18,200 drams per world. The opening sum was 547,710. Every individual world kept its opening total at all samples and after every reload. No world added a cached zone after founding.
- [Individual accounts](accounts.csv) cover participating shops, local producers, customers, carriers and guards once per actor. At every sampled even day from 130 through 1,094, each actor matched their own day-130 wallet, spendable balance, escrow and carried weight. Across all samples, carrier wages reconciled to table revenue and unspent porter balances. Harvested fruit reconciled to servings plus pantry stock. The audit also checks paid prices, open and archived orders, workshop output, harvest inputs and customer discounts.
- Each seed ran twice, with five in-memory session round trips at opening and days 30, 100, 365 and 730, and continuously without reloads. All three journals matched at every sample apart from elapsed time. The seed 64 run also matched the prior [compact pilot](../compact.csv) on shared account, receipt and world fields. [Test cases and digests](runs.xml) retain the NUnit cases from 64 primary and comparison runs plus the four extensions. Each digest covers all three ordered journals for that seed excluding only `advanceMS`. The identical continuous rows are stored once.
- These runs use the game's C# simulation in isolated .NET processes with the [captured Unity surface inputs](../../34/editor-addresses.csv), 50 opening rounds, watches enabled and an absent player underground. They use compact receipt history throughout. The 84 opening watch bookings expire normally. [Native Unity coverage](../README.md#native-unity-verification) and the [ten-year continuous run on seed 64](../continuous.csv) are separate. The evidence covers these seeds and conditions.

## Reproduce

### Comparing independently generated worlds

The archived worlds included a separate change that added doors to landmarks. Creating extra objects shifts the numeric IDs assigned to later actors. The trade commit leaves that map work separate. The strict `--replay` check below expects the original IDs. Keep using it for identical builds and keep the original IDs for every save and reload check.

For a fresh world generated by the trade commit, use [the economic comparison](../../../../../Tools/TradeRouteStudy/compare_economy.py). It assigns each opening participant a position in numeric ID order once per seed. Every later account, seller, buyer and porter must still refer to the same position. It compares all remaining recorded fields in order except elapsed time. It cannot establish that the surrounding scenery is identical.

All 32 opening economies matched under this comparison. Restoring only the landmark door changes in a private control also restored the original opening IDs in 29 worlds. Three retained ID differences. Fresh 1,095-day runs of the trade commit on seeds 64, 11 and 1729 matched the archived economies at all 45 checkpoints. These cover a connected world, a blocked southern network and a blocked oil supply.

```sh
python3 -B Tools/TradeRouteStudy/network.py --benchmark --seeds 64,11,1729 --jobs 3
# Set compact to the private directory printed by the command above.
python3 -B Tools/TradeRouteStudy/compare_economy.py "$compact" --days 1095
```

### Reproducing the original archive

From the repository root, use Python 3.9 or later and the .NET runner prerequisites. The [runner](../../../../../Tools/TradeRouteStudy/network.py) uses the captured address table by default for the benchmark and its two diagnostic methods. It prints each private directory first. Job count limits concurrent worlds. These commands leave player saves alone.

```sh
python3 -B Tools/TradeRouteStudy/verify_benchmark.py
python3 -B Tools/TradeRouteStudy/network.py --benchmark --jobs 6
python3 -B Tools/TradeRouteStudy/network.py --benchmark --history continuous --jobs 6
python3 -B Tools/TradeRouteStudy/network.py --benchmark --seeds 2026,17,19,64 --days 1096 --jobs 2
python3 -B Tools/TradeRouteStudy/network.py --method BenchmarkApproaches
python3 -B Tools/TradeRouteStudy/network.py --method BenchmarkLocalFuel
```

Set `compact`, `continuous`, `extra`, `approaches` and `fuel` to the five printed directories in order. The [collector](../../../../../Tools/TradeRouteStudy/collect_benchmark.py) requires a new destination. It accepts one continuous directory or several disjoint subsets covering all 32 seeds. To compare just one new 1,095-day run or seed subset, use the first command below.

```sh
python3 -B Tools/TradeRouteStudy/verify_benchmark.py --replay "$compact"
python3 -B Tools/TradeRouteStudy/collect_benchmark.py "$compact/report" \
  "$compact" "$extra" "$approaches" "$fuel" "$continuous"
python3 -B Tools/TradeRouteStudy/verify_benchmark.py "$compact/report"
```
