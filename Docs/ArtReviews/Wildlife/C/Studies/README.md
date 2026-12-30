# Wildlife C · First field test

[Watch the two takes side by side](C1/Comparison.mp4) · [Unity lineup at 1×](C1/01.mp4) · [Same pixels at 3×](C1/03.mp4) · [Five paired moments](C1/Comparison.png) · [Profiles](C1/Profiles.png)

What did you see on the [first still](C1/00.png)? In the lineup, track one column for 30 seconds. Each action runs for three seconds. The [neutral lineup](C1/Native.png) and [source film](C1/Native.mp4) separate the drawings from lighting. All these files show the first attempt, C1. The weaknesses below prompted another pass.

## What read before we named the animals

Three independent AI reviewers recorded their first impressions before reading the brief. The [art director](C1/art-first.md) started with the field. The [pixel artist](C1/pixel-first.md) and [animator](C1/motion-first.md) started on gray. They inspected chronological frames. These are recognition checks by models, with no claim of human playtesting, user approval or uninterrupted viewing. The [informed animation review](C1/motion-review.md) covers all 50 gestures.

| Column | Who | What the first pass communicated | Decision |
| --- | --- | --- | --- |
| 1 | Magpie | Two readers suggested a small reptile or insect. The bill and feet have nearly the same luminance as the gray background. | Redraw the bird. Retain both beak contacts at 13–16 and 21–23. |
| 2 | Sari Snake | Brown worm or mammal at first. The raised head helped. The near coil swallowed the jaw in dust. | Keep the open vertical curve. Cut back the coil, carry a dark line below the pale jaw and test a fork against the stone. |
| 3 | Reedfrog | All recognized the frog. The bright hand competed with its eye. The knee beat went unnoticed. | Keep the front view, low press and tongue snap. Move oil below the brow and show the ground beat. |
| 4 | Scorpion | Insect or crab, with the head end in doubt. A scorpion became plausible when the tail uncurled. | Rebuild around open pincers, a distinct pair of eyes and air under the hanging point. Retain the standing rhythm. |
| 5 | Viper | The green loop, left-facing head and fork read immediately. | Keep the lift and the grounded taper. Check the transfer of weight through the belly wave. |

## How the poses were made

[Two snake designs and twenty motions](Serpents/README.md) · [Hook, pincers and leg order](Sting/README.md) · [Bird and frog poses](Shore/README.md)

The first ImageGen study used the [world view](Reference/Player.png) and a [native comparison](Reference/Snakes.png). [Exact prompt](Reference/Prompt.txt) · [Six head and coil ideas](Reference/ImageGen.png). The broad head above a dark opening gave the clearest break from the nearly identical Wardline and Sari originals. The heavy closed knot hid the lower jaw. A high upright neck belonged to the quick green snake. The artists rebuilt the chosen forms in native pixels.

The [second input](Reference/Second/Input.png) shows C1 on gray. [Exact prompt](Reference/Second/Prompt.txt) · [Six bird and six scorpion alternatives](Reference/Second/ImageGen.png). The high split tail in bird 3 preserves space under the nape. The broad breast in 6 helps the body read on grass. Bird 2 shows where the bill meets the ground. For the scorpion, the angled 1, 2 and 5 keep both claws in view. A side profile loses the far claw, while 4 places the tip directly above the eyes.

## Recording and limits

The [full control film](../Before.mp4) used `3604e522c`. The game supplied the original stance, blink and any standing loop. No 10-action sets existed for these actors. For each animal we kept one continuous 360-sample take from the same route. We rejected recordings with skipped body steps. W11–14 use the third run and W15 uses the second. [Control takes and hashes](C1/Control.json) · [C1 checksums](C1/MovieHashes.json).

C1 used `c97b95f45` in the standalone Unity player. Each controlled actor was placed on open ground near the traveler. Setting `WildlifeStudy` to 11 cycled the ten actions. The [five matched locations](C1/matched-marks.txt) agreed on seed 65, tick 3610, 1280×800, 16 pixels per cell, camera, player, target, facing, day state, weather flags and recorded resident list. Weather particles move independently. All 1,800 samples in this run and 1,800 additional regional samples had consecutive body steps, the correct sheet and pose, a fixed simulation tick and an unchanged cell. Each study returned to its original tile. The movies sample the 12 Hz animation clock. They do not measure display rate.

At separate unstaged sightings every resident began and finished a 36-step action without a study key. A nonlethal hit caused five actual targeting responses and five subsequent moves with zero lingering idles. The interaction outline followed 710 sampled transitions and each intervening hold from both sides. These results cover C1. The wet Magpie’s return, regional portraits, a fresh save import and timings are separate checks for the next pass.

## Checks before the redraw

The [informed art direction notes](C1/art-informed.md) include a measurement of the disappearing magpie in the dark. Its rendered plumage had median luma 52.4 against 54.2 for nearby grass at tick 9010. At 3610 the values were 49.1 and 96.5. The night scene is the harder test for the replacement.

The first 34 Unity cases failed on the control. With C1, 148 focused tests passed. A broader run passed 2,504 cases, with zero failures, one skip and three inconclusive results. Four allocation checks lacked a working runtime counter. A separate warm run passed 114 checks. These suites overlap.

Additional tests reproduced two presentation defects. The wet Magpie resumed a dry silt probe at pose 18 if the wing dried before the next body step. The striped Sari Snake showed the stone portrait in five of seven locations. The corrections interrupt the existing performance when the wet body appears and use the same visible local rest in Examine. The two unaffected locations remain controls. All 62 follow-up cases passed, including visibility, portrait variants and the wet transition. Those fixes follow the recorded C1 build.

## Later field tests

[Second pass](C2/README.md) · [Third pass](C3/README.md) · [Fourth pass](C4/README.md) · [Revised comparison](../Comparison.mp4) · [Current assessment](../README.md)

The identity tests above apply to the first build. New readers saw the bird and scorpion after their profiles changed. The stone snake needed a higher rest and a separate visibility test against summit cloud. The final recorded film here uses C4. [Further drawing trials](../Iteration.md#proposals-after-c4) address remaining misreads.
