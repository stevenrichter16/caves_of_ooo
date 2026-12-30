# Wildlife A · Attack baseline

[Play the real-time film](RealTime.mp4) · [Native frames](Recovery.png) · [Enlarged frames](Recovery-3x.png) · [Download measurements](Evidence.zip)

**The traveler reacts in all ten shots. None of the five animals makes a visible strike or turns to follow the target.** The film shows two staged attacks per animal in the A14 player at normal zoom. Watch each pair once before using the frame guide.

## Recognition

This is an informed review by the capture specialist. I knew the roster and staging. The floating number and the traveler's change of posture communicate a hit. The animals hold their ground. Without the combat log, the source of the damage is ambiguous.

- The grazer's muzzle, the hunter's nose and the gecko's brow stay on the right, even with the traveler to their left. Their backs or tails are closest to the traveler in the first shot of each pair.
- The Gin Frog keeps both eyes and its throat facing the camera on either bank position. A horizontal flip alone would still present a frontal frog.
- The Riverwarden's snout stays on the left in the shallows. In the second shot the traveler stands at the other end, where the low tail blends with the rain.

These are observations about this baseline. No design approval is implied.

## Visible response

![The ten animal and traveler pairs before, during and after resolution](Recovery.png)

Rows follow the table. Columns show the frame before resolution, resolution, the next frame, the last visible hurt pose, the first restored traveler drawing, the first Idle state and the final frame. [See the wider sequence](Keyframes.png) or [open its frame index](Keyframes.txt).

Every attack resolves on local frame 18, counting from zero. The traveler changes from drawing 0 to drawing 4 on that same frame. The normal drawing returns after 100.1–116.7 ms while the renderer still records Hurt. The Idle state follows. The two times below refer to the first frame of each transition. Film timestamps use the unscaled playback clock.

| Shot | Animal | Target side | Event in film | HP lost | Drawing returns | Idle resumes |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| 01W | Reedback Grazer | Left | 0.183 s | 2 | 28 · 100.5 ms | 33 · 142.3 ms |
| 01E | Reedback Grazer | Right | 0.874 s | 2 | 26 · 108.3 ms | 29 · 150.0 ms |
| 02W | Furrowstalker | Left | 1.833 s | 4 | 29 · 100.1 ms | 34 · 142.2 ms |
| 02E | Furrowstalker | Right | 2.632 s | 4 | 27 · 116.7 ms | 29 · 141.7 ms |
| 03W | Gin Frog | Left | 3.573 s | 2 | 29 · 108.4 ms | 33 · 141.7 ms |
| 03E | Gin Frog | Right | 4.431 s | 2 | 26 · 108.3 ms | 29 · 149.7 ms |
| 04W | Riverwarden | Left | 5.439 s | 7 | 26 · 100.1 ms | 29 · 141.8 ms |
| 04E | Riverwarden | Right | 6.472 s | 7 | 26 · 116.7 ms | 28 · 141.8 ms |
| 05W | Pricklebrow Gecko | Left | 7.487 s | 3 | 26 · 100.7 ms | 29 · 150.7 ms |
| 05E | Pricklebrow Gecko | Right | 8.371 s | 3 | 27 · 107.6 ms | 30 · 141.7 ms |

## Gameplay and renderer checks

The coordinator ran a disposable Unity 6000.3.4f1 standalone build of `e9de244d329cc30ac84887c0611308f791fe66c8` with capture instrumentation. Seed 65, tick 3610, Flat16x24, scale 1 and 1280×800 were common to all shots. The original traveler stands one cell to the left or right of each factory-created creature at the same elevation. Each side starts a fresh isolated player at 40 HP. The recording order was grazer, hunter, frog, gecko and Riverwarden. The edit pairs the two directions for each animal in roster order, so the HUD can show a jump in health across cuts.

| Animal | Zone | Creature cell | Weather and water | Strike seed | Hit roll | Penetrations |
| --- | --- | --- | --- | ---: | ---: | ---: |
| Reedback Grazer | Overworld.11.3.0 | 26, 14 | Clear | 2 | 16 | 1 |
| Furrowstalker | Overworld.11.3.0 | 17, 12 | Clear | 2 | 16 | 1 |
| Gin Frog | Overworld.16.8.0 | 36, 6 | Rain | 2 | 16 | 1 |
| Riverwarden | Overworld.16.8.0 | 32, 6 | Rain · shallows | 65 | 14 | 2 |
| Pricklebrow Gecko | Overworld.2.3.0 | 42, 11 | Clear | 2 | 16 | 1 |

The capture calls `CombatSystem.PerformMeleeAttack` once per setup. All ten calls resolved on the normal weapon and damage path. Each produced one directional attack callback and one matching damage callback. The melee impact receipt, actual HP change and combat log agree in both directions. Each run ended at 22 HP. Both isolated roots remained unchanged. The world stayed at tick 3610 and the traveler's energy stayed at 1000 because the setup calls the resolver directly. It does not exercise AI choice or charge a player turn.

The simulation changed from South to the correct West or East on every trigger. Every creature remained the visible owner of its own cell. The submitted attacker sprite, atlas rectangle and transform were unchanged from frame 17 through the traveler's first Idle frame in all ten cases. All horizontal matrix entries remained +1 throughout. The grazer briefly changed from atlas sprite 3334 to 3342 at frame 52 and back at 57, well after recovery and in both directions. No animal had an animated actor view. The tile renderer drew all five. A correct direction in the simulation therefore did not establish a correct screen profile.

## Reproduction and limits

[Per-shot times](Shots.csv) · [Every real-time frame](RealTime.csv) · [Validation](checks.txt) · [Video metadata](real-ffprobe.json) · [Scaled 60 Hz study](AttackRead.mp4)

The lead film retains all 780 consecutive samples across the ten shots. Each shot uses Unity's unscaled timestamps because those drive the traveler's reaction. Loading pauses are cut. The tail of each shot lasts approximately one frame. The decoder recovered every presentation timestamp at 1/60000 s precision. The separate 13-second study assigns the same samples to the fixed 60 Hz scaled clock. The two clocks ran at different rates during readback. Neither recording is a frame-pacing benchmark.

The films are silent. The logs record combat sound receipts, with audio playback unverified. Both directions tested positive damage. These ten shots do not cover misses, blocks, interruptions, vertical or diagonal targets, ordinary hostility, a paid turn or a save round trip. The player logs contain thread-finalization and compute-buffer cleanup warnings at exit. They appeared after the last completed shot.
