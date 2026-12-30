# W15 · Two focused corrections

At 1× the player should see a planted frog drum its feet against the floor, then distinguish a hand wiping the hip from a hand washing the face.

[1× neutral replay](Neutral-1x.gif) · [Labeled comparison at 12 Hz](Comparison.mp4) · [Matched 1× frames](Matched-Native.png) · [All four alternatives](Alternatives-Native.png) · [Face wash control](FaceWash-Native.png) · [Source checks](audit.json)

**Recommendation.** I favor C3, the rightmost column. The top three rows compare Knee drum, the lower three Oil rub. Each set runs from Sodden day through common to Sodden night. The GIF preserves the exact neutral RGB values over three seconds. The film runs two cycles with a larger duplicate beside each 1× view. The matched still pairs C2 above C3.

## Knee drum

[Day](Day-Drum.png) · [Common](Frog-Drum.png) · [Night](Night-Drum.png) · [Knee and pad shapes](DayKnee-2.png)

Holding the existing pad down for two frames makes the beat easier to catch but removes the recoil. A higher knee and one-frame contact put the emphasis on the lift. C3 folds the bright web up to row 17, angles the knee, flattens the pad at row 22 for two frames, then lifts it one row on release. The beat starts stay at 11, 16, 22 and 27. The first 15 rows stay still throughout. Both front feet remain planted.

## Oil rub

[Day](Day-Oil.png) · [Common](Frog-Oil.png) · [Night](Night-Oil.png) · [Hand edges](DayPalm-2.png)

The late streak alone leaves the hand merged with the hip at the top. Darkening the outer edge alone leaves a bright stationary spot. C3 follows the inside edge of the raised hand with a two-pixel seam and dims the thigh. The oil shows at 16–17 and 25–26 as the fingers finish each stroke. Changes stay within x0–5 and y16–19. At the two low points, the oil and finger lumas are 160.8 and 224.6 in daylight, 153.4 and 213.4 on the common body, 149.9 and 215.2 at night. These are source values on an 8-bit Rec. 709 scale. The wet stroke may still suggest grooming.

## Checks

This isolated trial branched from the C2 generator. It covers only the drum and palm. The integrated C3 build also adjusts the bill and the tongue for separate reasons. All 1,224 control frames match C2 byte for byte, including the dry magpie. Of 1,440 frames, 123 changed. Every pose fits the existing cell, forms one connected opaque figure under eight-neighbor adjacency and keeps at least three opaque support pixels fixed on row 22. The six affected strips have 15–16 distinct poses. The Sodden day and night masks agree at every changed strip frame. The GIF matched the 36 source poses at their assigned exposures and the 12 Hz film decoded successfully.

This is an informed review of source poses. Gameplay lighting, rain, independent recognition at speed and final approval remain separate checks.
