# Batch C · Independent technical review

At gameplay zoom, distinguish the two snakes, read the scorpion’s grooming and the bird’s planted pecks, and keep the Reedfrog’s tongue separate from the traveler.

I compared the pre-C pilot `3604e522c`, C2 `336561af8` and C3 `048695a84`. This was an informed source and capture review. I found no demonstrated blocker in the supplied evidence. I did not run Unity, access saves or assess approval.

## Source and native pixels

Only presentation code changed in the game since the baseline. C2 to C3 changes three generators and eight PNGs. The C# runtime and tests are identical. Both exports match all 40 committed PNGs and the respective manifest byte for byte. The original 27 PNGs and 100 action names and order are intact. The 13 additions have distinct asset GUIDs, readable RGBA, Point filtering, Clamp wrap, no mipmaps or compression and 16 pixels per unit.

All 3,600 C frames are nonempty and stay within the centered 16×24 cell. Every gesture starts and ends at its sheet’s rest. Both regional day/night pairs share identical alpha masks throughout. C3 changed 664 frames, covering 6,645 RGBA pixel differences. Frame numbers start at zero.

| Subject | Change from C2 |
| --- | --- |
| W11 | All three Viper sheets are identical. |
| W12 | Stone Sari changed 269 frames, including the rest fork and supporting turn. Striped Sari is identical. |
| W13 | Scorpion changed 56 frames. Knee ripple peaks at 23 changed pixels from rest, up from 14. A single gold pad travels at y8 on frames 11–16 and 20–25. The five standing cels and their eye positions are unchanged. |
| W14 | Magpie changed 204 frames. All seven Silt probe contact frames are identical, 13–16 and 21–23. The empty pixel at x14 still separates the toe from the bill at x15 on row 22. |
| W15 | Each Reedfrog sheet changed 45 frames. The four low toe contacts now hold for two exposures, about 167 ms at 12 Hz. The tongue retracts a column on extension. The shader predicts ground between rim and hood on frames 17–20. Confirm with a live C3 replay. |

## Runtime and test evidence

C2 broad XML records 2,615 of 2,619 passed, zero failed, one skipped and three inconclusive because the allocation counter failed the positive control. The warm suite passed 114 of 114. The tests cover two forced cycles in each of ten C variants, restoring exact serialized animal bytes, ground, zone version and clock after clearing the study override. The original save reader already assigns missing entity IDs on load. A forced study property would itself serialize if left set.

The five C2 crop data digests matched. The 1,800 film poses, 1,080 adjacent poses and 360 twilight poses have continuous step indices and stable tick, version and position. The logs record cleared study selectors. On all five animals, fog, replacement and removal retired the prior appearance. A one-point wound interrupted every action. Four pursued the traveler. The frog moved away, retaining its idle AI state while the gesture stayed suppressed. The wet bird restarted at zero at all three sampled light levels.

The added twilight pages have explicit upload and disposal paths. Generated sprites and tiles have catalog owners, and watches use weak entity keys. Six C2 capture logs had no exception, error or leak markers. This does not establish runtime memory usage or frame pacing.

## Open cases

The legacy Magpie, Scorpion and Sari bodies and wrong Viper or Scorpion atlas cells are excluded. Sheet selection still trusts texture names and geometry. A same-named custom atlas with identical dimensions and crop could borrow a gesture, and blink registration also uses name and frame. No colliding live asset was identified. A distinct same-named injected texture would be the decisive negative test.

An offline mirror of the melee entry search found opaque pixels for all 120 combinations of resting variant, flip, approach class and regular or overhead entry. The direct Unity wildlife melee test covers the grazer and Gin Frog. C-specific strikes in motion, final C3 Unity tests, field playback and performance were outside this check.
