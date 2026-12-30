# Batch A · Independent native check

Compared A14 `e9de244d3` with A13 `79e8bd43e`. This was an informed review. Coordinates start at the unpadded body's upper left. Poses start at 0 and run at 12 Hz.

## Scope

Both exports match all 40 committed PNGs byte for byte. All 150 gestures keep their order, names and holds. Palettes and import settings match. Of the original 100 gestures, 88 are pixel-identical. All 50 C gestures, all regional sheets and the other eight compact rows are unchanged.

| Changed drawing | Poses | Changed RGBA pixels |
| --- | ---: | ---: |
| W02 Dig for grubs, 5–23 | 19 | 1,530 |
| W02 Wash behind the ears, 2–33 | 32 | 2,168 |
| W05 all ten gestures | 360 | 19,021 |
| W05 compact lure and stalk | 72 | 1,978 + 1,886 |
| W05 standing body | 1 | 69 |

Across 9,000 regular and 360 compact poses every row starts and ends at rest. The compact rows fit the centered 16×24 cell. None of the 483 changed animation poses touches the edge of its 32×32 slice. Another 122 poses already touched an edge in A13. This does not establish whether their effects clip.

## What the movement shows

- **W02.** On 7, 12 and 17 the paw plants at y15. Its pale tip at (14,14) rakes four pixels left. The eye stays at (11,7) through 7–22. The wash reaches the ear on 11–12, 19–20 and 27–28 with the eye shut. Dark support pixels at x5, 11 and 12 on y15 persist in all 72 poses, up from 26. The moving paw covers the first dirt on 8. One grain shows on 9, none on 10 and three on 11. Check the first scoop in crop cover.
- **W05.** At compact peaks 11 and 20 the tip sits one pixel lower than in A13, reopening (4,14). The gnat shifts right one pixel only on 20. Both lure strips keep the gnat separate on 2–32. All 5,184 ordered compact pairs retain a clear pixel, including diagonals. Both beetle approaches hold clear through 16, touch on 17, reach the lip on 21 and clear on 22. The shed skin hangs by a diagonal on 25 and releases on 26.

## Player evidence

The existing 1280×800 captures have 1,800 ordered steps per build at tick 3610. In A14 the Field hunter’s pale toe exceeds its adjoining outline by 168–176 luma levels in Dig and 154–177 in Wash. In the first crowded Stump cycle the compact tip reads 176 against 106 in the gap above it at both peaks. On the hazier repeat of 20 that narrows to 177 against 138. Values use 0–255 weighted RGB with Rec. 709 coefficients.

Only three Python generators and four PNGs changed outside documentation. This check covers source and recorded pixels. Save behavior, interruptions and frame pacing require separate tests.
