# Who would pass the box?

**The design question.** Can a player notice actual traffic, decide where to help or trade and find out later what came of the decision? There should also be people with their own reasons for going somewhere even if the player never builds a box.

[C's shelter](Histories.md#peat-edge) was a place worth coming back to. Neither it nor C’s second site was on a published freight circuit in the saved world. A visible strip of road, a set of old tracks, regular traffic, someone with an injury and an actual meal taken are different pieces of evidence. See the [save check](Checks.md#who-used-the-hut). A merchant encountered in the wild need not be on a delivery.

## How the four explorers got around

From [six closed recordings](Records.md), before changing personal travel. These are counts of transitions during inputs. Underground trips, ordinary walking within an area, menu actions, loading and session boundaries aren't crossings. The player can go up to the world map and come back down in the same area.

| Life and sessions | Map steps | Step ended an input request | Descents | Direct changes between surface areas |
| --- | ---: | ---: | ---: | ---: |
| A 1–3 | 338 | 44 | 95 | 10 |
| B | 112 | 15 | 28 | 0 |
| C | 168 | 18 | 55 | 4 |
| D | 66 | 12 | 30 | 9 |
| Total | 684 | 89 | 208 | 23 |

Count adjacent receipts within a session when the second has keys. A surface area has a zone ID of the form `Overworld.x.y.0`. Count a change of position within `WorldMap`, a change from that map to surface or a change between distinct surface zones. For each map step compare the resulting frame to the returned frame of an issued keys request. Eighty-nine is an opportunity to inspect a new picture. It does not measure attention. Very few of the intermediate map cells were the last view of a burst. The map does not give the player a series of close views of each place they pass over.

The two most common landing squares across all 208 descents were (40,12) with 91 and (39,11) with 88. The [landing rules](../../../Assets/Scripts/Gameplay/World/Map/WorldMapTraversal.cs) can restore the previous position or find an open neighbor. Those numbers say nothing about how often a person would use fast travel. They suggest checking opportunities near the middle of the area as well as on each route. Simply counting workers on a roster would miss both concerns.

## A controlled comparison

Use the ordinary opening network in a fresh world. Keep renewal, the watch and the opening allowance of 50 rounds. The player stays in a separate underground zone. Let the real clock and offscreen travelers run. No player trade, pursuit, box, forced injury, teleporting NPC or disposition changes in the count.

* Fix six world seeds in advance, 6, 9, 17, 18, 64 and 938721. Record the actual outward and home routes. Check their coordinates match before comparing. No assumption that two independent plays share all later random events.
* Record the scheduled workers and their actual positions every 100 ticks starting at 50 and ending at 71,950. This gives 720 snapshots over six game days. Check each roster, six daily balances and the last freight report. A visit that fits entirely between samples can be missed.
* Exclude every area at either end of any published road. Count a place and time once even if there are two people in it. Separate presence from a change of position by the same walker since the previous snapshot. Missing previous samples don't count as moves. Check changes by person as well.
* Use two fixed ground locations for a nearby opportunity. For each area use the middle step of the first continuous segment there, taking outward trips first and then returns in road ID order. Also check (40,12). Count positions within six squares in each axis of the chosen spot, including diagonals. This is a measure of proximity. No sight, recognition, useful offer or completed interaction follows from that threshold.
* Inspect places that stay empty, delays and deliveries. Sampling the last action every 100 ticks can't count every blocked step. A watch, a paid carrier, a seller and a visitor can yield different opportunities for someone walking there.

## People with their own plans

Six new residents can start trips from the far ends of the published routes in a new game. When a road cannot open, the resident tied to it isn't generated. Continue restores the same people, wallets, inventories and walks. A campaign already in progress retains the roster it had. There is no new commuter system.

| Who | What to watch for |
| --- | --- |
| Dessa, apprentice binder | Rain is getting at the books. She sets out from Quillhold to buy a timber wall panel in Sill. This is her reason for going. She does not build a wall. |
| Tovan, woodcutter | He says his axe is past sharpening. He leaves Gantry for a cinderhook axe head at Cinderhold’s weaponsmith. |
| Pella and Ornett | Pack porters bringing food and light from Tally or repair supplies from Gantry. A player can meet them along the road and trade from the same small packs they take home. A market stop gives time for an encounter. No sale to the crowd is invented. |
| Mavis and Tebb | A reed cutter from Marrowstye and a well hand from Wellmeet each have a friend in Tally. They stay for a while if they actually reach the person. |

The calendar allows a trip every other day. A valid place to start and a safe approach matter. The shoppers check at home before setting out. Reaching the other town is no guarantee of stock, enough money or an open counter. They have no reservation. A player who gets to the counter first can buy the item. A player who already has one can sell it to a shopper on the road. The traveler keeps going and doesn't buy a second one. The errand ends once they have their item. A lost opportunity is still possible.

In all six original openings the only available counter lots for those goods were eleven panels at Sill’s provisioner and one head at Cinderhold’s weaponsmith. That comparison covers the available counters in the loaded areas on opening. A town can change. The same object may be found away from a counter.

### Three checks on the consequences

* **The last axe head.** In world 64 the smith spent ten drams in the course of unrelated work before Tovan arrived. Counting from departure would understate the payment. Across the transaction itself the smith went from 300 to 342. The same head traveled home in Tovan's pack and survived a reload. A separate head was still recoverable by reaching into the workshop’s oil tray, with the expected oil exposure. A check with no liquid definitions loaded initially missed that action. Loading the game's liquid definitions made it available. In a separate game where the player bought the head first, Tovan didn't learn about that sale until reaching the shop. No money moved at the attempted purchase. Also checked a short purse and a refusal at the counter.
* **Help on the road.** Put one serving of dried meat and a one-dram meal offer in an installed box by Dessa's actual walk, then save and load. A healthy binder passed by. With an injury introduced in the test she ate, regained health and paid one dram. The offer and serving were gone and the box had her name on a receipt. In both checks she also bought the panel and came home. This establishes neither the natural rate of injury nor a promise of a customer at another location.
* **A real delay.** In world 18 the meat curer waited next to Ornett at (43,8) on three market days. In a closer look the curer was back at (46,6) before the drying shift on both schedules. Each produced three gathered portions, three drying batches and three sales. The sales occurred at ticks 11,999, 35,999 and 59,999 with and without visits. A wait with room to go round can be an ordinary part of town life.

### The doorway in Sill

The first attempt planned a visit while the porter stood at the only open counter position. There was nowhere to plan a stop. Delaying departure until tick 15,000 let the binder buy a panel. World 64 looked fine over two days. In the six-day comparison two worlds lost subsequent deliveries. Three scheduled people standing still could easily pass a check that just counted bodies.

* In world 9 at 18,400, Dessa had paid at (45,6). The oil strainer coming back from the reedfrog pen was at (44,6) trying to get to (45,5). Each needed the other's square. By 22,000 the porter had joined the queue at (43,6).
* In world 18, Dessa reached (42,6) as the strainer came the other way through the entrance at (43,6). No sale yet. The returning carrier eventually waited at (41,6).
* In both worlds the original schedule without visitors completed three runs per line. With the first draft, only Cinderhold–Gantry did so. The three services from Sill remained occupied and the downstream trades lost demand or surplus. The daily money checks still balanced.

The binder now budgets for the length of the road so she aims to arrive after the strainer’s regular trip and before the carrier returns. A separate delayed departure in world 64 reached the counter after the carrier. Before the additional check she was still in the doorway at tick 23,999. A shopper who has waited for another NPC and failed to find a detour can now turn back near the counter if already on the return path with a clear next step. This does not give credit for a sale or forgive a freight obligation. It is a limited response to a particular obstruction. A destroyed bridge or a blocked return can still strand someone.

Turning around solved only the doorway issue. I originally expected a delayed shopper to be home at 23,999. She was still walking, at step 637 of a 649-position itinerary. The next shipment at 24,000 failed the passage check. The [carrier](../../../Assets/Scripts/Gameplay/Economy/FreightCircuit.cs) checks the path at booking, including the portion near Quillhold. Running late on a recurring schedule put the binder on the same square at 48,000 and 72,000 too. It could starve a service even though everyone got home.

The two new tests retain both departures. At 16,950 the binder finds the approach occupied and turns back without a purchase. She is on the way home across a reload. The shipment leaves on time. At 17,500 the planned round trip itself runs into the next departure. The appointment now waits. The next three departures all go ahead. The estimate uses the published time, the length of the actual walk and the expected visit. It doesn't reserve a place, deny the player access, anticipate an injury or promise that nothing else will get in the way.

## Measuring the change

Each pair is original traffic / traffic with personal trips. The denominators use only places on the routes that are not terminal towns. When two people pass the same place in one snapshot the location counts once. The counts below use a change in position over the preceding 100 ticks.

| Seed | Places × times | Moving in area | Near road sample | Near (40,12) | Different walkers |
| --- | ---: | ---: | ---: | ---: | ---: |
| 6 | 8,640 | 267 / 516 | 87 / 168 | 15 / 30 | 3 / 7 |
| 9 | 14,400 | 554 / 978 | 144 / 261 | 21 / 31 | 3 / 9 |
| 17 | 13,680 | 646 / 1,141 | 160 / 290 | 79 / 132 | 3 / 9 |
| 18 | 13,680 | 545 / 965 | 142 / 254 | 26 / 49 | 3 / 9 |
| 64 | 12,960 | 605 / 1,051 | 115 / 222 | 58 / 107 | 3 / 9 |
| 938721 | 12,960 | 558 / 974 | 146 / 269 | 51 / 92 | 3 / 9 |
| **Total** | **76,320** | **3,175 / 5,625** | **794 / 1,464** | **250 / 441** | **18 / 52** |

**Implication for traveling.** Along the sampled roads, proximity changed from 1.04% to 1.92% of the sampled places and times. Near the common center it rose from 0.33% to 0.58%. This is still sparse. A player can easily travel several areas without seeing anyone, even when there is traffic elsewhere. In two worlds the stretch through (9,11) never showed a change of position in the sample. In world 6 two roads couldn't open because of danger, so only four of the six new people could make a trip.

There were 3,175 individual observations of moving freight porters in each condition. With visits, there were also 978 observations of moving pack porters and 1,495 of other travelers. These include people sharing a place at a time. The number of snapshots with anyone moving anywhere between towns rose from 2,843 to 3,442 out of 4,320. The 34 published routes, every sampled freight position and all 36 end-of-day reports matched. All 102 departures were recorded as accepted deliveries or completed exchanges. Some goods awaited use. Balances were unchanged against each run’s own opening, which includes the new people's purses in the second condition.

The real incentive to stop is whom you might meet and what happens if you do. Proximity gives a player a chance to encounter someone. A player taking unobserved shortcuts, arriving on a different square, traveling in the dark or simply having more pressing concerns might see no benefit.

### Reproduce the count

Use [the probe](../../../Tools/Discovery/TrafficStudy.cs.txt) in a disposable EditMode test copy at the revision under study. Append it after a newline in `TradeFoundingTests.Network.cs`. Run `CavesOfOoo.Tests.TradeFoundingTests.SampleTraffic` once with the supplied call to `Open` and once adding `, visitors: true` after `renewable: true` in just that call. Preserve the separate result XML files. The ordinary game enables these visits at new game startup. The test switch leaves older controlled scenarios intact.

From the repository root, with `OFF` and `ON` pointing to the two XML files, run

```sh
python3 -B Tools/Discovery/test_sample_traffic.py
python3 -B Tools/Discovery/sample_traffic.py "$OFF" "$ON"
```

The [counter](../../../Tools/Discovery/sample_traffic.py) requires complete rosters, the six seeds, both legs of each road, matched routes, all 720 sampling times and six daily reports. It prints a row per world and run. Read `changed_days` and `changed_freight_times` alongside `moving`, `near_moving` and `center_moving`. The synthetic tests cover omissions, duplicate rows, shared positions, changed reports and mismatched paths. The probe is instrumentation for an ordinary clock with no autonomous play. The counts measure the simulated world’s schedule. They cannot measure how often an explorer would see or understand it.

### Hearing someone on the way

A step on the map can now put a short line in the log, such as *Footsteps below [40,11]. Press > to descend.* The pair of numbers follows the map’s Focus readout. Someone who has taken several steps can tell where the sound came from. It doesn't stop movement or tell you a person’s name, trade, destination or intention.

The [map action](../../../Assets/Scripts/Gameplay/World/Map/WorldMapTravelCostPart.cs) checks a real scheduled roadside walk after travel time elapses. The walker must be alive, on the ground in the same area and within ten squares of where you could come down. The last step must have changed position and made noise within ten ticks. A hush strip makes a silent step. A separate loaded area or a second person elsewhere on the same road doesn't count. The check uses the same [landing logic](../../../Assets/Scripts/Gameplay/World/Map/WorldMapTraversal.cs) as descent, which can restore your previous position. It doesn't create distant areas or advance the clock.

This is an invitation to investigate. A person could move on before you descend. The sound can come from beyond the edge of sight and makes no promise of safety. Its range is a design choice. The measured opportunities above came from snapshots of moving people and two test positions, not a tally of messages in player games.

### How often would the old paths cross the new traffic?

I compared the 684 map positions and 208 descents above with the six schedules. For a map step I used the nominal landing, the previous position when returning to that area or (40,12) otherwise. For a descent I used the actual landing of the older player. No road, clock time or route was fed back to the explorers.

For each position, compare all 720 snapshots in each of six worlds. Count a match once even with multiple walkers. The walker must be a freight porter or personal traveler in the same area, with a most recent step of Moved or Arrived, within the stated square distance. In the two inputs all 4,727 and 8,167 such steps respectively were unsuspended and within ten ticks of the snapshot. This is a **position comparison**. It allows no inference about quiet footing, visibility, the exact landing in the new world or the choice to stop. It uses the earlier mix of places but gives equal weight to all the sampled times. There is no synchronization or claim that the schedules are independent.

| Earlier positions | Distance | Matched pairs with freight only | With visits too | Mean close passes over all four paths, off / on |
| --- | ---: | ---: | ---: | ---: |
| 684 map steps | 6 | 4,397 | 7,296 | 1.02 / 1.69 |
| Same steps | 10 | 10,190 | 15,968 | 2.36 / 3.70 |
| Map steps between terminals only | 6 | 1,728 | 2,867 | 0.40 / 0.66 |
| Same subset | 10 | 4,506 | 7,084 | 1.04 / 1.64 |
| 208 descents | 6 | 3,432 | 5,118 | 0.79 / 1.18 |
| Same descents | 10 | 6,166 | 9,695 | 1.43 / 2.24 |

The denominators were 2,954,880 pairs for map steps, 489,600 on those between-terminal roads and 898,560 for descents. Dividing the matches by 4,320 gives the mean count across all the players' positions. Descents can revisit the same positions as map steps. Do not add the two estimates. The between-terminal subset uses the same markers as the roadside study. This excludes town endpoints, even those another road crosses.

With visits at ten squares the individual estimates are 1.88 (A), 0.50 (B), 0.83 (C) and 0.49 (D). The difference between how busy a road can get and how rarely even long excursions intersect that traffic is a reason to let someone notice the crossing while on the map. A six-square threshold was used in [the first hearing check](Checks.md#footsteps-on-the-map). Ten is also the ordinary pale stalker's hearing distance. The player’s sound cue can be tested at that boundary separately from changing how many people take trips.

To reproduce with the authorized recordings, first audit the [closed sessions](Records.md) individually. Set the variables to the corresponding private folders and the two XML files as above. The [position counter](../../../Tools/Discovery/match_crossings.py) prints only totals. The tests of both counters share a script.

```sh
python3 -B Tools/Discovery/test_sample_traffic.py
python3 -B Tools/Discovery/match_crossings.py "$OFF" "$ON" \
  --life "$A1" "$A2" "$A3" --life "$B1" --life "$C1" --life "$D1"
```

## One town to the next

I tried an ordinary save on [7d1f4acec](https://github.com/stevenrichter16/caves_of_ooo/commit/7d1f4acec778ee9db3d45e2fb1757d4ecbf85720), seed 548472766. This is an **informed investigator**. I chose crossings and times using the schedule and saved locations, followed people, waited, spoke to them and intervened. Frame numbers below belong to this run only. A player who went straight to their next destination would have missed much of it.

* **At home.** A first sound over Sill led to a descent, without identifying the source (5–6). The step north that worked in the test world was quiet here (43). In Tally I saw Pella’s name in Last Thoughts. I needed a saved location to pick the porter out of the road. Her first outing had not started. I bought one of her two servings of dried meat for 16 drams. She had 20 afterwards (175, 248–265). I paid seven for a wall panel from the shop in Sill (286–293).
* **On the path.** Mavis meant to see a friend at the counter in Tally (333). There were boot prints (377–378). I heard footsteps from the world map, went down and found her (388–397). The same trick worked between towns (467–473). I killed a snake nearby. Mavis looked shaken, stepped off the road, spoke to me and went on (487–538). After entering Tally at 632, I waited near the counter. Mavis came in, stood next to Darret Rosset and said they were catching up (713–735). He gave me his ordinary shop greeting (742). As she left, her story changed to heading home to Marrowstye (775). Tebb, the well hand from Wellmeet, arrived at the same counter and said exactly what she had said (865–870).
* **An errand saved.** In Quillhold, Dessa, an apprentice binder, wanted a timber wall panel because rain was getting at her books. She took the panel for **one** dram, then said I’d saved her a long walk. The trade option went away (591–600). For this character the detour cost six drams plus the journey. Buying locally to sell to a traveler is no guarantee of a profit.
* **A moving seller.** I heard a step at (38,11) and found Ornett, a pack porter (943–951). A snake was two squares north. Ornett was one south. I used two spells on the snake. I then kept calling up actions on empty grass as I tried to catch him (956–965). He was two squares ahead (969). On the map again, I heard another step at (39,12), went down and walked south. Ornett was one square southwest (1067–1073). He told me his route from Gantry to Sill. I bought knotflax cord for seven, leaving him 11 drams, leather binding and a sprig of mendleaf (1079–1082). He offered the binding next (1089). When I found him at the Sill market his greeting had changed. The cord was still in my pack and he still had those two goods and 11 drams (1198–1199).

### The last axe head in play

I got poisoned crossing a field north of Gantry. Two portions of dried meat got me back from 26 to 41 HP. A woodcutter called Tovan came by. He said his axe was past sharpening, he’d failed to find a cinderhook axe head at home and he’d try Cinderhold. He asked if I had one. I didn’t. There was no Trade option (1391–1397).

I traveled ahead. Ostrel Wethand had a single axe head listed and 310 drams (1430, 1478). I stood off the approach and watched Tovan come in. At 1503 I could speak to him in the doorway. Even at the counter he was still saying he’d try Cinderhold (1516). One wait later he told me he’d paid 42 drams and was going home (1528). The smith had 352 drams and the head had disappeared (1538). Asked about the road, Tovan said it had been blocked when he saw it (1548). In Gantry he remembered the purchase and no longer said he was on his way home (1712).

Why did the same smith quote **95** to me? [Commerce value](https://github.com/stevenrichter16/caves_of_ooo/blob/7d1f4acec778ee9db3d45e2fb1757d4ecbf85720/Assets/Resources/Content/Blueprints/Objects.json#L5531-L5539) was 42. [Local exchanges](https://github.com/stevenrichter16/caves_of_ooo/blob/7d1f4acec778ee9db3d45e2fb1757d4ecbf85720/Assets/Scripts/Gameplay/Economy/CommercialExchange.cs#L29-L34) used that value at the regional rate. My [player quote](https://github.com/stevenrichter16/caves_of_ooo/blob/7d1f4acec778ee9db3d45e2fb1757d4ecbf85720/Assets/Scripts/Gameplay/Economy/TradeSystem.cs#L76-L130) also took account of 42% trade performance and a favorable rate. Forty-two divided by 0.42, times 0.95, is 95. The prices have different rules. The stronger issue was that simply walking into a town could replenish a customer’s purse.

The trip shows how buying the item first, selling a spare on the road or following an ordinary shopper might matter. I didn’t buy it first here. I didn’t see him fit it to an axe, or see Dessa mend a wall. These are reasons for a journey and real purchases. They leave room for more consequences at home.

### What the saved people establish

I loaded 23 checkpoints from the investigator’s own run with the game’s save reader. At tick 11,650 the smith had the sole axe head, 310 drams and Tovan had 52. At 11,660 that **same item**, matched by saved identity and verified inventory ownership, was in Tovan’s pack. Payment was recorded at 11,659. It was still his at his home position at 12,660 and in the last check at 15,600. The smith had spent ten drams by the time Tovan was home. Comparing only the opening and closing totals would misstate the price.

* Mavis and Tebb met the real host at ticks 5,100 and 6,279. I checked the adjacent visitors at 5,120 and 6,280. By 9,240 both were home. Ornett made the market at 9,179. At 15,600 all three and Tovan had each completed one round trip. Pella and Dessa had made none.
* Dessa’s line suggested I’d saved her a walk. I loaded the 15,550 save twice, removing her panel in **one disposable copy only**. The road planner found no route in either copy at 15,559. At 15,560 she stayed home in both. The next appointment was 39,560. With the approaches as they were, I could establish that she had what she needed. I couldn't attribute the missed trip to the sale.
* Tovan’s ten drams became 100 between the last step before entering Gantry and the next save, with a trader restock stamp of 12,660. The same thing happened to Mavis (4 to 100) and Dessa (8 to 100 before paying me). Ornett kept his 11 drams across a second entry to Sill. The market porters already had an exemption for paid work.

[Verification and remaining limits](Checks.md#the-walk-between-towns).

### Why the shop door stayed blocked

In the 15,550 checkpoint I removed the bought panel in a disposable copy. At 15,559 Nell, the road porter, occupied (45,6). The other seven positions around the shopkeeper contained walls, an oil press with the strainer or a rack with the meat curer. Moving only Nell out of the way in the copy and then putting her back produced **no route, 647 steps, no route**. The same test at 39,559 had the same result. In a fresh world on the same seed without my journey, Nell was on the way to Gantry at that time on the first cycle, the room was clear and Dessa got a panel.

Why had Nell stayed there? The saved schedule showed a missed Tally shipment at 7,600 and a missed Gantry shipment at 14,500, both for passage. The same person carries all three routes from Sill. The cells checked below come from advancing earlier checkpoints in memory. The player’s original steps between those checkpoints do not run in these copies.

* From 6,280, the way to Tally still worked at 7,599. On the return a viper at (40,15) was in sight from **one** of 188 positions in the plan, (32,23) in Overworld.10.9.0. The carrier could physically step there. The work required a walk with no exposure. Turning south one step earlier gave a route of the same length with no exposure.
* From 12,670 the Gantry trip had a much harder problem. Nerrel Reedfall stood at (42,2) on the street out of Sill. There were also threats in several zones, including a viper, sari-snakes and marlback scrabblers. A local change in Sill would not be enough.
* From 15,600 the next Quillhold shipment was also blocked by the resident in Sill. Going east one step earlier and finishing the turn on the other side used the same number of steps. Both ways remain subject to movement checks.

These results argue for allowing a diversion where one was already authorized and a corner can be turned safely. They also explain why a comparison with no visits by the investigator can overstate the reliability of road traffic.

### What moving a corner changed

I compared the same three saved moments of the same journey, each time advancing the game clock to 47,999. I did this once with [the earlier rules](https://github.com/stevenrichter16/caves_of_ooo/commit/f9e4268fe4383a5f463ed4e760f6e4841db85ef8) and again with the adjusted turns. In each cell read the earlier count → the new count. The three Sill lines count accepted orders, including those already completed when saved. The last column counts the exchange carrier’s completed returns.

| Loaded at tick | From Sill to Quillhold | Sill to Tally | Sill to Gantry | Tally to Wellmeet and back |
| ---: | ---: | ---: | ---: | ---: |
| 6,280 | 2 → 2 | 0 → 2 | 0 → 2 | 0 → 1 |
| 12,670 | 1 → 2 | 0 → 1 | 0 → 0 | 0 → 1 |
| 15,600 | 1 → 2 | 0 → 1 | 0 → 0 | 0 → 1 |

On the first branch from 6,280, the new trip to Tally had 375 positions including both ends. Just one differed. A step to (31,24) instead of (32,23) kept Nell out of sight of the viper on the way back. Two loads reached Tally and one had already gone into use. Further down the network an exchange went ahead as well. On both later branches the walk to Quillhold still took 687 positions. The two steps at the corner of the street changed. The longer journey to Gantry remained unsafe. Cinderhold’s deliveries to Gantry were unchanged and the Marrowstye service still produced no receipts.

A missed trip can affect people who never pass the original obstacle. That gives a player valuable reasons to care about a road. It also makes a road that closes because of a single bystander more costly than it looks. These three comparisons share a history. They do not establish how often a typical player would meet someone, or whether Dessa would have bought her own panel.

## Two visitors and an empty shelf

An informed trip in world 557020479 at [3c828cc2b](https://github.com/stevenrichter16/caves_of_ooo/commit/3c828cc2b7df04216ce68ec68d3d7b5589e4acba). I knew the travelers, routes and rough times. I went looking for them and let many turns pass. The four independent players were on earlier builds. This is a check of what can happen in play.

### A missed visit and a new song

A notice of footsteps appeared on the map at Sill (9). In Tally, the roster listed two porters. Looking for Pella after she left, I found no sign of her in three stretches of road (66, 136–160). Seeing a name and finding someone are different problems.

Darret Fennit had an ordinary greeting at his counter (263). I waited out of the way at (61,3). He was away from the counter around the time Mavis set out and back there when she checked for him. Her saved walk went to (58,10), down the street. The game [chooses a spot by the host when planning the walk](https://github.com/stevenrichter16/caves_of_ooo/blob/3c828cc2b7df04216ce68ec68d3d7b5589e4acba/Assets/Scripts/Gameplay/Economy/RoadVisitRoute.cs#L70-L91) and [checks for the person again on arrival](https://github.com/stevenrichter16/caves_of_ooo/blob/3c828cc2b7df04216ce68ec68d3d7b5589e4acba/Assets/Scripts/Gameplay/Economy/RoadTravelerPart.cs#L85-L104). A visit can fall through even though both people are in town.

I found Pella by the road again, with faint boot prints on the ground (551–553). Near her was Mavis in a patched coat (571–573). Mavis said she'd missed her friend and was going home to Marrowstye (604). The failure had a consequence. It also led to a separate problem on the way home.

Tebb came from Wellmeet to learn a song (840). At 7,229 the visit succeeded. At 7,240 the two people were on adjacent squares. Tebb expected to sing all the way home. Darret replied that his friend was back for another song and he was running out of verses (847–856). I could still trade (857). At 7,550 Tebb was on the way out and Darret was back to his usual greeting (900–904). This gives a visitor a reason to seek someone out and a player two chances to hear about it. No song inventory or lasting skill is implied.

### The same sidestep

At 4,910 Mavis was on (65,10) and Pella on (66,10). At 5,000 they had both moved one row up and still wanted one another’s square. At 6,520 they were there again, after another ten steps each. At 7,550 Mavis had walked from row 9 to 10 and back eleven times by the same column. Each individual step made sense. Together the two [local diversions](https://github.com/stevenrichter16/caves_of_ooo/blob/3c828cc2b7df04216ce68ec68d3d7b5589e4acba/Assets/Scripts/Gameplay/World/Travel/JourneyPart.Detour.cs#L67-L122) kept restarting the encounter.

In this playthrough they did separate. I left town. By 8,860 Pella was home and Mavis was on the road. By 11,670 both of them and Tebb had returned. The played sequence alone cannot tell us whether leaving changed the outcome. It would be a mistake to count every one of those sidesteps as a new opportunity to meet someone on another road.

### Buying it first

In Cinderhold I sold a grimoire, seeds, tonics, meat, my dagger and my cloak to the quartermaster, raising my purse from 50 to 98 drams. The smith, Nerrel Sedgefold, had one cinderhook axe head at 95. I bought it (1054–1095, 1153–1171). There was no advance warning that someone in another town wanted it.

Tovan set out from Gantry anyway. I waited beside the counter. One step before the counter he said his axe was past sharpening and asked if I had a head to sell (1458–1460). I let him try the smith first.

| Frame | What I saw |
| --- | --- |
| 1468 | Tovan had found none to spare and was heading home to Gantry. |
| 1469–1472 | He had 52 drams, nothing for sale and an offer of 18 for the axe head. I accepted. He had 34 left and my purse grew from three to 21. |
| 1477, 1484 | He had what he needed, was still heading home, and the Trade reply disappeared. |
| 1575 | Back in Gantry he still had what he needed. The part about heading home was gone. |

The [failed visit](https://github.com/stevenrichter16/caves_of_ooo/blob/3c828cc2b7df04216ce68ec68d3d7b5589e4acba/Assets/Scripts/Gameplay/Economy/RoadTravelerPart.Shopping.cs#L45-L69) and [the goods he now has](https://github.com/stevenrichter16/caves_of_ooo/blob/3c828cc2b7df04216ce68ec68d3d7b5589e4acba/Assets/Scripts/Gameplay/Economy/RoadTravelerPart.Readout.cs#L58-L83) answer different questions. A count of purchases at counters would miss the sale I made.

**What he would pay.** Ordinary [player prices](https://github.com/stevenrichter16/caves_of_ooo/blob/3c828cc2b7df04216ce68ec68d3d7b5589e4acba/Assets/Scripts/Gameplay/Economy/TradeSystem.cs#L105-L162) here used the character's 42% trade performance and a 0.95 modifier. For an item worth 42, the player paid 95 and could sell for 18. An [NPC buying from the smith](https://github.com/stevenrichter16/caves_of_ooo/blob/3c828cc2b7df04216ce68ec68d3d7b5589e4acba/Assets/Scripts/Gameplay/Economy/CommercialExchange.cs#L29-L34) would pay 42, as in the [other world](#the-last-axe-head-in-play). Tovan's request carried no more weight in the offer than a shop wanting resale stock. This is a reason to try the full local price for a personal request, limited to the one unit the person can afford. It would reward finding, making or keeping the right article. At this character's prices the trip to buy it for him would still cost 53 drams.

### Another afternoon in exactly the same town

I reloaded isolated copies of the [investigator’s game](#two-visitors-and-an-empty-shelf) using [3c828cc2b](https://github.com/stevenrichter16/caves_of_ooo/commit/3c828cc2b7df04216ce68ec68d3d7b5589e4acba). No explorer saw these checks. The player stayed put through 9,500 while everyone else took turns. I then advanced the schedule to 47,999. These are branches from one world. Restoring a save does not promise a repeat of every future choice.

**Waiting in Tally.** When I started at 1,930 the travelers didn't meet at that bottleneck. Darret was in a different spot when Mavis headed out. At 4,910 they were already facing each other. They passed at 5,010, taking opposite sides this time. Starting at 5,000 they needed another **2,810 ticks** to get past each other. Starting at 6,520, 7,240 and 7,550, I again saw them get past at 7,810. The 7,550 copy showed why. Both went south together. The next time, one stayed put. The other went north, then they passed. Leaving town was unnecessary. A schedule-only check from 4,910 and one from 7,550 gave the same two passing times. All three visitors got home in each case. One other road, Sill to Tally, had a passage problem in all eight checks.

**A sale makes the difference.** The last axe head has the same individual identity in eight saves spanning the two sales. At 11,670 I have one save on each side of the exchange with Tovan. He had 52 then 34 drams. I had three then 21. He still had the head at 12,870.

I branched twice at the same counter at 8,860. Both times I put the player at the same waiting spot, stepped through 281 player turns and checked the visitor at 11,669.

| My first move | Tovan's visit | Where the head went | Smith's purse | Tovan's purse |
| --- | --- | --- | ---: | ---: |
| Leave it for sale | Bought | Smith to Tovan | 310 → 352 | 52 → 10 |
| Buy it for 95 | Unavailable | Smith to me, then to Tovan when I offered it | 310 → 405 | 52 → 52 → 34 |

Both times he got home by 15,600. The total money check balanced. In the second case, the record of the failed visit rightly stayed on the books. In addition to independently confirming the two prices, this is a direct test of the opportunity a player can take away from another customer.

All eleven checks ran on copies with extra test code. The eight timing cases recorded movement without requiring a timely arrival to pass. XML `2ce0f428f3d395ceb4179e819777578176d303415949466cbbf29765d9a55de2`.

### Who steps aside?

I ran the same eleven checks on [060145b76](https://github.com/stevenrichter16/caves_of_ooo/commit/060145b768377615c0f1134827d8efed3fa63bf4). The [change to the walk](https://github.com/stevenrichter16/caves_of_ooo/blob/060145b768377615c0f1134827d8efed3fa63bf4/Assets/Scripts/Gameplay/World/Travel/JourneyPart.Detour.cs#L66-L106) lets the first person to choose a detour take a step. The other keeps trying the original direction. A plan to step aside only gets that consideration for two ordinary turns. Everyone still pays for their own steps. Nobody swaps places, shoves the other person, clears a road by decree or gets priority over a player.

| Copy of the Tally game | When their east to west order reversed, before | After |
| --- | ---: | ---: |
| 1,930 | Different paths | Different paths |
| 4,910 | 5,010 | 5,010 |
| 5,000 | 7,810 | 5,150 |
| 6,520 | 7,810 | 6,550 |
| 7,240 | 7,810 | 7,390 |
| 7,550 | 7,810 | 7,670 |
| 4,910, schedule only | 5,010 | 5,000 |
| 7,550, schedule only | 7,810 | 7,660 |

Starting at 5,000 they passed after **15 ordinary player turns instead of 281**. Pella stepped south. Mavis walked into the space Pella had left. At 5,150 they were two columns apart. Pella was home by 5,200. Mavis had still missed her friend. That matters. A visitor can still have a disappointing afternoon.

I checked all six lines at 12,000, 15,600, 23,999, 38,000 and 47,999 in each of these eight continuations. Departure, return and receipt counts and the total money check matched. The complete [reports](https://github.com/stevenrichter16/caves_of_ooo/blob/060145b768377615c0f1134827d8efed3fa63bf4/Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Network.cs#L11-L28) matched at **25 of 40** points. At all five checks in three continuations, Tally to Wellmeet reported a different reason for staying home. Twice *Occupied* became *NoDemand* and once the reverse. Both versions show zero trips on that line in this game. This comparison cannot assign the difference in reasons to the passing rule.

**The same counter.** If left on the shelf, the head still went to Tovan for 42 at 11,669. When I bought it first, Tovan’s [offer to the player](https://github.com/stevenrichter16/caves_of_ooo/blob/060145b768377615c0f1134827d8efed3fa63bf4/Assets/Scripts/Gameplay/Economy/RoadTravelerPart.Shopping.cs#L23-L42) was now 42 as well. Accepting brought my purse from three to 45 and his from 52 to ten. The head was in his pack, unavailable for resale. He returned by 15,600 in both cases. The price change made it cheaper to help him. Buying the head for 95 just to sell it to him still cost 53. These are fresh branches from 8,860. The [actual player's transaction for 18](#buying-it-first) in the earlier recording stands. XML `a4375f026d453bdb041926926f5b44c244de1ce691e94b123221d27954bfaa95`.

The 28 visitor checks on [2fe7364f3](https://github.com/stevenrichter16/caves_of_ooo/commit/2fe7364f3bafeeb2dec9e7623301ad4f3aee9897) covered purchase, refusal, footsteps, a missed meeting, trading outside town and who actually took a meal. All passed. XML `1968caca6a64916490ede462046c037e654018df26d97c6f0b6bf29f42a8c8a9`.

## The documents and the snake

A's [experiment at the exchange](Checks.md#an-empty-torch) led to a different question. If the clerk could be paid and the kitchen could cook, why had the food stopped moving? These are investigator checks in detached copies of A's saves. A did not see the road plan, move the snake or take down both documents.

### Wick's empty pack

In four saves the Sill porter stood at (39,9) in Gantry, on step 293 of a 635-point walk. Wick was due to collect a roast by tick 62,500. The reservation had expired. The meat was still with the seller. On [2fe7364f3](https://github.com/stevenrichter16/caves_of_ooo/commit/2fe7364f3bafeeb2dec9e7623301ad4f3aee9897), continuing from 169,020 until 230,500 left Wick there. Taking down the manifest in the copy bought exactly one step. The tithe roll blocked the next one.

The [original permission](https://github.com/stevenrichter16/caves_of_ooo/blob/2fe7364f3bafeeb2dec9e7623301ad4f3aee9897/Assets/Scripts/Gameplay/Economy/FreightStopsPart.Roads.cs#L16-L36) allowed a loaded outward trip to change course. A pickup starts in the collection phase **while the worker is still at home**. The road allowed diversions but the stage test refused one. The [new test for the outward leg](https://github.com/stevenrichter16/caves_of_ooo/blob/319c6fa397fa637451311768536803cdebf808ea/Assets/Scripts/Gameplay/Economy/FreightStopsPart.Roads.cs#L16-L43) includes a pickup before its agreed counter. The worker must still visit it. This leaves a return purchase made on the spot alone.

On [319c6fa39](https://github.com/stevenrichter16/caves_of_ooo/commit/319c6fa397fa637451311768536803cdebf808ea), in the same save with both documents intact, Wick stepped to (39,8) by 169,040, reached (26,9) by 169,180 and was home without a journey at 173,815. The canceled lot remained in Gantry. In the separate [booking tests](https://github.com/stevenrichter16/caves_of_ooo/blob/319c6fa397fa637451311768536803cdebf808ea/Assets/Tests/EditMode/Gameplay/Economy/FirstFreightCircuitTests.Detour.cs#L12-L81), the two flexible cases failed before the change. Afterward the paid case delivered the original lot and paid two drams. The canceled case left it with the seller and paid zero. Both survived a reload. A fixed walk got no diversion.

### Why no one sent the next porter

Each [new commission](https://github.com/stevenrichter16/caves_of_ooo/blob/b5b3636e23d3ffe97f20d9dfedcc91e0da0bc361/Assets/Scripts/Gameplay/Economy/TradeServicePart.Roads.cs#L14-L57) checks both legs again. The manifest and roll stood on both at (38,9) and (37,9). A second obstacle was in a different region. A sari snake at (75,4) in (9,9) had [line of sight within the worker's range](https://github.com/stevenrichter16/caves_of_ooo/blob/b5b3636e23d3ffe97f20d9dfedcc91e0da0bc361/Assets/Scripts/Gameplay/World/Travel/TravelGround.cs#L87-L110) on thirteen steps each way.

On [b5b3636e2](https://github.com/stevenrichter16/caves_of_ooo/commit/b5b3636e23d3ffe97f20d9dfedcc91e0da0bc361) I used the same checkpoint at 169,020, same 112 scheduled turns near the Gantry counter, same departure from town and same observation ticks. I compared removing both documents, relocating that one snake within its region to (76,21), both, or neither. These are interventions for diagnosis. The only sale added by the investigator is in the last row.

| Documents | Snake | Survey of each original leg at 182,500 | Departures | Refills | Roasts | Fuel left |
|---|---|---|---:|---:|---:|---:|
| In place | In sight | Blocked | 1 | 1 | 1 | 0 |
| In place | Out of sight | Blocked | 1 | 1 | 1 | 0 |
| Removed | In sight | 13 exposed steps | 1 | 1 | 1 | 0 |
| Removed | Out of sight | Clear | 4 | 3 | 3 | 0 |
| Removed, one oil sold | Out of sight | Clear | 4 | 4 | 3 | 25 |

Counts are cumulative at 230,500. A departure is not a receipt. In the first three cases the service still reported a passage hold. In the fourth, looking only at remaining fuel would miss two new roasts. The extra oil bought a further refill but no fourth roast by the cutoff. These comparisons establish a dependency in this world, not how often any other road is unsafe.

New [solid notices](https://github.com/stevenrichter16/caves_of_ooo/blob/b5b3636e23d3ffe97f20d9dfedcc91e0da0bc361/Assets/Scripts/Gameplay/Concerns/ConcernWorld.cs#L326-L352) prefer an open spot off the surveyed road. If the only open spot is on the road, the player can still get the document. This preserves authored tables and existing posts. The [placement check](https://github.com/stevenrichter16/caves_of_ooo/blob/b5b3636e23d3ffe97f20d9dfedcc91e0da0bc361/Assets/Tests/EditMode/Gameplay/Concerns/W1ContentTests.cs#L917-L962) also visits again and reads the one original.

### An old street can still serve both towns

The worker can now [step around a posting](https://github.com/stevenrichter16/caves_of_ooo/blob/63c2bc5c3f9afce1dca10d1bf0f7c91e27bf0848/Assets/Scripts/Gameplay/Economy/TradeServicePart.Roads.cs#L83-L146) on a flexible road. This option is for one or two adjacent, [fixed originals in the right place](https://github.com/stevenrichter16/caves_of_ooo/blob/63c2bc5c3f9afce1dca10d1bf0f7c91e27bf0848/Assets/Scripts/Gameplay/Concerns/ConcernWorld.cs#L24-L53) on an otherwise clear leg. It keeps the same crossings, visits and deadline. The local bypass costs at most two extra steps per direction. The game checks the entire changed walk with the actual load. A fire on the post, a second obstruction on the same tile, or exposure on the resulting route still matters. Nothing moves the document.

I repeated the comparison on [63c2bc5c3](https://github.com/stevenrichter16/caves_of_ooo/commit/63c2bc5c3f9afce1dca10d1bf0f7c91e27bf0848) with the [normal concern definitions](https://github.com/stevenrichter16/caves_of_ooo/blob/63c2bc5c3f9afce1dca10d1bf0f7c91e27bf0848/Assets/Scripts/Presentation/Bootstrap/GameBootstrap.cs#L213-L218) loaded. Leaving the snake where it was still stopped new orders, with or without the posts. With just the snake moved and both posts intact, the raw road was still blocked. The **booked walk** went up one row from (39,9) to (39,8), past the notices and back to (36,9). It retraced that bypass on the way back. The new trip had 639 points in place of 635.

| Tick | Evidence from this copy |
| ---: | --- |
| 182,500 | Wick has a new order for lamp oil. The return is still open. |
| 186,000 | The return order for cooked meat is in transit. |
| 190,999 | Accepted at home. No journey on Wick. |
| 191,900 | Use time recorded on this order by 191,999. |
| 230,500 | Four departures, three refills, three roasts. Both documents still on their original squares. |

Removing both documents as well produced the same final counts. Selling an extra oil produced the same fourth refill with 25 fuel left. Leaving content registration out of the harness provided a separate control. With no way to verify the originals, the commission remained on hold even after the snake was moved. That last check is an artificial condition.

### Can anyone do this in the world?

I tried a different experiment without moving the snake or either document. Starting from the same copy, at 170,150 I brought the player to the snake's region. I staged the player's starting square, activated the local creatures, used twelve scheduled turns and transferred the player back out. I used the real [walking action](https://github.com/stevenrichter16/caves_of_ooo/blob/63c2bc5c3f9afce1dca10d1bf0f7c91e27bf0848/Assets/Scripts/Gameplay/Turns/MovementSystem.cs#L26-L33), the snake's brain and the character's [Calm spell](https://github.com/stevenrichter16/caves_of_ooo/blob/63c2bc5c3f9afce1dca10d1bf0f7c91e27bf0848/Assets/Scripts/Gameplay/Skills/Spellcraft_Calm.cs#L21-L54). No scripted order to the snake. No test of getting there, recognizing the road, making a clean escape or aiming the spell through the interface.

| Player action | Snake at 170,270 | New departures through 230,500 | Total roasts |
| --- | --- | ---: | ---: |
| Wait at (75,16) | Idle at (75,4) | 0 | 1 |
| Cast from (75,8), then walk seven steps south | Calm at (75,4) | 0 | 1 |
| From (75,8) walk eight steps south, wait | Chasing at (75,15) | 3 | 3 |
| Same eight steps, then cast | Calm at (75,11) | 3 | 3 |

The route runs along row 2 here. At 170,220 the snake was on row 10 and still in sight. At 170,230 it reached 11 and the local leg cleared, a turn **before** the late cast. Both casts succeeded. A truce changes what the snake does now but leaves its hostility to the porter intact. The timing and place of the intervention mattered. In the chase without Calm, the snake ended up next to the player. Transferring the player away kept that experiment from testing whether the player could live with the consequences.

This is a candidate for a discovery test. Ask a player what they would do about a stopped supply, let them learn which road is involved and watch what they try. An explanation from a worker should distinguish a missed departure from an observed threat. No worker who stayed in town saw this particular snake.

### Six worlds after the detour changes

At [b7b22f8d5](https://github.com/stevenrichter16/caves_of_ooo/commit/b7b22f8d55e47b702a606a5e40cd85c81c7d939e) I ran [the paired comparison](#measuring-the-change) again with both sets of routing fixes active and changed only the option for personal travel. All six rows reproduced, including **794 and 1,464 of 76,320** near a moving walker. There were no differences in the 36 daily reports or in the sampled freight positions between conditions. All measured money changes from each opening were zero. The three observations of a different worker blocked in world 18 lasted one sample each. A fixed obstacle in a particular existing save can still matter even when these six new worlds have identical counts.

I also repeated the [position comparison](#how-often-would-the-old-paths-cross-the-new-traffic) with the same six closed recordings. All 4,727 and 8,167 sampled moves or arrivals by freight or visitor walkers were unsuspended and at most one tick old. The earlier map and descent rows reproduced exactly. At a distance of ten squares, personal trips raised the mean number of close passes across the four paths together from **2.36 to 3.70** over 684 map steps. None of these travelers were inserted into the earlier games. A close pass can't say whether someone would hear a sound or spend time finding the walker.

Both sets of six ran to completion. All five Python counter checks passed. Private XML SHA-256 for off `746aeaeafc7d3fb0276bb00364fb6873a5f7928e46e46c21d2cdf7af0de0883f` and on `4a9ff67fc2319b726ee9b00d7a83be6ef1b24531af8b5c20748b1c04ab3cd7d8`.
