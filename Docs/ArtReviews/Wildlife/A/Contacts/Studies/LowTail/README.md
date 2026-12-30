# Pricklebrow Gecko · One step off the hood

**Source study · Batch A · W05 · no user approval.** At normal zoom, look for a pointed head leaving the hood, an amber throat, one foot catching the ground and the tail trailing behind. In the AR4 southeast hit, the two spikes and the high tail briefly make a wing-like X. Only AR4 has been captured in Unity. All three new drawings await independent review and full-scene tests.

[Start with the unlabeled lineup](Lineup.png) at 100% before [watching the comparison](Watch.mp4). Identify the head, then judge whether the gecko backs away or appears to turn into a different animal. The lineup runs Fold, Slant, AR4, Level.

## What changed

I recommend **Slant** for a gameplay trial. The elbow tucks back from one low forefoot. The pale tips draw closer together, from 11 to 7 pixels apart horizontally, at staggered heights. The tail drops two pixels while keeping the diagonal of the strike. Two amber pixels hold the chin against the darker neck. The cost is a smaller shoulder, 86 opaque pixels overall against AR4’s 100, and a less distinct far spine. Dust could erase the narrow shoulder. Watch the eye on the return to the gathered pose.

**Level** lowers the tail most but blends it into the crown and pulls the eye back 9.85 pixels at once. **Fold** keeps the diagonal, with a gentler movement of the tip. Its blunt tail and merged cheek and back make the two ends harder to distinguish.

The only substitution is native 32 × 32 cel 28, drawn for southwest and reflected for southeast. A14 rest, contact, held pressure, follow-through timing and miss paths stay intact. No changes to the project.

## What the recording shows

[Original Unity crops](Recorded.png) come from AR4 at 1280 × 800 in Overworld.2.3.0, seed 65, tick 3610. The attacker is at (42, 11), the traveler southeast at (43, 12) or southwest at (41, 12). [Sample log](Clock.csv) gives the frame references. The southeast issue in case 07 lasts longer than the authored 54 ms. The traveler is upright by +100.254 ms, release first appears at +116.921 ms and the next gathered pose appears at +200.245 ms. That is 83.324 ms on screen. Southwest holds 41.506 ms and crowded southeast holds 66.654 ms. Southwest has a single release sample, repeated in the last-hold column.

[Watch.mp4](Watch.mp4) is a silent 27-second source projection at 60 fps. It pairs native pixels with a 4× view and illustrative rim on flat ground. It excludes live lighting, bystanders and HUD. Each pass plays normally for one second, then replays half a second at quarter speed.

- Passes 1–3 reproduce recorded sample spacing for southeast, southwest and crowded southeast.
- Passes 4–9 show southeast and southwest in pairs for open hits, tucked hits and armor stops. Authored reach starts at 0 ms, press at 60, release at 106, gather at 160, settle at 222 and rest at 300. Armor skips pressure and releases at 60 ms.

## Reading the sheets

- [Native poses](Poses.png) and [3× detail](Close.png) retain both neighbors in time around the substituted cel.
- [Native silhouettes](Shape.png) and [5× detail](Shape-5.png) show southeast on the left and southwest on the right. Each side runs AR4, Level, Fold, Slant. Rows show color, sample rim, grayscale and solid silhouette.
- [Neighbor test](Neighbor.png) and [2× detail](Neighbor-2.png) pair each drawing with all five scorpion poses. The lower row reflects the scorpion and adds a bent Opening traveler and a 24% wash. The upper row uses the standing Peat Works traveler.

## Measurements

Distances below are native pixels for the open hit. Each pair gives press to release, then release to gather. The calculation includes the strike offset of two pixels sideways and five down.

| Landmark | AR4 | Slant |
| --- | --- | --- |
| Opaque centroid | 6.797 / 1.761 | 6.413 / 2.425 |
| Eye | 9.434 / 6.083 | 8.062 / 7.000 |
| Amber throat | 10.000 / 5.220 | 9.708 / 5.099 |
| Tail tip | 4.000 / 11.180 | 2.000 / 9.220 |

[Motion.csv](Motion.csv) covers 128 landmark cases across four drawings, two directions, two approaches, two outcomes and four landmarks. Each release is one connected silhouette counting diagonal contact and has binary alpha and a transparent edge. The nearest of 31 resting body masks and eight traveler masks in adjacent cells stays at least three grid steps away counting diagonals. The marker rectangle stays at least five steps away. [Near.csv](Near.csv) checks 80 scorpion placements including reflected poses. Neither body pixels nor illustrative one-pixel rims touch.

With Python 3.10+ and Pillow, run `python3 -B Check.py` here to rebuild the measurements from the included masks, source rows and [four drawings](Drawings.png). [Source.csv](Source.csv) uses top-left coordinates and slash-separated palette rows. An optional first argument is the pilot worktree at `656bd1f33` to compare the original row and masks. An optional second argument is the proposed pounce.py. The comparison across the three takes for gecko and Furrowstalker found only the intended gecko cel change.

**Next test** · Replay the crowded and open hits in both directions under live dust and outlines. Check the snout against the hood, the eye returning to gather and the shoulder under haze.
