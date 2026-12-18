# The Beating · open country

December 17, 2026. Ordinary surface chunks, all six formations.

[Tent-Right](../../../Lore/Factions/07_TentRight.md) follows water and the seasons. Its salt crews, mobile camps and crossroads leave very different traces from the surviving [pre-Felling buildings](../../../Lore/History/03_History.md). This pass keeps the view open and concentrates detail where somebody had a reason to stop. The scattered masonry makes no claim about the original purpose of the ruins.

## The same ground before and after

These are paired crops from foreground Mac GameBootstrap sessions at 1440 × 900. Each pair keeps the position, camera, light and world seed. The left frame of the pan already has the first sand treatment. The other pairs below use the earlier renderer.

### Caravan Road

The broad packed road is separate from the light footpath. On the left of the path are frayed cloth, an extinguished fire ring, a peg and broken blue glaze.

![Caravan Road with a worn crossing and an abandoned camp](Waycamp.png)

### Dune Belt

The traveler can still pass between the same two ridges. A shorter screen survives in the gap, with a broken footing in the next drift.

![The two banks of the Dune Belt](CutAcross.png)

### Ruin Field

The paving distinguishes the surviving courts. The fork is quick to read, even where parts of the courtyards are still out of sight.

![Approaches to the old courts](Court.png)

### Salt Pan

The pale sheets are stained sand. The tall crystals are real Pale-Salt veins. The northern and southern pans each kept two veins and received no new plants.

![A salt plain with worn sand and salt stains](Crust.png)

### A visited Brine Lens

Old private save, same existing pool footprint and urn positions. The brine is flush with the bank. There is no new camp, brush or vein generated on return.

![An already visited pool](RevisitedPool.png)

### Combat

A dagger strike beside the cistern made the sari-snake bleed. The scorpion poisoned the traveler. Combat rolls can change. The final run ended the short exchange at 8 HP on turn 2790.

![Combat beside the covered cistern](DustCombat.png)

## Play and persistence

Unity 6000.3.4f1, standalone Mac verification player on Apple M5, macOS 26.0. Isolated clone4, private product and copies of playtest saves. No testing on the personal slot, phone or Deck. The verification build reported four warnings and no errors. The same ComputeBuffer disposal warning occurred at exit in both old and new players. The generated art and fog use textures, sprites and tiles. Their disposal was checked separately.

Starting from the same older private save at turn 2720, a build-only control moved the traveler on the world map between normal ascent and descent operations. This exercises real fresh zone generation and rendering, without claiming an on-foot trip from one site to the next. The following are visible additions seen in this sample, including individual cloth sections and stone pieces. No prior visible entry disappeared when compared by position, blueprint, liquid, volume, HP and coatings. Population is seed dependent.

| Formation | World cell | Camp, route and work remnants | Extra dry brush | Extra saltbriar |
| --- | --- | ---: | ---: | ---: |
| Salt Pan | 8,17 | 9 | 0 | 0 |
| Wind Barrens | 9,16 | 12 | 53 | 0 |
| Brine Lens | 17,13 | 6 | 33 | 15 |
| Caravan Road | 19,13 | 20 | 43 | 1 |
| Dune Belt | 19,14 | 14 | 32 | 0 |
| Ruin Field | 19,12 | 12 | 38 | 0 |
| Salt Pan | 5,18 | 11 | 0 | 0 |

The brush and briars carry their usual harvest actions. Their extra yield is a gameplay change. No long-run economy test of that yield was made. The seven kinds of remnant are named, examinable variants of nonblocking rubble. They have their own sprite frames. They are neither active camps nor an extra source of salt or water.

* Walked south then east on the southern pan, saved at (41,13), quit the process and continued on turn 2740. The 1,825 visible entries and 1,165 marked surfaces and remnants matched including names, examination text and layer. All 1,040 × 600 pixels in the sampled map rectangle matched. Walked west twice after returning.
* Old Brine Lens and Wind Barrens saves had matching sets of 1,659 and 2,020 visible entries before and after. Checked two zoom levels, inventory return, a combat exchange, retreat and eight walking steps in the barrens.
* Changed brine at (40,15) to empty, refilled it to 90, then removed the owner. Removed a trap at (28,3) and a wall at (28,5) in another test. Those changes were controlled checks. The observed edge changes do not imply three independent player actions were performed to deplete that pool.
* Scanned the world rectangle in the six final playtest sessions for near-black cell corners with at least 15 near-black pixels. No flagged tile. This scan supplements visual review and cannot identify every art problem.

## Rendering cost

Single matched captures of the world renderer. Milliseconds are per recorded pass on this machine, not total frame times or a benchmark across devices. The first visit includes creating a reusable sprite sheet. More detail has a cost, especially on first entry.

