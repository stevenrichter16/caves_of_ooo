# W11 and W12 · Serpent source study

[Play all twenty gestures at 12 frames per second](Source.mp4) · [Compare three lead performances per animal](Trials.mp4) · [See the corrections](Corrections.png)

These clips show the source drawings. The batch report covers Unity playback. This is informed self-review. The user retains creative approval.

## First read

[Resting lineup at 1×](First.png) · [Fifty unlabeled poses at 1×](Unlabeled.png) · [Labeled controls, silhouettes and grayscale](Bodies.png)

The viper should lift a narrow neck and sample the air without suggesting a bite. The sari-snake should settle its heavy wedge of a head on the coils. The pale jaw and red slit distinguish the head from the dull taper even when the two touch.

The original tepui sari and Wardline share a glyph. Their resting silhouettes differ at just two of 384 native pixels, at (4,16) and (4,17) from the upper left. The old sari looks like an upright stump beside the traveler on pink stone. The candidate differs from Wardline at 71 pixels. Its open arch gives the jaw a clear lower edge. A separate body keeps both legacy actor sheets intact. The North Works viper keeps its original four colors at rest. Its muted olive outline is the hardest of the five to see against green.

## Drawing the pit viper

[Six outlines at 1×](Sketches.png) · [Three developed shapes and four passes](Design.png)

The blueprint describes a heavy, stationary pit viper the color of wet stone. No rattle or flight belongs in its idle. The centered mask hid the neck. The ledge left little room under the lip. The hook kept the most open air. The next passes widened that opening, separated the lip from the throat and extended the jaw. A chipped brow sits above the final two-pixel red slit at x6, y11–12. The art library's R01 guided open ground around the face. The concept board suggested the suspended wedge, compressed bask and pale brow. The production cels are hand-authored at native size.

## Motion trials

[Two cycles with the first and revised blocks](Trials.mp4) · [Contact poses](Trials.png)

| Animal | First block | Revision and decision |
| --- | --- | --- |
| Viper | Low cast put the fork against the scales. | Lift the snout mid-sample. The narrow air gap still makes it the least legible. |
| Viper | Two equal lifts felt like repeated bobbing. | Shorten the second arc and change the tongue angle. Two whole lifts still compete with the fork. |
| Viper | Single lift made the moving tip easy to find. | Keep one high return arc, separate the two tastes and let the tip unfold from the lip. Selected. |
| Sari | All down settled every mass together. | Delay the tail. The even collapse still reads as a crouch. |
| Sari | Tail leads pulled attention off the eye. | Reduce the curl and stop at three-quarter view. Reserve a larger tuck for Under the chin. |
| Sari | Belly leads made the support clear, but the shoulder stuck up like a second tip. | Fold it horizontally behind the crown. Let the belly broaden before the jaw rests. Selected. |

## Action guide

[Viper frames](Viper.png) · [Sari frames](Sari.png) · [Exact onset and return for each sheet](Timing.csv)

The two animals play side by side. Each row lasts three seconds. Frames count from zero within each row.

| Row | Viper | Sari-snake |
| --- | --- | --- |
| 01 | Taste the breeze. A short compression launches one neck lift. The fork opens at 13 and again at 20. | Stone bask. The belly spreads by 11 and the jaw settles by 17. |
| 02 | Bank patrol. Check low at 10, then scan across at 23. | Mantle the jaw. Draw the head back and open the lower jaw at 15. |
| 03 | Thread the loop. Fold under the near edge at 15–20, leaving the far arch visible. | Pit sweep. Hold both eyes forward at 11–16 and turn down the slope. |
| 04 | Chin on coil. Raise a support at 8 before lowering the cheek at 17. | Lift the far coil. Roll one rear arch up at 14 while the front stays planted. |
| 05 | Reed sway. The ribs change direction at 6, 15 and 24. The crown follows. | Under the chin. Lift the jaw at 12 to make room for a single tuck at 16. |
| 06 | Hook the tail. The taper unfolds into a hook at 17 clear of the head. | Litter test. Brace at 5 and lower the nose for a single fork at 16–19. |
| 07 | Dust the jaw. Scrub the raised turn twice at 13 and 21. | Scale rub. The high loop yields under the cheek at 14 and 22. |
| 08 | Look behind. The second profile holds from 14 to 22. | Slope watch. The neck extends before the face turns forward at 18. |
| 09 | Belly wave. Pressure passes through the rear loop at 8, front at 13 and tip at 22. | Tighten the knot. Hide the taper at 10 and close the outside turn at 15. |
| 10 | High watch. The jaw stays closed at full reach from 16 to 22. | Long exhale. Volume passes from the throat at 9 to the ground coil at 21. |

## Checks

[Matched frames](Corrections.png) · [Decoded pixel hashes and shared contact columns](Proof.json)

The first Thread the loop buried too much of the east-bank viper. Keeping its back arch visible raised its smallest opaque silhouette from 95 to 130 pixels. The field sari's two raised columns now read as one far loop. Its fork opens above the belly during Litter test. The tiny fork against red scales remains a demanding gameplay check.

All five regenerated sheets matched the installed RGBA pixels. All 1,800 frames fit x8–23 and y4–27 of a centered 32 × 32 slice. Each opaque animal stays connected, counting diagonal neighbors. At least five shared contact pixels stay on native row 22 through each full set. The two viper field palettes have identical alpha. The resting field sari matches the independent reconstruction of PeatWorksFigures.Bands. All 100 endpoints match their resting body exactly. Each action has 12–28 distinct cels.

Recognition and technical integration need separate judgments. This source check does not verify live outlines, weather, interruptions, save isolation or frame time.
