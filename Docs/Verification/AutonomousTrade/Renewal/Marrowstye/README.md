# Marrowstye’s provisioner

**If the salt does not arrive**, see [the scribe’s one-measure offer](Salt/README.md). The original route and pen observations below cover regular deliveries from Tally.

Start a new renewable world with seed 64. In the supply wing of Marrowstye, look for the **Intake provisioner** beside the scribe. The keeper starts with an empty pack and the original 700 drams. In the old 50-round setup, the pack already held 50 portions of raw meat.

The first day is quiet. The keeper waits for Tally’s delivery of pale salt. Late on the second day, keep the doorway, gate and path clear. The keeper walks out to a grass pen, takes one mature rabbit and carries the raw meat back to the salting rack. The other two rabbits are the breeding pair. A kit can appear at the next daily check and needs one day to mature. Missing grass on the nursery tile, missing breeders or a blocked gate interrupts new supply.

The worker must be at the rack beside the merchant. The counter uses the actual salt purchased from Tally. The worker provides the meat, pays the preservation charge and sells one finished portion to the shop. Existing repeat-customer savings apply. The carrier takes that particular parcel on the return route through Tally. A lost shipment cannot be replaced by an unrelated measure on the retail shelf. A closed rack leaves the portion with the worker.

The private rack has no player salting recipe or timed drying step. Sill’s air-drying rack is a separate business.

## Watch one shift

These are Unity Play Mode captures from a private seed-64 world. Open any image for the full game view. The provisioner wears teal. The player is yellow.

| A mature rabbit between the pair | The keeper takes one portion | Back at the salting rack |
| --- | --- | --- |
| [![Keeper at the open gate](gate-detail.png)](gate.png) | [![Two breeders remain](harvest-detail.png)](harvest.png) | [![Salting the meat](salting-detail.png)](salting.png) |

