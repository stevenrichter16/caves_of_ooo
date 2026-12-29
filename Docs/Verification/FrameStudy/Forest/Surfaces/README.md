# The ground underfoot

At normal zoom a traveler should recognize the way onto the bank, the material underfoot and the usable objects on top. The [earlier banks](../Banks/README.md) had different sides but shared a flat grassy top. In `0abcee280` one large drawing runs across each connected piece of ground. A bridge, a stair or a gap still has its own meaning. This candidate is ready for player review.

## Can the top carry the design?

First look at the [unlabeled native lineup](Native.png) and the [same lineup without color](Gray.png). For a stricter comparison, every sample below uses the **same 8 × 4 block of ground**. The test removes light, props, actors and walls. It uses the game’s tile sheet read back from the GPU. This is a controlled rendering fixture. The next two pictures show actual gameplay.

![Four previous floors beside the sixteen new surfaces on equal footprints](Same-footprint.png)

- The [native fixture](Same-footprint-native.png) and [grayscale fixture](Same-footprint-gray.png) use four equal islands at x = 8, 18, 28 and 38, y = 10 through 13 in a test zone with ID Overworld.7.3.0. Each has side stairs at y = 12 and a span toward its neighbor at y = 10. Each row uses one formation flag. The old column shows the corresponding example for the first new design. All sixteen use the actual painter. The fixture never enters a save.
- Read the 16 × 24 top at rows 18 to 41 inclusive from the bottom of each support. On a south edge start at 26 to exclude the lip. Pack the remaining pixels by world coordinate. Keep transparent cells empty. This also produces the native lineup of real formations.
- The annual rings, paired roots, branching vein and diagonal split have different centers and directions in gray. The closest pair is the shelf fan and growth bands. Layered outlines converge on the first. The second has broad uninterrupted waves. On a tiny shelf the outer fan is the clearest cue. The bindings in the fen return in the packing mat where they meet the compost row.
- `ArchwayArtTilesetTests` also builds identical interior patches in forward and reverse order. It compares horizontal and vertical light changes in all sixteen, excludes walls and treads, checks opaque interiors and requires identical results when the support order is reversed. This detects a recolor. Artist review and the test share knowledge of the intended designs. Blind recognition remains untested.

## Walking through the Grovelands

Unity 6000.3.4f1, Metal, seed 65. The comparison uses the default platform style in Flat16x24, 1920 × 1080, the actual traveler and the default follow camera. The pictures are pixel-for-pixel crops. The baseline is `505939bf5` with the earlier bank painter from `29dd431be`. [Source art, original prompts and rebuild steps](../../../../../ArtSource/Live16x24/Grovelands/Floors.md) cover the five 160 × 144 sheets and their registration.

![Matched gameplay showing heartwood, lily pad, shelf and paired plots](Banks.png)

![All sixteen designs with the traveler and real occupants](Surfaces.png)

[Selections](Selections.tsv) gives the crop for each labeled example. [Bank locations](Banks.csv) gives each bounding box in cells and the upper-left pixel of its 720 × 500 gameplay crop. [Other camera positions](Camera.tsv) include both stairs in 4.7.0 and the raised red growth in 6.5.0. The closer comparison uses stair, fen, stair3 and twin on the day pass. Tick 3010 is day and 9010 is night. Ambient appearance and wandering creatures can differ between sessions.

### Corrections and retests

1. A green strip cut across the heartwood and the first fan stretched out of shape. Shortened the lip and oriented the whole composition along each bank. Rechecked the east entrance in 2.0.0 and the small shelf in 3.8.0.
2. A cropped leaf had a hard boundary and neighboring plots repeated their main shapes. Cut out the leaf around its own outline and added separate compositions for an island and its neighbors. Rechecked the broken root bed and the full vein at 0.3.0.
3. A dark notch at the first reed binding looked like a real hole. Moved the source crop inside the weave, narrowed the bevel, adjusted the morel pores on long banks and kept a darker strip under the row of compost. Checked the full set again, including the aisle between the two plots at 6.2.0.
4. Two camera positions left nine cells in fog and the top of one tall cap was outside the crop. Moved the camera with the player to (40,12) in 1.0.0, (54,17) in 6.2.0 and (12,6) in 6.0.0. Repeated both versions in both periods. All 1,279 solid cells of the 56 affected banks were visible from the final set of positions. The 45 supports at Morrowfast and 34 at Cinderhold keep their own art.

