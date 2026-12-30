# Grove lantern-moth · 08B

[Native frames and 4× detail](Moth.png) · [All 96 samples](Marks.csv) · [Three walking comparisons](Walk.csv)

**At 1×** the player should distinguish a missed fist from a moth reaching armor. I see the gray bar across the moth at samples 30–39. The traveler's hand covers part of it, leaving 44–56 of 64 gray pixels visible. The bar clears 58.4 ms before the return. The moth reaches the extended arm at 44–47 and springs back at 48. The leading wing and hand are hard to separate at speed. The log confirms the blow failed to penetrate. No second dash, Hurt or HP loss appeared.

**Seven exact matrix failures remain.** All occur during recovery at 55–61, +191.6 to +299.3 ms. The mint interaction outline is visible and stays attached. Samples 54 and 55 have identical RGB in every pixel of the 32×32 region starting at (470,252). Even the farthest corner moves less than 0.000238 px. The tiny transform persists through the last sample at +833.2 ms, including the resting wings from 62. The original check covers only strike drawings. Blanks in the failure column mark samples outside that interval.

**Likely source.** Fifteen rows below, a Shambler steps west from (37,24). Replaying the final lean in `CellStride.cs` with the capped clock, 120 ms landing, 72 ms settle and 0.75-unit pivot in `EnvironmentSpriteRenderer.Afflictions.cs` reproduces the recorded rotation term +0.00000736072752 and x translation −0.00000552054553 at 55. BR7’s northwest step matches within one float32 increment. BR8’s eastward step skips the last millisecond of settling and leaves no residual.

In Walk.csv, predicted walking terms start at 140 ms. The clock caps each step at 1/30 s. The moth stayed at (38,9). Its bounding gait uses an identity rotation. Reuse of a near-identity value on the shared tilemap is a possible cause. The recording lacks per-cell writes, so the transfer mechanism remains unproven.

## Pixel check

Across samples 55–61, all 304 mint edge pixels coincide with the expected four-neighbor outline. All 766 opaque pixels matched the expected atlas color class using the nearest of seven RGB medians from samples 48–54. A one-pixel shift matched at most 295. At contact, the five projected overlap pixels use a standing traveler mask. The actual traveler is in melee stances 127 and 128. The projection cannot establish exact visible contact.

BR9 `706c8a3c6`, `paid-check-4`, staged moth in rain, queued fist then wait. World 65, Overworld.6.5.0. Zero is Unity frame 209, at 2.708833 s in the Field After film. The attack resolved on tick 3620 and the sampled clock had already reached 3630. The original 1280×800 RGB matched SHA-256 `a07ca69583e0424335f94cd4b44ee5f58ecfcece609dff531b1552a0df49af89`. Coordinates start at top left. This was an informed review.
