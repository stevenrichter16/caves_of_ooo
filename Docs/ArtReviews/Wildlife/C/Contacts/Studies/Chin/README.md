# W15 · The jaw through the strike

[Projected loop](Projection.apng) · [Recorded contact and matched source poses](Samples.png) · [3× detail](Samples-3.png) · [Quiet view](Quiet.png)

**Source study.** At ordinary zoom the whole head should hit, with the lip level with the chin and the web pushing from behind. I knew the roster and recent feedback. I sampled shots 7, 9, 10 and 16 of the 60 Hz edit at 12 Hz, inspected adjacent poses and checked the unscaled CR2 sample 18 captures.

**Test Crest in play.** The loop shows CR2 above Crest for the two west hits, south and southeast. It uses recorded pose times, approximate light and rim, and the ordinary traveler masks. The first row of the stills contains untouched CR2 crops. The other rows show CR2 and Crest at impact, then both during pressure or release. Columns are west, dusty west, east, south, southeast and southwest. The player’s compression and drifting dust are outside the projection.

- **West, shots 9 and 10.** The green lip led the warm jaw. The joined lower cheek now starts at x3 in the left-facing cel and curves up below the near eye. Its pressure drawing keeps the same edge. A small dark brow connects the common skin’s eye glints. Dust may still obscure these eyes.
- **South, shot 7.** The old pale tip curled left under the mouth. Centering the broad chin below both eyes makes the head descend toward the hood. Keep the same closed mouth through release.
- **Southeast, shot 16.** Two projecting prongs became a single rim in the player. The new lower cheek fills the notch and reaches the green lip. The eyes turn down together. This needs the closest check. The static hood can still cover most of the jaw, and the projected head looks long.

[Source strip](Source.png) · [Detail](Source-4.png) · [Silhouette and value](Silhouette-3.png) · [Counts](Checks.csv) · [Six cels](Jaw.png) · [Helper](jaw.py)

Use `jaw.frames(waders, name, body, take)`. Switch `side`, `south` or `diagonal` off to keep an existing pair. The helper changed cels 0, 1, 8, 11, 18 and 19 of take zero on three skins. The transparent strip uses that order across, common, marsh and night down. Bounds, feet, all misses, bird cels and the other takes stayed in place. The comparison sheet pairs CR2 and Crest for marsh, common and night. Each trio shows contact, pressure or lift and recovery.

Across eight traveler masks the minimum exposed warm pixels on the horizontal dropped jaw rose from 11 to 15 at impact and 9 to 15 under pressure. South went from 6 to 9. Southeast went from 1 to 2, and southwest from 4 to 8. These counts include only the lower cheek and chin bands. Every contact overlaps the target. Both low returns clear it. The broad union of possible neighbors still intersects southeast and southwest at the captured CR2 shifts, down from 12 to 11 and 6 to 4 marsh pixels respectively. No new neighbor pixels were added. These are hypothetical masks. Check the actual other occupant.

CR2 `acac07a28`, 1280×800 at scale 1, world 65, tick 3610, roll seed 2. The marsh actor is at (34, 6) in Overworld.16.8.0 and the dusty common actor at (20, 8) in Overworld.2.3.0. Verify the real hood, hand and pack before selecting a replacement. No runtime or performance test was run here.