### Movement and state

- [Four matched routes](Crossings.csv) contain 58 inputs and 724 captured frames per version at 24 frames per second. Both builds matched on every recorded tick, coordinate, key and elevation. From the east, walk left onto the heartwood or the field and return right. Take the front stair north to the span in the fen. Enter the shelf from the right, descend south, then turn back. The first combined take included a combat injury before the shelf. Rerecorded that crossing and the bridge separately with the intact traveler.
- The [world comparison](World.csv) matched the previous survey byte for byte on 43 chunks, 86,000 cell records, 172 camera marks and 172 visibility masks. The records cover objects, support types, entrances, water, occupants, stair endpoints and blockers. The file lists the checksums common to both sides. [All 47 raised red growths](Growth.tsv) retained their phase-painted bodies with white renderer tint at night.
- [All 814 targeted EditMode tests](Tests.csv) passed, including the six additional cases. The world survey and footage are specific to seed 65. The tested change is in presentation and leaves the one-block height, pathfinding, lighting, loot, harvesting and save layout intact.

### A separate playable preview

An isolated Mac build starts a fresh game at (61,16) in 2.0.0 with seed 65. It uses the normal clock, weather and character selection. Choose the Duelist with Enter and walk left six times. The third step reaches the foot of the stair, the fourth lands on the upper level and the sixth reaches (55,16). The preview uses its own company, product and save folder. The repository retains the ordinary start and seed. The following 1280 × 800 image comes from the input-driven preview check. The distributed preview omits the test input driver.

![The traveler on the heartwood at dawn in the rain](Preview.png)

## Frame timing

Three verified day and night trials per build, Apple M5, Metal, 1920 × 1080, quality 5, sync on. The [standard 28-move route](../../../../../Tools/FrameStudy/README.md#grovelands-light-and-motion) runs in 6.5.0. The table includes the frames between steps. The [recorded samples](Samples.zip) contain the first three accepted trials on each build. Two baseline attempts and three new attempts diverged on move 14 at night and were excluded. Run `python3 Tools/FrameStudy/grove_report.py /path/to/Before/{1,2,3}` on the extracted samples, then repeat with After.

| Build | Walk | Average FPS | p95 ms | p99 ms | Worst ms | Above 16.67 ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| [Before](Before.csv) | Day | 112.52 | 9.208 | 25.016 | 49.72 | 66 / 2,363 |
| [After](After.csv) | Day | 115.39 | 9.192 | 16.778 | 36.74 | 42 / 2,426 |
| Before | Night | 112.43 | 9.168 | 25.030 | 42.74 | 73 / 2,362 |
| After | Night | 115.72 | 9.081 | 16.733 | 25.46 | 38 / 2,432 |

Movement still misses the 60 FPS frame budget. Of 84 frames advancing a step, the new build missed 42 by day and 36 at night. Their p95 was 25.025 ms by day and 20.299 ms at night. System load differed, including the editor finishing shutdown near the first new trial. The averages establish headroom on this Mac. They cannot establish a speedup from the artwork.

### Cost on entering a zone

The painting runs in the existing `ArchwayArt` constructor. `EnvironmentSpriteRenderer` reuses that sheet until the zone or platform style changes. To isolate the extra work, two standalone builds measured the interval immediately around `new ArchwayArt(zone)` with `Stopwatch.GetTimestamp()`. The sample covers the CPU work to prepare a sheet, including calls into Unity. It excludes zone generation, disposal, subsequent GPU completion and other work on a transition.

| Pass | Zones painted per build | Before median / p95 / worst (ms) | After median / p95 / worst (ms) |
| --- | ---: | ---: | ---: |
| First traversal | 40 | 0.520 / 1.060 / 4.524 | 0.655 / 1.334 / 5.698 |
| Eight repeats | 320 | 0.451 / 0.841 / 1.144 | 0.564 / 0.977 / 1.467 |

The [original](SheetsBefore.csv) and [new](SheetsAfter.csv) samples cover all 1,279 affected cells on each pass. The first traversal starts at the fen in 0.0.0, the slowest sample in both builds. Later zones can reuse loaded resources even on that first traversal. Each repeat reverses the order and yields a frame after disposing of each sheet. These two runs estimate an additional 0.11 ms at the warm median. The player build's managed allocation counter returned zero even for known allocations, so memory cost is unverified and the archive omits that column.
