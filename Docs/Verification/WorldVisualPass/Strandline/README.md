# Strandline · Brine Lens and the height of a step

[Watch the crossing and salt run](Strandline.mp4)

## Where the feet land

The old actor anchor sat on the front edge of the tile. At a rounded corner, part of a boot could project onto the face of the rock. The isolated player returned to the saved Wind Barrens fire, seed 65, (18,15). The same survivor approached the southern flight from (46,7), climbed toward the bones at (47,5), crossed the shelf and descended east.

![Previous walking height above, revised footing below](footing.png)

A boot now lands eight pixels inside the deck. A small shadow meets the soles. Animated walkers climb or descend in four short weight transfers. The motion lasts 0.22 seconds instead of the ordinary tenth of a second. Ground actors behind a visible bank sort behind the near edge. On the upper floor the resting pose, blink and close interaction outline follow the new height. The mine, rubble and other goods keep their own pivots. Ordinary travel costs and the turn clock stay the same.

The primary movement comparison uses the same earlier staged fire save. The spell had been granted on a separate test copy. The footage uses real inputs. This is a desktop game. Close crops make the boot placement easier to see on a phone.

## A reason to climb

On a new Brine Lens a hard arc marks an old shoreline. Another layout sends a narrower tongue from the southern lobe toward a northern pool. The high place holds a finite vein of pale salt. The broad way around remains on the sand. A traveler who just wants to leave can avoid the whole climb.

Before adding this feature the five population tests all failed because no upper floors existed. The first attempt found seven workable tongues in 55 sites and no arcs. Reserve a single candidate before scatter, then check again after the animals, camps, cave stairs and supplies arrive. A second review removed a projecting single tile and broke up the bright mineral bands. The dry routes follow the actual basins.

## Six matched arrivals

The earlier visit is above the new one. The test player used a private save, seed 65, staged map arrivals, the same clock and visit order, normal fog and ordinary desktop zoom. Weather was left alone. Some population changes accompany the new terrain. The High Sun plate is kept separate.

| Map | Tick | Comparison |
|---|---:|---|
| (17,13) | 39,660 | [Protected salt crust](cap.png) |
| (16,14) | 39,700 | [Western tongue](curl.png) |
| (4,15) | 39,740 | [Old waterline](bar.png) |
| (5,16) | 39,800 | [West bank](inlet.png) |
| (14,16) | 39,840 | [Eastern tongue](glint.png) |
| (2,17) | 39,880 | [An exposed approach](arc.png) |

![Old shore at (4,15), then the new salt crescent](bar.png)

## Taking salt out by a different route

At (4,15) the traveler drank a healing tonic. Its empty flask stayed in the pack. Two counterstrikes killed the sari-snake and the sky-sari missed its dive. At level two, the traveler reached (33,9) on the lower sand. Three northward steps led to (33,6) beside the salt. The high shelf offered no immunity to sunlight. The traveler became parched while climbing.

The vein at (34,6) yielded two pale-salt. A sky-sari followed onto the shelf. After Continue the traveler walked through the depleted vein and left via (35,4) to (36,4) and out to (37,4), carrying both pieces. The four images follow the climb, the deposit, the excavated spot and the exit.

![Two actors on the bank before and after working the seam](crossing.png)

Eleven steps south took the traveler to the shore at (37,15). The native pool at (37,16) offered a choice between skimming salt and filling the empty tonic flask. Filling it moved four units of brine out of the pool. Quick Load retained 86 units at the source and two pale-salt in the pack. A later controlled visit to (16,14) used tick 45,670 for night.

![Choosing the flask at the lower pool](draw.png)

![The tongue at a controlled night hour](night.png)

## Route checks

Each site has one connected floor and two stairs. Both must reach the dry ground network with the salt still in place. Four ordinary sites stayed flat. The calculation excludes the separate High Sun crust and protected locations. Every examined formation plan retained three distinct bodies of water.

| Seed | Raised out of 11 | Crescent | Tongue | Cave stairs on raised sites |
|---|---:|---:|---:|---:|
| 1 | 8 | 2 | 6 | 3 |
| 17 | 11 | 3 | 8 | 5 |
| 64 | 10 | 3 | 7 | 5 |
| 65 | 11 | 5 | 6 | 5 |
| 777 | 11 | 5 | 6 | 4 |
| Total | 51 | 18 | 33 | 22 |

After population, dry returns from both landings, every usable upper cell, all four exits, cave access, removal of the vein and subsequent visits were checked. The two named test samples also exercise movement, an occupied stair, blocked construction, protected support, harvesting, cancellation, overflow, a changed pool and Continue. A temporary creature can occupy a landing. The second route remains usable in the single-blocker tests.

| Matched reload | Visible survey rows | Differences |
|---|---:|---:|
| Earlier Wind Barrens fire | 2,118 | 0 |
| Earlier flat Brine Lens | 2,069 | 0 |
| Fresh crescent arrival | 2,222 | 0 |
| After mining on the upper floor | 2,017 | 0 |
| After drawing from the lower pool | 2,221 | 0 |

The last row used in-session Quick Load. The others used Continue. These comparisons only cover visible rows. No personal save was used.

## Desktop measurements

| Matched view | Earlier writes | Revised writes | Earlier ms | Revised ms |
|---|---:|---:|---:|---:|
| Three steps east per paint, (4,15) | 500 | 464 | 13.54 | 17.56 |
| Arrival (16,14) | 6,922 | 6,877 | 21.87 | 23.62 |
| Arrival (4,15) | 6,184 | 6,723 | 16.83 | 19.16 |
| Arrival (5,16) | 7,122 | 7,096 | 22.41 | 19.36 |
| Arrival (14,16) | 6,763 | 6,679 | 17.41 | 22.29 |
| Arrival (2,17) | 6,577 | 6,498 | 16.84 | 18.99 |

The three new eastward steps were slower even with fewer writes. Traversal still checks 2,000 cells on a full move. Harvest wrote 270 and filling the flask wrote 337. The matched arrival sessions each had 1,221 idle frames without terrain paints or fog uploads. The Wind Barrens replay had 246 such frames. Ten steps across and down in that replay averaged 250 writes and 9.06 ms per paint, compared with 244 and 10.13 ms previously. These brief runs include moving enemies and changing visibility. They do not establish an overall speedup.

The new animation applies to actors with walking views. Static creatures keep their tile poses, raised placement, contact and blink where supported. Some light, weather and visibility still share map coordinates. No long memory soak was run. The pre-existing ComputeBuffer warning on quit remains.

## Verification runs

The first geometry follow-up passed all 109 focused checks. The broader rendering run recorded 916 passes, one failure, three inconclusive allocation counters and one skipped allocation test. The failing Salt Pan assertion inspected an upper vein and sorting traces through the ordinary ground overlay. The revised test reveals both floors, verifies the exact raised sprite sheet and rejects a duplicate on the ground. It also checks the two new Lens sites. A separate stair test moves a real sari-snake up and down and checks its eight-pixel inset, contact, fog removal, reappearance and departure.

The landing run passed 229 checks with one unavailable allocation measurement skipped. All 89 focused checks then passed, including the corrected Salt Pan test, both Brine Lens snake tests and the moving player. The sets overlap. The broad suite was not repeated in full. Both new Caravan Road checks agreed on the populated ground at all 59 sites and 44 raised courts. The earlier variation between suites remains unexplained.
