# Magpie · Matching the stun and counter

[Native samples](Return.png) · [3× inspection](Return-close.png) · [Sample lookup](Return.csv) · [Every frame](Status.csv)

The **upper row** shows the control. The **lower row** shows the candidate. Follow columns 7–9 to see the stun end. The letter persists in the control. The candidate bird keeps its outline, then its pale feathers return.

Both travelers punch east and wait three times. The bird loses 2 HP, misses two turns to stun and counters on tick 3640. The traveler loses 2 HP in each take. The control counter rolls 15. The candidate rolls a critical 20. Both scenes are dry. The bird owns its visible cell throughout.

## When the color clears

The samples below come from the candidate. Zero marks the removal message. The recorded RGB pixel is at (283,479), with the origin at the top left of the full 1280 × 800 picture. These values come from the lossless source before film compression.

| Column | Sample | Moment | RGB | Cyan pixels |
| --- | --- | --- | --- | --- |
| 1 | 13 | Before the punch | 190, 214, 170 | 0 |
| 5 | 60 | Held contact ends | 0, 214, 172 | 26 |
| 7 | 78 | Removal message | 0, 216, 175 | 26 |
| 8 | 79 | +33.292 ms | 0, 216, 175 | 26 |
| 9 | 80 | +49.915 ms | 191, 215, 173 | 0 |
| 10 | 101 | Before the counter | 191, 215, 173 | 0 |
| 16 | 119 | Back at rest | 191, 215, 173 | 0 |

The candidate resolves to `wild_magpie` before the punch, after held contact on samples 60–101 and again after the counter. The first sample with ordinary color follows the message by 49.915 ms and precedes the counter by 383.485 ms. There is no glyph fallback in 149 samples. The control uses `Live16x24 World Glyph Fallback` on samples 51–92. On sample 93 the control bird returns with a cyan tint that lasts through sample 139.

The count uses red below 16, green above 140 and blue above 120 in the 16 × 24 cell on a 0–255 scale. This describes the captured light and location. The status table records ownership, the submitted tile, the texture and the measured color. Its release time uses the removal message in each shot.

## The text above the bird

[Wider view at 1×](Label.png) · [Label timing](Label.csv)

The floating “Stunned” text is still visible on the first frame of the counter in both films. It appears on samples 28–93 in the control and 31–102 in the candidate. The first clear frames are 94 and 103, respectively 474.954 and 465.851 ms after the removal messages. In the candidate the text remains visible after the feather color has returned to normal.

Columns 6 and 7 show the attack and the next frame. The check counts dark pixels with green below 50 in a 45 × 11 rectangle starting at (257,431). The count is 356 when the label appears and zero outside that interval. The game log and cell color are recorded separately.

## The bill strike

Columns 11–15 show the first submitted sample of each phase. Column 16 shows recovery. The control uses the nearest recorded time relative to its counter. The candidate submits 17 consecutive samples from row 19 of `wildlife_riposte`.

| Column | Candidate sample | From counter | Cel |
| --- | --- | --- | --- |
| 11 | 102 | 0.000 ms | 0 |
| 12 | 105 | 74.912 ms | 1 |
| 13 | 107 | 108.249 ms | 2 |
| 14 | 111 | 174.928 ms | 3 |
| 15 | 114 | 224.878 ms | 12 |
| 16 | 119 | 316.539 ms | Ordinary bird |
