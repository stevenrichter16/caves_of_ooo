# W15 · Reading the hands and feet in rain

At 1× the front web should rise clear of the body and drag down the thigh. In a separate idle the two hind pads should alternate above two steady front feet. A vertical head bob can conceal either movement.

[Native replay](Neutral-1x.gif) · [Labeled 12 Hz comparison](Comparison.mp4) · [Matched 1× sequences](Matched-Native.png) · [Sampled marsh at 1×](Marsh-1x.png) · [Marsh and silhouettes](Marsh.png)

**Recommendation.** Use C4 for both gestures. The fourth column in the two replays is C4. The first is C3. Knee drum occupies the upper three rows, Oil rub the lower three. Each set shows Sodden day, common and Sodden night. The native replay preserves the neutral RGB values and all 36 exposures over three seconds. The labeled replay shows two cycles with a larger duplicate beside each 1× view.

## Oil rub

[Day](Day-Last.png) · [Common](Frog-Last.png) · [Night](Night-Last.png) · [Matched face wash control](FaceWash-Native.png)

In C3 the moving web rarely left the outline of the flank, and the rising head suggested a breath. I held the eyes level, folded the knee under the cheek and kept the rear toes planted. At the two crests, column 2 is open across rows 15–17 while the outer fingers reach column 0. The black inside edge turns with the web as it presses into the leg. The oil stays below the eyes.

One broad sweep gives the arm a strong arc but holds the raised pose long enough to resemble a wave. Two equal sweeps return so quickly that the recoil competes with the rub. I favor the long first stroke and shorter second pass. The fingertips climb to row 15 at frames 10–12 and slide to row 20 by 17–18. The shorter stroke begins on row 16 at 21–22 and reaches row 19 on 25–26. The eyes remain level above the hand. I verified a continuous edge-connected path from the outer fingertips to the shoulder throughout frames 6–28 on each body.

## Knee drum

[Day](Day-Knee.png) · [Common](Frog-Knee.png) · [Night](Night-Knee.png) · [All trial sequences](Alternatives-Native.png)

I compared C3 against a recessed support, a higher fold and a longer hold. The still plates put the selected high fold on row three. The replay puts it in column four. It leaves a three-by-four area of clear ground or cast shadow below the raised pad. The opposite leg draws under the cheek. Each flat pad stays down for a quarter second. The left lands on frames 11–13 and 22–24, the right on 16–18 and 27–29. The next knee rises during the last grounded frame. Rows 0–14 and both planted front feet are identical to rest.

## Source and verification

The C3 reference was copied directly from the pilot wildlife generator. Its output matched all 1,440 source atlas frames across the four bodies. Both changes together affect 156 frames. The dry magpie and all eight other frog actions, including the revised tongue, remain byte-identical. Each changed pose stays in the same 16×24 cell, preserves one connected opaque shape under eight-neighbor adjacency and keeps at least three fixed opaque support pixels on row 22. Frames 0, 1, 34 and 35 match rest. The Sodden palettes match in alpha throughout.

The two changes are together in the [production generator](../../../../../../../Tools/Live16x24/Wildlife/shore.py). See the audits for [Oil rub](oil.json), [Knee drum](knee.json) and [both gestures](both.json).

[Marsh sequence](Marsh-Sequence.png) uses one unoccupied patch from the C3 field capture. Each source shade takes the median displayed color of its matching C3 frog pixels. The comparison is an estimate with a static background. I reviewed the source poses and silhouettes and verified the decoded movies. Independent recognition, moving rain, cloud shadows, nearby actors and actual C4 gameplay remain outside this study. The hand can still suggest ordinary grooming. The interpretation of oil depends on the creature’s existing lore.
