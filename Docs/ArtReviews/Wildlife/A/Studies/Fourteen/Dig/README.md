# Furrowstalker · Dig for grubs

At normal gameplay zoom the near paw should plant under a steady muzzle, then pull soil back between the feet.

**Advance Clod to a player replay. Reject Reach.** Both alternatives start from A14 and show the early clod.

[Native frame strips](Native.png) · [Three-second loop at 1×](Motion.png) · [Contacts at 5×](Contact.png) · [Pixel checks](Checks.txt) · [Contrast readings](Readings.txt)

| Study | What I saw |
| --- | --- |
| A14 | The first plant lands on 07. The paw covers the early soil on 08. A dark grain shows on 09, then none on 10. The brighter trail starts on 11. |
| Clod | A single ochre pixel emerges under the pulling paw on 08, moves left on 09 and rises on 10. It meets the original grain on 11–12. This subtle change ties the first rake to the spray most clearly on bare soil. Over ripe wheat, 08–09 stand out but 10 nearly matches the stalk underneath. |
| Reach | The extra cream pixel extends the colored stroke from four to five pixels. The lift now looks like a second pale bar running parallel to the jaw on 06, 11 and 16. The toothlike edge is exposed at the plant, too. In the previews the luma step at the outer tip falls from 174–177 to 84–99 out of 255 as the tip replaces its outline. |

## Exact scope

- Clod adds the existing ochre `#dfac58` at body coordinates (9,15), (8,15) and (8,14) on 08–10. The unmodified grain continues at (8,13) and (7,13) on 11–12. Three pixels change across three frames.
- Reach also replaces the rightmost ink at x15 with cream on the three lifts and three plants. Two dark pixels complete the jaw break on 11 and 16. Eleven pixels change across nine frames in total. The width stays fixed.
- Both preserve the original support pixels, palette, 20 rest endpoints and all nine other Furrowstalker actions, including Wash. The original generator reproduced all 360 exported A14 frames exactly. Each patch is confined to the Dig drawing branch.

## Evidence and limits

The grass control uses the A14 camera samples 180–215 in `film/02-near.npy`. For the previews I borrowed the screen color of the original grain at 11 and the adjacent toe and ink in each affected pose. The field composites use the recorded subject under its source alpha mask over the bare furrow at (488,388) and the intact reserve wheat at (408,388) from A14 `meals/01g-idle.png`. The wheat at 10 has luma 164 while the new pixel has luma 159. These composites do not simulate a live crop occluding the actor.

The loop decodes to 36 lossless samples over 3,000 ms. I assessed the frame strips and enlarged contacts. Real-time recognition, in-game lighting and draw order for these two alternatives remain unverified. This is an informed study, pending user review. The A14 production art is unchanged.
