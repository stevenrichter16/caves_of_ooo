# Batch C · Independent source check

Compared C4 `79e8bd43e` with C3 `048695a840` and pre-C `3604e522c`. Coordinates start at top left. Frames start at zero at 12 Hz.

## Informed recognition at 1×

- The heavy Sari faces left. The gap under its jaw at x3–7 grew from two rows to four. Its opaque silhouette differs from Wardline by 83 pixels, up from 76 in C3 and two pre-C.
- Oil rub lifts the frog’s left foreweb twice. In Knee drum both forefeet stay planted as hind pads land left, right, left, right at frames 11, 16, 22 and 27. Each contact lasts three frames on all variants.
- Scorpion knees brighten rear to front with the right side one frame behind. Claws stay still. At frames 10–12 the tail root and next knee obscure the right rear spread. Isolating that leg reveals one pixel identical to rest. Retest beside the traveler.

## Pixel checks

Both clean `verify.py` exports matched 40 textures, 9,000 regular frames and 360 compact frames. All 27 pre-C wildlife PNGs, metadata, original source atlases and first 100 gesture names and order are unchanged. Compared with pre-C, standing cells changed by 189 pixels for Sari, 185 for Magpie and 280 for Scorpion’s first cel. Seven other rests match.

| C4 minus C3 | Frames changed | RGBA pixels changed |
| --- | ---: | ---: |
| Sari native, all ten rows | 177 | 15,966 |
| Scorpion, Knee ripple | 29 | 1,396 |
| Reedfrog, Oil rub and Knee drum | 52 | 999 + 655 |
| Marsh frog, each day and night sheet | 52 | 1,108 + 825 |
| Sari standing body | 1 | 105 |

All 362 changed animation frames have one connected opaque silhouette including diagonals. All 3,600 C frames fit the centered 16×24 cell. Native cells and independently reconstructed C# portraits matched frames 0, 1, 34 and 35 of every row on all ten sheets. Both regional pairs have identical day/night alpha and close cleanly at all 19 intermediate light steps.

## Runtime scope

The red eye and lid at x6 moved from y11–12 to y9–10. Both pixels receive the existing 0.19 summit cloud multiplier. The mask follows the visible current blueprint, including alternate art. Shader edits are comments only.

C4 adds no atlas or per-pose mask upload. Since pre-C, two optional twilight pages add 1.41 MiB each in raw RGBA32 plus cached slices. No simulation or save code changed. Playback only reads `WildlifeStudy`. Manually set keys serialize until removed. Unity gameplay, saves and profiling were outside this source check.
