# W11 and W12 · Attack source study

[Timed strikes](Pick.apng) · [Vertical trials](Steep.apng) · [Three takes](Study.apng) · [First look at 1×](First.png) · [Ink, silhouettes and values](Values.png) · [All cels](Active.png) · [Direction samples](Angles.png) · [Source over recorded ground](Grounded.png)

These are native source projections and informed self-review. Unity playback, player movement, lighting, the live outline, damage, saves and frame times require the coordinator’s separate verification. No user approval is implied.

At normal zoom the lifted, quick green Viper must bite with the head and leave the taper planted. The Sari Snake should hold a wider pit and a heavier jaw above a low shelf. Its brow and planted loop distinguish it from the slender Viper and Wardline. The first two Viper fang results occur in one action in the west control. Draw one bite and let the simulation show the actual effect. The Sari control has one body attack.

## Choice and revisions

Rows follow Viper, Viper Field, Viper Field Night, Sari Snake and Sari Snake Field. The study presents takes 0, 1 and 2 consecutively per body. The horizontal loops show west hit, east hit, west miss and east miss. Steep alternates hits and misses for northwest, north, south and southwest. The 450 ms rest separates repetitions. The five exposures last 60, 46, 54, 62 and 78 ms.

| Subject | Take 0, proposed | Take 1 | Take 2 |
| --- | --- | --- | --- |
| Viper | The hook springs high on release. The lit underside and open jaw stay separate longest. | Raising the low cast helped the wrist contact. The cheek still approaches the near loop. | Straightening the thrust improved the travel line. The face tips up and the throat flattens against the coil. |
| Sari Snake | The clamp leaves air between the heavy brow and broad ground contact. The lip closes before the head settles. | The lowered arch still competes with the face during the downward drag. | The rising snap clears the shelf. The high recovery makes the pit viper look too light. |

The first broad jaw hid up to 23 pixels behind the pack in the two field controls. Moving the brow back and narrowing the tooth restored the exposed mouth. The next pass grouped the underside, darkened the seam below the face and removed black breaks across the throat. A final bend through the diagonal opening cleared adjacent residents. The short downward reach initially merged with its support. Moving the compressed turn behind the right shoulder exposed ground under the tooth. The plain olive Viper remains the weakest against matching colors.

## Playback and checks

Use [coils.py](coils.py) with a 16×24 resident pasted at (8,4) in a clear 32×32 RGBA image. Take 0 has 20 cels per form. All body colors come from the resident. The night and daylight field Vipers share alpha. No idle, standing drawing or gameplay state changes here. The right-facing rests are common Viper and Sari Snake Field. Use 12 in place of 4 to turn through front on an opposite attack.

| Lane | Landed | Missed | Offset at impact only |
| --- | --- | --- | --- |
| W, E | 0 1 2 3 4 | 5 6 13 3 4 | W zero. E −1 horizontally on 0 and 1 for the unreflected pack in the control. |
| N | 7 9 2 3 4 | 14 15 13 3 4 | (0, −3) |
| NW, NE | 10 9 2 3 4 | 14 15 13 3 4 | (0, −4) |
| S | 8 18 2 3 4 | 16 17 13 3 4 | (0, +3) |
| SW, SE | 11 19 2 3 4 | 16 17 13 3 4 | (0, +4) |

[Cels](Cels.csv) records 300 source drawings. All 210 earlier cels match their hashes. All 90 additions fit x8–23 and y4–25. Every cel passed binary alpha, one eight-connected body and clear outer border checks. [Clear](Clear.csv) checks all 1,200 proposed direction and phase placements across the three takes with the coordinator’s neighboring masks. No neighboring body overlaps. The first three miss exposures cleared the traveler and the two-pixel marker margin. At take 0 the unflipped Hurt control overlaps 2–10 pixels at onset. A reflected Opening traveler can lose the east touch with a fixed −1 offset. Apply it only on the pack side or use zero on both sides. [Contacts](Contacts.csv) and the direction plates use left-facing vertical poses as a source comparison. Clear uses the original side on verticals. A source overlap alone cannot establish visible impact.

[Olive study](Contrast.png) pairs the original ink above [olive.py](olive.py) on each [sampled patch](Ground.csv). Keep this variant separate. The sand edge median rose from 56.0 to 80.9, while the night patch fell from 42.3 to 26.2. [Measurements](Contrast.csv) use the absolute difference of Rec. 709 luma across each four-neighbor foreground edge in phases 0–2 before traveler occlusion. These flat swatches omit the game’s rim, shading and moving weather. Only the first patch comes from the common Viper control.

These are the original studies before the later Viper palette correction. See the [review sequence](../README.md).
