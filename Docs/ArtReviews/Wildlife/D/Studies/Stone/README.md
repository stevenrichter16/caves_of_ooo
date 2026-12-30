# Stone and cloud · Replay proposals for W17 and W18

[Native lineup](Lineup.png) · [Shapes and simulated light](Study.png) · [Attack frames](Attack.png) · [Editable drawings](stone.py) · [Two replay candidates](Selected.json)

At ordinary zoom, the Sentinel should point one gold eye toward the bite above a low, trailing tail. The Singer should have a frog’s wide mouth, a raised throat and a folded W across its back.

**Informed source critique.** I saw the intended identities and D5 feedback before comparing the studies. The first row of the lineup uses the unlit source. The next two use an approximate dim brick and pale cloud. The columns are F3, K1, F1, D5 Sentinel, F2, K3, D5 Singer and K2. All six alternatives are handmade on the original 16 × 16 grid with the D5 palettes. The lighting is schematic. Neither study represents a Unity capture or a user approval.

## What changed

| Subject | Why try this shape | Remaining uncertainty |
| --- | --- | --- |
| **K1 · Sentinel** | The two parallel forelegs on D5 suggested an insect. Hide the far leg behind the near, flatten the back and widen the yellow eye to two pixels above an amber pixel. Preserve a two-pixel opening between the feet. K2’s sloping tail crowds the rear leg. K3’s upright neck competes with the tail for attention. | The tail still fades against the pale cloud simulation. The raised head on withdrawal is close to the old pose. Check that the bite remains legible against the door. |
| **F2 · Singer** | Offset the far eye one row to break the paired ear shape. A 5 × 4 dark W sits across the brown back, above the rear web and separate from the throat. The mark persists at horizontal contact and contracts to three rows under compression. F1 can look like a bird. F3 keeps the twin eye humps and leaves less contrast below the W. | At 1× the dark fold can still look like stripes. Cloud mutes the throat and the far pupil. Recheck the high shot where the eyes separate. |

## Contact and release

The ten drawings follow the D5 slot order. The source body is centered at (8, 8), inside a 32 × 32 frame centered at (16, 16), with 16 pixels per unit. Coordinates begin at the upper left. The Sentinel’s rear heel at (12, 22) and the Singer’s rear web at (10, 21) remain occupied in every frame.

| Source check against D5 | Sentinel | Singer |
| --- | --- | --- |
| Occupied pixels at rest | 93, previously 100 | 147, previously 148 |
| Rightmost occupied column at contact, then compression | 27, then 26 | 27, then 27 |
| Rightmost occupied column on a miss, then withdrawal | 22, then 23 | 22, then 21 |
| Slot 4 compared with its own standing pose | Six changed pixels at the tail | One changed pixel at the throat |

Both candidates preserve every color and alpha value at the leading column of the horizontal hit, compression, high strike, low strike and high return. No slot except settling adds opaque pixels at x ≥ 22 relative to D5. This is a local frame test. The traveler, camera, interaction rim, actor offsets and timing were absent. Verify those separately. The right view supplies the source and leaves mirroring to existing playback.

## Rebuild and replay

Use the D5 source at `1c3007a6c`. In the study directory run `WILD_SRC=/path/to/D5/Tools/Live16x24/Wildlife/Profiles python3 -B stone.py` with Pillow and the standard macOS Arial and Georgia fonts. This recreates the three sheets and the two candidates. The program checks landmarks, palette samples, binary alpha, connected opaque regions, support, leading pixels and lossless conversion to editable row spans.

In `Selected.json`, K1 uses the Sentinel’s palette, support row 14 and bounds (0, 5, 16, 15). Its hidden foreleg needs no separate point. F2 uses support row 13 and bounds (0, 2, 16, 14). Use the supplied F2 samples in the Singer’s attack palette lookup. Each strike is a top row and the same horizontal span syntax as `throat._pose`. Keep the other takes separate.

Compare the seed 65 Stump captures in `Docs/ArtReviews/Wildlife/D/Comparison/Residents.png` and `Neighbors.png`, including the Sentinel at (65, 8). Repeat the door and cloud views with both travelers’ approaches. Check the first visible frame, the overshoot and the last transition beside the interaction outline. Gameplay, independent recognition, timing and performance remain unverified for this study.

## Separate first reading

A second reader knew the roster from the required documents but had no column key. All four green figures read as lizards. The raised neck in K3 was the strongest directional cue. K1 was read as a raised head over a trailing tail. For the gold animal, the existing D5 front-facing pose was immediately recognizable as a frog on this neutral lineup. F2 was the clearest toad seen from the side. F3 looked like a crab, F1 like a generic crouching animal. Keep the original as a control. The appearance of ears on a cloudy summit is the reason for replaying F2.
