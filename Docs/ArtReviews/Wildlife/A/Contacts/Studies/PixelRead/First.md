# Independent pixel-art reading, 2026-12-30

At normal zoom I need to see which animal moves, which way it strikes and which part reaches the other space. A raised limb or jaw should stay legible through the first return.

The required project documents identified the cast and general attack context before review. The candidates and specific movements were unkeyed. This is an independent, informed source review. I examined decoded frames of [1.mp4](../First/NoKey/1.mp4) at native size first, then the 2× half and [native](../First/NoKey/2.png), [silhouette](../First/NoKey/3.png) and [enlarged](../First/NoKey/4.png) stills. The film was frame-sampled with local FFmpeg. Real-time perception and actual gameplay remain separate checks. No source files, candidate keys or other critiques were used. No approval is implied.

## First impressions

Rows run from the top. Alternatives 1, 2 and 3 run from left to right. Each occupies six cells on the native color strip.

| Row | What I saw | Strongest | Uncertainty at 1× |
| --- | --- | --- | --- |
| 1 | Blue crested lizard or little dragon snaps left. | 1 | The open jaw and two upright points give the head a direction. The low third alternative becomes a blue dart. The small frontal motion could be a flinch. |
| 2 | White-muzzled fox springs and bites. | 3 for a pounce, 1 for a bite | The raised belly and hind legs make 3 feel airborne. The pale lower jaw briefly reads like a reaching paw. In 1 the open mouth is clearer and the foot stays lower. |
| 3 | Bristly goat or small boar drives its lowered nose left. | 1 | The inclined back leads into the lowered nose. I cannot tell if a tusk or the muzzle hits. In 2 the higher chin suggests a call. |
| 4 | Crocodile opens and shuts its jaws. | 2 | Two horizontal tooth rows frame a dark pink mouth. The angled third alternative looks more like a shove. |
| 5 | Front-facing frog sweeps a yellow webbed hand toward the left. | 3 | The raised arc and open space under the wrist help. 1 could be a yellow object or tongue beside the cheek. 2 looks like a crouch. The end-on motion folds into the chest. |

My main uncertainty across the five was the end-on strike. In silhouette the reptile's crests, fox's raised tail, grazer's high back and crocodile's jaw gap separate their side views. The frog's hand becomes part of the torso in several other angles. A player would need the colored fingers and a strip of clear background beside the face to read that gesture.

## Details and checks for play

On the native sheet I measured a 44 × 42 display tile for each cell. Coordinates below are zero-based within those tiles. Luma uses 0.2126 R + 0.7152 G + 0.0722 B on the displayed 8-bit RGB channels. These are local value comparisons on the provided sheet. Measurements describe the displayed images only.

1. **Lizard.** All three first cells reach x=9. The first column's open crest rises to y=12 and the third's only to y=17. The maroon mouth has luma 70 against a background of 71, so the notch between the upper and lower jaw carries the snap. Check the rim against a neighbor before altering the hue. If the rim seals the notch, keep it out of that opening.
2. **Fox.** Column 3's lowest pixel moves from y=26 in the first cell to y=28 in the second. Column 1 already reaches y=28 in both. On closer examination, the two pale bars are jaws. The muzzle stays legible longer than the dark legs. Test the lower bar against the target's sleeve. If the leg seems to be hitting, compare column 1 with the same target position.
3. **Grazer.** Column 1 keeps the hoof baseline at y=30 and leads with a broad muzzle at x=9, one pixel further left than 2 or 3. Test the nose against the moving target before increasing reach. The support leg under the chin darkens into the chest. If that looks like a second jaw, open a one-pixel gap below the chin and retest the following pose as well.
4. **Crocodile.** Column 2 opens with its left edge at x=10. Both alternatives reach x=9. Check the first and last held poses against a solid target, since the most legible bite sacrifices a pixel of apparent reach. Preserve the space between the two rows of teeth if the jaw needs to advance.
5. **Frog.** In 3, the highest fingertip drops from y=18 to y=23, from above the mouth to the level of the mouth seam. It is easier to trace that arc than the lower extension in 1. If a limb disappears under the target, try bringing the elbow outside the cheek by one pixel and keep the green wrist connected to the web. Preserve the frontal rest and eye spacing.

Cells 5 and 6 for rows 4 and 5 are each pixel-identical across all three columns. A different selected column alone cannot resolve ambiguity in those particular views. Check their contact poses against the real target before revising artwork.

The 60 fps comparison film changes from rest at frame 12 (200 ms). Its next pose begins at 16 (267 ms), followed by two return changes at 19 and 22, then rest at 26 (433 ms). The second view starts at 57 (950 ms) and returns to rest at 71 (1183 ms). The sequence repeats after 90 frames. These are comparison-film intervals only. Timing against gameplay input, hit confirmation, damage, actor silhouettes under weather, outline behavior and cleanup are unverified.
