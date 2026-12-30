# W11 Viper · focused motion study

At normal zoom, follow one fold from the left coil to the free tip under a still, narrow head. The jaw scrub should read as two short rubs on the snake's own scales. This is an informed source review.

**Recommend only #9 Belly wave.** In the C1 footage the left arch drops, the tip lifts and the red fork comes back at F27 while the tip is still high. In the proposed cells the left bend rolls down at F09–12. The pale underside crosses the planted front turn at F13–21 and curls up the tail root at F22–24. The tip rises three pixels and settles by F30. The Field fork returns at F33, a quarter second later. North Works has no resting fork. Its last five frames now hold the body still. The largest adjacent change falls from 98 to 52 pixels on Field and 42 to 22 on North Works.

[Studies](Studies.png) shows why I chose the rounded crest. The high ridge crowds the opening in the coil. The low ridge touches the shadow. The straight crest runs into the collar. The rounded crest keeps a darker trailing edge and a small rise in the North Works outline. That olive fold is still subtle at 1×. Check it over the pale path in motion.

**Keep #7 Dust the jaw.** The C1 skull advances one pixel per frame on F10–13 and F18–21. The coil yields as the jaw lifts one pixel. Keeping the jaw low on a fixed ridge with the same lateral timing merges the chin and ridge, especially on North Works. The trial loses the two little releases. No #7 pixels change in the patch. #1 Taste the breeze stays exact too.

## Comparison

- [Native loop](Native.mp4) and [labeled 6× replay](Motion.mp4) run at 12 Hz. Each action repeats twice. #9 starts at 0 s, #7 at 6 s. Left to right are C1 footage, C1 source and the tested source. The final column for #7 is the discarded trial. The three rows show Field day, Field night and North Works.
- [Belly wave at 1×](Wave-native.png) and [selected 3× poses](Wave.png) show the candidate. [Jaw scrub at 1×](Contact-native.png) and [selected 3× poses](Contact.png) show the held-contact study. [Profile](Profile.png) shows the opaque silhouette, values, source colors and mirrored source.
- Both [movie streams](alignment.txt) decoded completely. I inspected chronological crops and decoded samples. I did not conduct a fresh blind viewing or run the patch in Unity.

## Scope and checks

C1 capture c97b95f45, seed 65, 1280×800, Flat16x24, scale 1, South facing. Field uses Overworld.11.3.0, player (14,12), actor (17,12), ticks 3610 and 9010. North Works uses Overworld.16.13.0, player (40,12), actor (43,12), tick 3610. Crops use C1/film/11-near.npy and C1/variants/11n.rgb and 11c.rgb. All 1,080 captured frame IDs and texture names align to their C1 exports. The supplied coil2 baseline reproduces all 1,080 Viper cells byte for byte. Its W12 revision is protected.

This study tested the revised wave on an isolated copy of the serpent generator before integration. [Verification](verification.txt) and [timing](metrics.csv) cover the source tests. Only 72 of 1,800 cells differ, all W11 #9 F09–32 across the three bodies. All 100 endpoints match. Each #9 form keeps six contact pixels on y22. #7 and #9 retain the source palette, connected opaque contour and original shadow alpha values. Production integration, revised gameplay in other facings, interruptions, HUD and runtime cost remain unverified.
