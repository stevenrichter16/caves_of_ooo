# Wildlife at 3× detail

[Watch the comparison](Wildlife-3x.mp4) · [Compare all ten loops at once](Wildlife-3x-Grid.mp4) · [Original field guide](Wildlife.md)

The original animal stands to the left of the traveler. Its redrawn counterpart stands to the right. Both are in the same scene at the same instant, three cells from the player. Look for the bird finding its footing between the grazer’s reeds, and the froglets climbing over their parent’s eyelids.

![The Passenger and Brood Scramble at the original and experimental resolutions](Wildlife-3x.gif)

| Reedback Grazer · The Spread | Gin Frog · The Sodden |
| --- | --- |
| 0:00 · Clover Tug | 0:30 · Gnat Catch |
| 0:03 · Scratch the Cheek | 0:33 · Brood Scramble |
| 0:06 · Swat a Fly | 0:36 · Throat Drums |
| 0:09 · The Passenger | 0:39 · Eye Wash |
| 0:12 · Spring Heel | 0:42 · Spring and Land |
| 0:15 · Fold for a Nap | 0:45 · Sleepy Pile |
| 0:18 · Seed Shower | 0:48 · Flick a Leech |
| 0:21 · A Vole Underfoot | 0:51 · Midge Cloud |
| 0:24 · Nose to Nose | 0:54 · Dew Drop |
| 0:27 · Foreleg Stretch | 0:57 · Side Shuffle |

## Try it in Unity

Open **Tools → Caves of Ooo → Art → Wildlife Resolution Study**. Pick an animal and action, pause to scrub the frames or use half speed. Turn on **Preview 3× idles in Play Mode** to see the new resting poses and gestures in the world. Closing the window ends the preview.

The experiment leaves ordinary play at its original resolution. It covers these two animals at rest and during their ten idle performances. Movement, injuries, combat and other reactions retain their existing art and priority. The study shares one new sheet per animal across lighting variants. Each original regional sheet remains available.

For individual actors, set the integer property `WildlifeDetail` to 3 for the study or 1 to pin the original. Zero follows the preview setting. `WildlifeStudy` selects a loop from 1 through 10. Use 11 for the full sequence or 0 for the ordinary pauses between performances.

## Frame and capture notes

Each 96 × 96 frame includes transparent space for movement. At 48 pixels per world unit it covers the same area as a 32 × 32 frame at 16 pixels per unit. The detail grid has three times the samples on each axis and nine times the total pixel capacity. Each loop uses 36 frames at 12 frames per second and returns to the same drawing.

The silent comparison uses Unity Play Mode in a separate save with seed 65. The traveler stands at 15,14 in `11.3.0` and 39,7 in `16.8.0`. Both animals perform at world tick 3610. The footage uses a close camera and integer enlargement so you can see individual pixels. The grid repeats each action twice.

To regenerate the point-filtered atlases from the repository root with Pillow installed, run `python3 -B Tools/Live16x24/Wildlife/build_detail.py`. Add an output directory to export a copy plus individual 18 × 2 sheets. Read each sheet left to right, top row first.