The [next day's kit](kit.png) is smaller than an adult. The closed gate obscures part of the pen from this angle.

| Tick | What changed |
| --- | --- |
| 22,390 | The keeper was at the rack at (54,4). Paid salt lot 56011 was at the counter. The pack held no meat. |
| 22,650–22,670 | The keeper reached the approach, opened the gate and stood on (52,18). The rabbit was still present. |
| 22,680 | The keeper removed one rabbit and received meat 60725. |
| 22,950 | The keeper had closed the gate and returned to the rack with that same portion. |
| 23,998–24,008 | A turn crossed the daily appointment. The meat and salt were spent and the counter recorded the first paid sale against 56011. |

The [20-day trace](play-mode.log) recorded ten deliveries, ten culls and ten sales. The harness positioned the player, advanced the world clock between shifts and stepped ordinary turns through the walk and at the counter. The worker, carrier, goods and wallets followed normal game rules. This run used the Flat 16×24 view in an isolated Unity 6000.3.4f1 project with a private save root and product identity.

## Interruptions and recovery

The [closure study](intake-closure.csv) shut the pen in 17 worlds and stopped salt deliveries in 14 others for six days. Nobody took a rabbit. The 17 waiting measures of salt persisted through save and load. After reopening, all 31 businesses made six portions apiece in twelve days, with a total money change of zero. The one world without the contract stayed idle. A separate [Wellmeet closure](wellmeet-closure.csv) checked the upstream effects.

In a [30-day Play Mode test](player-blockage.log), the player stood on road tile (59,8) when shipment eight was due. The actual movement check rejected both legs. At tick 185,000 the carrier waited, with seven sales and seven culls. Once the player moved off the route, shipment eight left at 209,000. Fourteen sales completed by day 30. The lost departure did not create a backlog of extra harvests.

An [earlier visit](initial-visit.log) encountered two passage refusals in fourteen days. The first cleared on its own. The second was still present when that trace stopped. That run did not log the blocking occupant. Repeating the visit from the same spot produced all seven expected sales before the deliberate blockage on day 16.

A [separate trace without deliberate obstruction](civilian-traffic.log) reproduced the same kind of delay. At tick 137,000 a village child occupied (59,8). At 161,000 the same child stood at (59,9). Both route directions failed their walking checks. No sixth rabbit was taken until the way cleared. Deliveries resumed at 185,000, 209,000 and 233,000, each followed by one sale. The harness stepped only a few ordinary turns between clock advances. Those samples demonstrate the effect of an occupied road, not how long a resident will normally linger there.

## What the layout tests caught

The first placement attempt looked for a naturally grassy site. In seed 64 there were no such sites. The dry ground had 118 valid plot orientations. A founding option now lays turf on only the six interior cells of a clear pen. The change is part of placing the enclosure, so a refused placement restores the original ground. The nursery never replaces turf during play.

Seed 18 exposed a second problem. The provisioner was placed at (55,4), hemmed in by the wall, an object and two occupied tiles. The same map contained 86 valid plot orientations without a reachability check and zero accessible from that stance. Salt arrived at tick 19,779 and sat unused. This also blocked upstream sales in Wellmeet’s recovery test.

The counter now checks each candidate standing place against the actual plot search before hiring the keeper. Failed candidates roll back. No occupant is moved and no passage is waived. See the [before and after checkpoints](seed-18.csv). Seed 11 differs. Danger prevented the Tally–Wellmeet road at founding, so there was no Intake contract to staff.

## Three years across 32 worlds

Every staffed provisioner made 547 portions by day 1,095. The [1,440 observations](three-years-intake.csv) account for **16,957 mature rabbits, 16,957 consumed salt deliveries and 16,957 paid portions**. Each worker finished with an empty pack. Each operating pen still had its original pair and a young rabbit. A batch sold to the local merchant can still be awaiting pickup. For instance, seed 18 had 547 sales and 546 accepted returns at the cutoff.

The [32-world comparison](three-years.csv) includes the local Gantry and Quillhold prototypes. The player stayed underground. The runner saved and reloaded on days 0, 30, 100, 365 and 730. The verifier checks the six service histories, account balances, escrow and stock against the archived study, allowing for the documented changes in opening inventory and timing of work. Total money changed by zero in every world. The same 177 of 192 services sustained their expected cadence. All 31 worlds with the southern supply chain completed 547 Intake sales each. No route was forced open to achieve that result.

Comparing the first full run with the corrected build, all [42,255 journal rows outside seed 18](comparison.csv) matched, excluding elapsed machine time. In seed 18 the first run accepted one measure of salt and made no sale. With reachable placement, the keeper made 15 sales by day 30 and 547 by day 1,095. The independent Wellmeet closure then also recovered in that seed.

## Save compatibility

A private seed-64 save written by the preceding Quillhold build at day 130 continued through day 140 on the new build. The existing provisioner kept the original source. No rack, pen, opening stock or money was added during load. All [60 rows across eight journals](continue.csv) matched the prior build, excluding machine time. Separate tests saved while waiting at the gate and on the way home with the same piece of meat.

The [test ledger](tests.csv) includes the 71-case worksite suite, the closure study and legacy continuation. It also records repeated coverage in the focused gameplay and Unity runs. The nine final Unity cases include seed 18, a missing delivery with otherwise identical retail salt on the shelf, a rack lost during settlement, the gate and return saves, and the visibility of the fixture in Look.

## Reproduction

Use an isolated project. The study uses the archived Unity surface addresses. The native checks use a graphics device. Set `long` to the directory printed by the benchmark.

```sh
python3 -B Tools/TradeRouteStudy/network.py --worksite-tests
python3 -B Tools/TradeRouteStudy/network.py --method IntakeShortage --release \
  --unity-addresses Docs/Verification/AutonomousTrade/34/editor-addresses.csv
python3 -B Tools/TradeRouteStudy/network.py --benchmark --days 1095 --jobs 4
python3 -B Tools/TradeRouteStudy/verify_sill.py "$long" --curing --wellmeet --intake --summary "$long/summary.csv"
```

Use the `IntakePen` filter for [focused Unity Edit Mode tests](../../../../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Intake.cs). See the [production checklist](../../../../DesignLab/TRADE-ROUTE-RENEWAL.md#moving-a-business-into-the-playable-town), [founding rules](../../../../../Assets/Scripts/Gameplay/Economy/TradeFounding.Renewal.cs) and [preservation transaction](../../../../../Assets/Scripts/Gameplay/Economy/PreservationPart.cs).
