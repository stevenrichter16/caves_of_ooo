# W19 Peat Works • A4 source proposal

At native zoom, the scarlet animal should read as a broad, crouched toad. Its mouth should dominate the face and the upturned lip should sit above the grass. The failed field read was a squirrel in the bank.

[Native lineup in estimated light](three-field-simulation-1x.png) · [Labeled source study](Review-simulation.png) · [D5 and A4 at 1×](pair-simulation-1x.png) · [Same at 5×](pair-simulation-5x.png) · [Source timing simulation](source-simulation-60hz.mp4) · [Suggested rows and ink](Alternative.py)

**Informed self-review.** This is a candidate for a matched field test. Only the D5 observation below comes from gameplay. No user approval or production changes.

## Field observation

The [D5 player capture](19.png) and its [metadata](19.txt) show the Peat Works relief at 1280×800, scale 1. The toad is at (28,2), the player at (28,12), tick 3610, facing south with a positive matrix. The D roster places this in Overworld.17.0.0 on seed 65. The 16×24 source origin on screen is (448,88). A [matched crop](../Readback/match-3x.png) places it in the second column.

The same dark ink `#10111d` appears as `#33411e` at source (7,15) and `#060d12` at (15,12). The wine throat at (10,16) appears as `#444223`. Both the inner jaw and the outline lose value separation near the covered flank. This is a measured color difference. The underlying renderer cause was outside this study.

## Recognition

- **A** keeps the oblique body and exposes the near wrist. The straight flank can still suggest an upright mammal.
- **B** has the clearest silhouette gap, but one eye over that long lip can suggest a small dinosaur.
- **C** has the strongest framed mouth. Its symmetry hides which side will bite and the two broad feet make it seem bipedal.
- **A4** borrows the arch, offsets the eye ridges and bends the knee away from the wrist. It keeps the original eye positions and three toe contact points. In grayscale the leading lip has a dark row under it. The covered flank remains subdued, especially when mirrored. The mouth cue is stronger than the species cue.

The [first passes](passes-simulation-5x.png) compare D5, A1, A2 and A3. The [knees](knees-simulation-5x.png) compare A3 through A6. Each sheet shows source, synthetic bank, synthetic west view, synthetic grayscale and solid mask. The first-pass smooth edge and angled hand gave way to A4’s stronger bend and paired eyes.

[Source counts](pair-metrics.json) give 196 opaque pixels for A4 against 188 for D5. Both are single four-connected components, bounds (0,8,16,23) with an exclusive maximum, center pivot, 16 pixels per unit and baseline 22. The lightest Peat Works ink drops from 12 pixels to 10. In the fixed rectangle x6–13, y14–17, dark mouth inks occupy 29 of 32 pixels against 18 for D5. No new palette colors.

[Estimated values](field-estimates.json) use measured RGB samples from occupied D5 coordinates. The script estimates the local exposure between covered and free colors, then draws a synthetic bank. It does not reproduce the renderer, overlays, weather or screen. At x12, the y19-to-y20 lip boundary rises from an estimated 51 to 90 luma units on a 0–255 scale. The west-facing result and newly occupied positions are extrapolations. The D5 fitting error is in-sample and does not verify a new pose.

## Attack continuity

[Ten cels at 1×](chosen-simulation-1x.png) · [Ten cels at 4×](chosen-simulation-4x.png) · [Mask comparison](chosen-metrics.json) · [Phase log](source-simulation-timing.csv)

The sheets show rest, then cels 0 through 9 in atlas order. Each pair has D5 above A4, first in source colors and then on the simulated bank. In [Alternative.py](Alternative.py), `MARSH_ROWS` and `MARSH_MARKS` are the static pose. `marsh_ink(cels, rest, COLORS[1])` is scoped to the Peat Works take 0. The strike palette’s `g` and `s` correspond to the regional body’s `y` and `g`.

- Contact cels 0, 1, 7, 8 and 9 shift attention from the shoulder glints to the lower lip. The mouth tip stays on its original coordinates.
- Cels 2, 3, 5 and 6 shorten the stacked eye highlights and fill the old lower pupil with orange cheek. The [eye variants](eye-simulation-4x.png) compare this against longer pale or dark bars.
- Cel 4 takes the A4 body and places the moving glint on y19. The old y20 stripe would overwrite the new chin. Two gold toes at (2,22) and (8,22) stay in the same source coordinates across all ten cels.

The proposal changes 6–13 color pixels per cel compared with simply passing A4 into the D5 generator. Against D5 the nine moving alpha masks are identical. The settle changes 20 mask pixels to match A4. The brown body, non-attack behaviors and gameplay were outside scope.

The silent source simulation uses 600 samples in ten seconds. It steps through E, W, NE, NW, SE, SW, N, S and both reflected vertical cases. Each second includes 18 rest samples, 18 attack samples in five phases (4, 3, 3, 4, 4) and 24 rest samples. It follows the existing 60, 106, 160, 222 and 300 ms boundaries with 60 Hz sampling. These are planned samples. No game frame pacing was measured.

**Unverified.** A real player retest must check recognition on the same bank and the actual contact, miss, release, overlap and interaction outline. Vertical and diagonal motions translate the whole actor by up to 11 screen pixels at scale 1. A stable source toe does not establish that it stays planted on screen.

## Editable reference

[Proposed rows and exact paint changes](Alternative.py) and [D5 jaw generator](maw_d5.py) accompany these studies. The game still uses D5. Compare both banks in [the actual player](../../Comparison/Neighbors.png) before choosing a new variant.
