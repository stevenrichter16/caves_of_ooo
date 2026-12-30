# W09   /   Cave Bat

[Real-time attacks in the player](actual-attacks.mp4) · [Unlabeled lineup](lineup.png) · [Matched rest at 1×](actual-1x.png) · [Rest at 4×](actual-4x.png) · [Matched poses](matched-3x.png)

**Recommendation for player review** — C8. The high wrists and wider finger spacing form a continuous arch around each small patch of ground. Both ear cups sit above the amber eyes. The left wrist can still fade in a passing dust cloud. Keep the existing bite until the optional ear changes have been compared in the player. No candidate has user approval.

At ordinary zoom, the player should recognize a bat in flight by the warm cupped ears, low snout and scalloped membranes. The risks are a winged insect, an owl and a spiny shape with no clear head. The hanging pose belongs to a separate gesture.

## Recognition

**Informed self-review.** An earlier fresh viewer saw a dark upside-down insect or spiny clump and considered a bat after the action. The original ear tips consist of one dark pixel each, followed by a single narrow warm strip. Those tips repeat the wing points even without weather. The nearby shader fills the three empty pixels within each original arch. In the BR3 west summit frame, median RGB luma (0.299 R + 0.587 G + 0.114 B) for the outline ink and its first shadow was 64 and 63. In the BR1 cave frame it was 24 and 40. The summit image also loses the internal shadow separation.

[Six sketches at 1×](six-native.png) · [Enlarged comparison](six-detail.png) · [Developed A, D, E](three-detail.png) · [Raised wings](C-detail.png) · [Finalists](refined-detail.png)

| Sketch | Decision |
| --- | --- |
| A | Good continuity through the old shoulder. A6 is the backup. Its wide ears can suggest a mouse. |
| B | The low mantle and heavy outside fingers make a box around the head. |
| C | The high V separated the face from the moth most clearly. It also warranted development after a second informed reading. |
| D | The raised elbow merges with the far ear during a bank. Keep the bank for the attack. |
| E | Open thumbs read clearly, but the long parallel spurs resemble dangling legs. |
| F | Folded shoulders turn the body into a hood in dust. |

[Contour, grayscale and rim](shape-10x.png) · [B cast](lineup-5x.png) · [Existing pose transitions](edges-3x.png)

1. **Outline.** C1 and C3 widened the scallops. C3 changed 44 silhouette pixels against the old stance. C8 lowers the tips by one pixel from that high V. It changes 24 silhouette pixels and retains 100 of the original 106.
2. **Values.** The upper wrist picks up a second light pixel. The eye and mouth retain the old amber, red and rose. Resting fang trials made the jaw look busy. Keep the bright teeth for contact.
3. **Clusters.** C8 extends each outer finger to row 9, moves the inner finger one column inward and retains both lid positions. C10 saves ten color changes but loses shading at the root. C11 folds the lower wing too tightly. The C8 cut leaves two uncovered pixels per side. Gold in the contour chart marks the open pixels. Green marks the predicted nearby rim.

The early scene rows in the sketch sheets are color studies. [Field forecasts](field-6x.png) borrow the nearest matching source color from the captured player and interpolate uncovered ground. Only their outlined control crops are gameplay. Use [the actual crops](actual-4x.png) to judge C8.

## Gameplay

[Matched poses at 1×](matched-1x.png) · [First sample and milliseconds for each pose](matched.csv) · [Pixel checks](captures.csv)

Matched existing 1280×800 Unity recordings from BR3 `937dd7700` and BR6 `3855ebfc5`. World seed 65, tick 3610, ordinary 1× view. The bat is at (20,8) on Overworld.2.3.0 and (15,15) on Overworld.2.7.2. The traveler occupies the adjacent west or east cell. Combat seed 2 hit for 2 in both directions. Combat seed 14 missed to the west. The six pairs are staged.

The four watched positions in the 16×16 tile are (2,8), (2,9), (13,8), (13,9). Across samples 17 and 91, all 24 cave observations per build changed from green 135 on the earlier rim to 5–8 on cave ground. The corresponding 24 summit observations per build changed from 147–150 to 95–112. The larger openings survived the outline on both sides. The dark left arc still fades in the cloud next to the traveler.

The film uses each actual Unity sample at or immediately before the 60 Hz output instant, synchronized at the attack event. Each shot spans 0.9 s. This is an export rate. The recorded sample intervals vary. Five fixed frame indices in all twelve sequences matched the original full screenshots pixel for pixel. The first strike is on sample 18 in every run. The six BR6 returns first appeared at 300.0–332.7 ms. The key sheet selects the first displayed drawing for each phase. The films contain the existing bank.

## Editable materials

- `player.py` contains C8 and A6, plus the shared attack sampling map. Only p and g move, to (13,9) and (13,10) in the centered 32×32 image. Sampling either body reproduces all thirty original attack cels byte for byte. The eye pair stays at x6 and x9 on rows 4 and 5 in a centered 16×16 body at 16 pixels per unit.
- `templates.py` and `alternatives.py` retain the structure and finish trials. [C8](C8.png) and [A6](A6.png) use the original palette and binary alpha.
- `bank.py` is a separate optional set of wider ear and wrist patches. [Comparison](bank-b-heads.png) shows the existing poses above the trial. Seven horizontal cels change by 88 pixels altogether. The leading bite, eye, fang, offsets, frame bounds and three vertical poses are unchanged. Use the separate _BANK_CHECK only for take 0. This optional treatment has no player evidence.
- `evidence.py` checks the source. `actual.py`, `matched.py` and `playback.py` use the recorded runs in the private verification workspace.

BR6's generated body matches C8 byte for byte. The saved comparison hashes show that all 340 interior gesture frames are unchanged. The twenty endpoints take the new rest. C8 differs from the inherited frames 1 and 34 by 44 pixels at 18 of the 20 transitions, with two exceptions at 48 and 50. A small shape change at those joins remains possible. No timed idle work, new Unity run, renderer or repository edit was performed here. An independent blind read of C8, the optional bank in play, ordinary encounters, other facings and performance remain unverified in this study.

The script names in this review refer to private studies. The shipped candidate is reproducible from the wildlife generators in the pilot branch.
