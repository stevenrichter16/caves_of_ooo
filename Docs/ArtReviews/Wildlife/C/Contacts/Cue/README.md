# The stun that stayed on screen

[Before at game speed](Before/cue/RealTime.mp4) · [Candidate at game speed](After/cue/RealTime.mp4) · [Input-driven encounter](../Field/Magpie.md) · [Review](../README.md)

![The bird and three frog bodies before, during and after stun](Tint.png)

In the control, all four animals acquire the cue at the forced repaint. The bird becomes a cyan **b** for 44 samples. Its real body returns when the attack starts, still cyan. All three frog bodies also retain the tint after release. The candidate keeps the bodies visible during stun and ordinary in color before each strike. Dust still makes the common frog hard to see.

| Body | Candidate onset after application | Ordinary color after removal | Candidate at sample 70 |
| --- | ---: | ---: | --- |
| Magpie | 75.007 ms | 32.650 ms | Bill extended |
| Marsh Reedfrog | 83.321 ms | 58.441 ms | Jaw extended |
| Common Reedfrog | 75.020 ms | 41.628 ms | Jaw extended |
| Night Reedfrog | 41.766 ms | 84.044 ms | Jaw extended |

**Controlled diagnostic.** The stationary trial runs in two private Unity players, CBaseSight at `98f77bee1` and CR5Sight at `5e65468bc`. It applies a stun at sample 8, requests a single repaint at 26, removes the effect at 44 without requesting another repaint and triggers a real adjacent attack at 70. The world clock stays fixed. The observer records the active status separately from the submitted tile and color. A player need never issue those commands in an ordinary encounter.

All eight actions resolve for 2 HP each with matching action records. Every candidate animal changes color before sample 26, recovers by sample 48, submits an attack at 70 and returns to an untinted body. No candidate sample shows the glyph fallback. The [field encounter](../Field/After.mp4) tests actual stun and the separate floating label. The two systems can clear on different frames.

[Timing, colors and RGB digests](Releases.csv) · [1,088 observations](Samples.csv) · [Placement manifest](Marks.txt) · [Observer diff](Observation.zip) · [Control clock](Before/cue/RealTime.csv) · [Candidate clock](After/cue/RealTime.csv)

Each film includes 544 samples, presented at the recorded unscaled times. These special builds also log first-use costs. Their measurements are excluded from the acceptance timing.