| Event | Earlier pass | Final pass | Final work |
| --- | ---: | ---: | --- |
| First pan entry | 26.45 ms | 43.90 ms | One full pass and fog upload |
| Brine Lens entry | 24.53 ms | 17.28 ms | One full pass and fog upload |
| Dune Belt entry | 20.14 ms | 15.46 ms | One full pass and fog upload |
| Wind Barrens, four west steps | 24.57 ms | 10.22 ms | Four sight changes and uploads |
| Wind Barrens, four south steps | 24.78 ms | 10.40 ms | Four sight changes and uploads |
| Leave inventory | 23.90 ms | 11.97 ms | One pass, no fog upload |
| Dagger hit | 8.85 ms | 9.10 ms | 493 cells, no fog upload |
| Wall removed | — | 10.01 ms | 2,000 cells, no fog upload |

The first pan comparison uses the interim sand build. The lens and dune comparisons isolate the last change that shares edge checks within a repaint. Walking, inventory and combat compare the pre-overhaul renderer with the final build. Idle in the final pan for 121 Unity frames produced zero world passes and zero uploads. Each brine change and the trap removal resolved nine cells and uploaded no fog. Terrain memory stores material identifiers, never atlas coordinates or current occupant information. The older movement baseline had no regional fog sheet.

## Native checks

Unity EditMode ran a broad selection of 1,977 cases. Of those, 1,968 passed on that run, five had outdated expectations, three were inconclusive and one was skipped. The last four rely on allocation counters that failed their positive control. No zero-allocation claim.

After the broad run only tests changed. Two stale assertions expected brush to have no harvest. They now require exactly one BrushKindling at 100% with no loose item spawned. Three asserted superseded artwork. They now check the original source frame separately from the submitted dune joins and the wall shadow, including coverage of the two-pixel offset by the new sprite. All 46 in the focused rerun passed, including all five corrected checks. Combined coverage gives 1,973 distinct passing cases and no outstanding failures. The full run and rerun are separate.

The new checks include generation on three seeds with different upstream random streams, preservation of previous objects and access, one-time placement, visible and hidden neighbors, removal, liquid supply, mixed coatings, overlays, texture reuse and cleanup.

Private evidence in `SoddenShale20261217` includes `Passages.html` with 11 comparisons and 22 embedded originals, `ridge-report.txt`, `country-final.xml`, `country-joins.xml`, the pre-change captures, and the six final sessions `ridge`, `ridgeBack`, `sunPeak`, `windPeak`, `lensEdit` and `windEdit`. Named sites and interiors remain a separate review.

### Straight sand platforms, December 17, intermediate version

[Same Dune Belt arrival before and after](LevelSand.png). The intermediate front edge had a constant eleven-pixel face. Wind marks remain on top. No changes to placement, movement or saved data. The new twelve-tile render check failed on the old face at cell 21, column 0.

Isolated foreground players in SoddenShale20261217, world 65 at 19,14, tick 2720. The ridge and ridgeLevel arrivals matched on every survey and surface record. Moving west into a sky-sari dive and a snake counterattack opened a level announcement, so that attempt did not save. A separate east walk (ledgeMove to ledgeBack) continued at 42,12 on turn 2740 with all 2,598 survey entries, 1,221 surface records and the entire sampled 1040 by 600 map unchanged. Idle after Continue took 119 Unity frames with no world passes or fog uploads.

### Final sand rim, December 17

![Original, straight and final one-pixel rise at the same spot](SmallRise.png)

The player's final direction was a little movement along a nearly level edge. Two broad rises run through twelve connected tiles. Only the three color boundaries of the bright rim blend up by one source pixel. All edges use one horizontal phase including the wrap. The change happens while generating the wilderness texture, with no extra work per frame. A flat version failed the new minimum coverage check.

The foreground Mac run repeated the approach to 19,14 at tick 2720. The original, straight and final arrivals had the same 2,597 visible records and 1,221 surface records. Against the straight build, every sampled map channel change larger than 10 was on row 8, 10 or 12 within a 24-pixel tile. No placement or gameplay change.

- The new run (swell to swellBack) continued with all 2,599 visible records and matching map pixels. An isolated older quicksave from ledgeMove (swellExisting) loaded under the new version with all of its own 2,598 records. Both kept all 1,221 surface records. Both accepted another westward move. These were independent simulations. The two resumed captures differed by at most one color level.
- Arrival paint measured 15.20 ms straight and 14.90 ms final. Two east steps averaged 13.89 and 14.03 ms respectively. Both visits wrote 8,446 tiles at arrival and checked 11 fog cells with a single upload over those steps. Both idled 121 Unity frames with zero world passes and uploads. These samples do not establish a speed change.
- The 73 selected Unity EditMode checks passed in slight-final, including profile bounds, hidden joins, reopening a gap and whole-page cleanup.
