# Wink • visible eyes and foreground leaves

[Survey ledger](../../../WORLD-VISUAL-PASS.md) · [Upper level work](../../../WALKABLE-UPPER-LEVELS.md)

[Play the latest 9.8 s recording](QuickWink.mp4). Three real foreground clips from the isolated desktop player on seed 65, with staged travel, zoom and clocks. At the Peat Cuts (19,1), watch the hood, then the reedfrog and the snake. At Morrowfast (3,6) look at the two residents. In the Grovelands (7,3) the tree to the right closes its eyes after the traveler. The action runs at game speed. Crops use whole pixels. The longer idle gaps between the three locations are cut.

![The final speed across three locations](QuickWink.gif)

![The same hood just before, during and after a blink](eyes.png)

## Timing and coverage

The first traveler blink occupied 190 ms, the [intermediate recording](Wink.mp4) used 95 ms and the last setting uses 47.5 ms. Closing and reopening each take 10 ms. Full closure lasts 27.5 ms. Only a few frames show the blink, and a slow display can miss a pose. The rest delay still varies by actor. Movement, a hit and death interrupt the blink. The shared tiles for stationary faces and night leaves keep their original periods. Their four eyelid samples now play four times as quickly. The grazer and magpie retain the timing of their other movements.

The final clip was requested at 60 frames per second. The game produced 348, 363 and 495 samples in 6.96, 6.99 and 9.76 seconds. Each excerpt uses its measured capture rate and was encoded at 60 fps. Sampling the displayed eye pixels shows a blink at frames 66–67 on the traveler, 111–113 on the frog and 116–117 on the snake in the first take. No turns advanced. All three idle runs together showed zero map passes and zero fog uploads over 1,207 engine frames.

Idle lid shapes are registered by the displayed art and pose. A head seen from the side can have one visible eye. Corpses, items and art with no identifiable eyes get no new marks. Blink coverage is limited to the matched desktop sprites. The play samples cover a subset of the actors. [Earlier resident timing](morrowfast.gif) and [intermediate loop](Wink.gif) are preserved for comparison.

## Cover and combat

![Before and after at the same canopy](canopy.png)

Earlier on the left, Wink on the right. The front of the crown now uses 84% opacity over an actor, up from 57%. The trunk stays behind. The zoomed camera, stand and dark light band are matched. The original and new walks were at slightly different ticks of the same night.

![Walking through the foreground at the new opacity](through.gif)

Six movement steps shown as a sequence of stills. The details at the top of the hood remain visible above the tree. The UI round trip at ordinary zoom retained all 1,539 survey rows. A later attempt to stage an earlier clock was refused by the private driver. That test player was closed and the daytime combat run started separately from a clean test copy.

![Approach above and the result below at ordinary gameplay zoom, enlarged twofold](combat.png)

At (19,1) the snake hit the right arm. The traveler dealt five damage with a dagger, killed it and advanced to level two. A reedfrog was still fighting a merchant. The game saved at local (38,12) with 38 HP at tick 39,740. Continue matched all 1,784 surveyed rows, including the snake's remains. The load then spent 121 idle frames without a map pass or fog upload.

## Desktop comparison

Same isolated save, seed, clock, zoom and inputs on Turves and Wink. Both arrival surveys matched exactly, 1,808 rows in the Sodden and 967 in town. After the four steps, actor positions differed, with nine rows unique to the earlier walk and ten unique to the later one. These are small samples of map work, not a whole-frame benchmark.

| Map event | Turves writes per pass | Wink writes per pass | Turves ms | Wink ms | Fog uploads, each |
| --- | ---: | ---: | ---: | ---: | ---: |
| Peat Cuts arrival | 6,731 | 6,734 | 11.99 | 13.89 | 1 |
| Four west steps, mean | 810 | 820 | 6.27 | 7.35 | 4 total |
| Town arrival | 3,353 | 3,361 | 7.31 | 8.67 | 1 |
| Idle in either location | 0 | 0 | 0 | 0 | 0 |

The samples show higher movement and arrival costs. The renderer still checks 2,000 cells per move. The eyelid animation has no idle tile writes or fog work. The material, child renderers and tile animation still cost something to draw. No memory or performance improvement is claimed. The existing ComputeBuffer warning remains on player shutdown.

## Test results

424 targeted EditMode checks passed. One allocation check skipped because its counter failed a known-allocation control. No failures. Five checks cover the [upper level geometry](../../../WALKABLE-UPPER-LEVELS.md). Upper floors remain outside normal play in this build.
