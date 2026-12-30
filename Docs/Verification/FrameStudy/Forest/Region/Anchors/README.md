# Five trees on the approach

At normal zoom a walker should recognize the next opening, a landmark worth remembering and any immediate warning. A tree is still one solid trunk. Walk around its foot, including when a crown appears to span three cells.

[Overview](Landmarks.png) · [Day](Day.png) · [Night](Night.png) · [The warning](Bells.png) · [Look panel](Look.png) · [Full screenshots and offline comparison](Gallery.zip) · [Stories and possible uses](../../../../../GROVELANDS-LANDMARKS.md)

These are candidates for review. The game code is at `261565e57`. The Unity player used **Flat16x24 at 1920 × 1080**, the regular traveler in the gold hood, the ordinary HUD, default gameplay camera, live weather and standard sight. Each still compares the same time and mark against the trails build at `2d6b0e2eb`. Ticks 3010 and 9010 show day and night. The sheets use one output pixel per captured pixel. Weather, leaf and actor animation can differ by a frame.

Unzip the gallery, open `index.html` and select a place. Tap the frame to compare. The original PNGs retain the hotbar, log, weather readout and full play area. The five pairs come first. Four further viewpoints show two real encounters. The Look option uses the actual keyboard cursor on the visible trunk. [View positions](Views.tsv) give the seed, player, tree and visible-cell counts for each.

[Walk to the Yoke](Yoke.mp4) compares the two builds at 24 fps. The first 16 seconds follow the daylight approach. The next 16 repeat it at night. Both sides use the same crop and the same [input, cell and tick trace](Walk.tsv) across all 768 frames. Watch the upper-right crown fold into one cell as the traveler rounds the hedge, then open again. The separate timing run below uses the full 1920 × 1080 player without recording.

## Where a tree earned its place

We sampled possible walks before painting anything. The figures count consecutive positions where no landmark is visible ahead, taking the longest such stretch. They estimate visibility. A player's gaze may go elsewhere.

| Tree, seed and zone | Entrance | Main walk | Wider view | Shortest walk | What to notice |
|---|---|---:|---:|---:|---|
| The Guest · 65 · 4.7.0 | West | 23 → 5 | 10 → 0 | 20 → 3 | A pale, person-shaped recess faces the open floor. The root across its foot keeps the opening from looking like a door. |
| The Yoke · 65 · 4.0.0 | West | 20 → 5 | 9 → 4 | 29 → 13 | One open loop separates the second group of crowns from the hedge. The measured walk favored (22,11) over the earlier sketch at (18,10). |
| Bell Tree · 18 · 1.7.0 | East | 22 → 8 | 19 → 5 | 20 → 6 | Paired pale flowers stand above the thin path. The nearest hulk is fifteen cells from the tree. |
| The Gleaner · 777 · 1.1.0 | West | 18 → 7 | 12 → 4 | 10 → 4 | The rim stands out through rain. Several ordinary trunks line up below it. Go around on the east side. |
| High Water · 777 · 1.5.0 | North | 12 → 4 | 11 → 3 | 12 → 4 | Hanging fringes pick out a short bend in the fen. Pass on the right. |

![Before and after in five clearings by day](Day.png)

![Before and after at the same marks at night](Night.png)

### Selection

- The final pass runs when a new grove, composting field or fen has its physical floor, occupants, rewards and stairs. Only five formation and layout pairs participate. Quiet clearings are exempt. The pass considers existing timber trees and leaves at most one mark on a single tree.
- Walk in from each connected world edge to the nearest dry cell by the intended center. One cardinal route favors a known approach and the other minimizes steps with a different tie order. A step has to work in both directions on the ground floor. These are two possible approaches through the finished geometry. People can cut diagonally or take a detour.
- Reuse the game's shadowcaster with an independent visibility buffer. Look ahead in screen proportions, allowing twelve cells horizontally and six vertically. Look again at fifteen and seven. A find, four bank cells, six water cells, three columns, four caps or five compost-row cells can already give a bearing. The limits are pilot choices in `GrovelandsLandmarks`.
- Require a run of ten positions without a landmark on both routes and eight in the wider view. The wider field can pick up a subject a little earlier. Reject the main gap if an estimated desktop view already contains a large bank, pool, stand of columns or spread of fungus through at least half of it. The estimate is fixed across displays, so changing resolution cannot change the world.
- Keep a clear three-cell crown and leave room around banks, stairs, finds, fruit and trails. Count a tree only when both its foot and the center of its crown can be seen. Require at least four consecutive sightings in the gap and a reduction of at least five positions in the longest gap across each entire walk or view. Rank by the smallest improvement, sustained visibility, combined improvement and local crowding.
- The five comparison controls received no mark. Seed 65 covers the fen bridge at 7.3.0, the cathedral at 0.5.0, the quiet shelf at 5.7.0 and the choir stalls at 6.4.0. Seed 18 covers the busy western approach to 2.0.0. The last one would have been a false positive under a narrow check alone.

### The warning

![The pale flowers at rest and raised red teeth before and after a mosshulk comes into sight](Bells.png)

A Bell Tree responds to a living hostile mosshulk within ten cells of its trunk, including diagonals. The beast must be in this zone on the tree's level. The player must have sight of the tree. Neither movement of an unseen beast nor its death reveals a cell. These are two camera marks at the same tick. The traveler changes position between captures while the clock stays fixed.

| Seed and zone | Trunk | Mosshulk | First viewpoint | Farther in |
|---|---|---|---|---|
| 234 · 2.0.0 | 63,15 | 56,14 | 70,11 · hidden | 68,17 · visible |
| 339 · 7.0.0 | 12,13 | 7,22 | 19,11 · hidden | 17,15 · visible |

Neither encounter needed a spawned or repositioned enemy. Another test at 329 · 0.3.0 had two hostile hulks within reach of the same tree. A dead, friendly or distant hulk no longer counts. Look names the danger without a target or vector. The sprite and text share the same check. Closing flowers give no guarantee about other threats or a hulk beyond the boundary.

### Recognition and revision

![Native lineup with full and compact forms by day and night](Native.png)

The lineup comes from the sprite painter. Top to bottom it shows the full forms by day and night, then the single-cell alternatives. [Value and silhouette](Value.png) and [wind poses and folded crowns](Motion-and-trims.png) are source studies. They omit world light, grading, fog and the player.

- A blind pixel review read “a hollow tree with a pale hanging object, a rope loop and hook on a crossbar, twin bells or lamps, a spoked wheel, and a blue weeping tree.” The human suggestion in the first hollow is intentional. A separate composition review found a possible false doorway. A crossing root closes the base and leaves the clearing open.
- An independent first look at the two bell poses read the raised flowers as mouths that might bite. The danger came across even at night. Its cause needed clarification. Hover the trunk in Look to read the [warning from a distance](Look.png). The far tooth had also lost a dark pixel at each extreme of the wind. The revised breeze moves just the moss between the raised cups.
- In the actual game the wheel's spokes and the yoke shared enough gold with the hood to hide its outline. The occupied branch now has 5% opacity over the player. The adjacent wings remain solid. Enemies keep their usual cover. The low mint outline stays at the foot. The [overlap check](Overlap.png) shows the five locations beside and underneath the canopy by day, then at night.

### Implementation and verification

The source art lives in [PeatWorksPalette.Landmarks.cs](../../../../../../Assets/Scripts/Presentation/Rendering/PeatWorksPalette.Landmarks.cs). A fixed 16 × 24 base carries a three-piece 48 × 24 crown, with folded centers and a 16 × 24 alternative at the sight boundary. The normal foliage system supplies the breeze. No new sprite importer, light, actor, collision layer or runtime texture per tree is needed.

[GrovelandsLandmarks.cs](../../../../../../Assets/Scripts/Gameplay/World/Generation/GrovelandsLandmarks.cs) assigns `GrovelandsLandmark1` on the existing entity. The warning state is transient. Reopening a save preserves a mark and felling a tree removes it. Older floors receive no replacement. The pass consumes no gameplay randomness. Visibility sampling leaves both floors' exploration intact.

The final Unity EditMode run passed [all 1,124 tests](Tests.tsv) with no skipped cases. Coverage includes fresh worlds, untouched sites, route continuity, save and reload, felling, fog and partial crowns, the real tilemap, wind frames, the player's cutaway, unchanged creature cover, hostility, death, removal and the two reading surfaces. The instrumented desktop build succeeded with the same four build warnings as the baseline. A separate .NET run passed 30 checks. The two exact compost-field placements run in Unity because the standalone runner substitutes different zone hashes.

A broad standalone scouting run covered 481 seeds. Of 17,512 atlas sites, 1,179 matched the pilot layouts and 134 trees received marks there. Of 63 bell candidates checked again in Unity, 49 still had a bell and four had a hostile hulk within ten cells. The sample was selected to locate examples. Encounter rates in play will vary. The game captures and control checks come from Unity. The screenshots cover the named sites and the conditions shown. Other seeds, weather transitions, equipment and screen sizes have not all had a visual pass.


## What the pass costs

The comparison uses the same Apple M5, Metal, Unity 6000.3.4f1, quality 5, VSync 1 and 1920 × 1080 for the baseline and `261565e57`. The regular 28 inputs at seed 65, 4.0.0, take the player from (10,13) into the field beside the Yoke and back. Capture, the editor and the warning probe were separate from timing. We alternated which build ran first in each pair. Each accepted pair contains day and night. Each build contributed **four complete takes, 224 steps**. The walks include time between inputs. The step columns describe only frames on which the player changed cells.

| Version | Walk FPS | Walk p95 | Walk p99 | Step median | Step p95 | Steps over 16.67 ms |
|---|---:|---:|---:|---:|---:|---:|
| Before · day | 113.2 | 9.23 ms | 25.03 ms | 21.96 ms | 32.61 ms | 84 / 112 |
| After · day | 114.2 | 9.20 ms | 22.02 ms | 16.73 ms | 32.41 ms | 71 / 112 |
| Before · night | 112.5 | 9.16 ms | 25.22 ms | 24.86 ms | 33.95 ms | 95 / 112 |
| After · night | 113.8 | 9.10 ms | 24.98 ms | 20.10 ms | 33.26 ms | 85 / 112 |

The combined walk averaged **112.8 → 114.0 FPS**. Frames over 16.67 ms went from 180 of 6,322 to 158 of 6,390. Seven revised frames exceeded 33.33 ms and the worst took 41.85 ms. Movement accounted for 156 of the 158 misses. The 60 FPS goal remains open. Small differences between builds are within the variation observed between runs. No timing here shows a guaranteed speedup.

[Summary by time of day](Timings.tsv) · [Frame traces](Traces.zip). The archive includes five interrupted trials. A turn spent fighting or stationary changes the trace. We discarded an entire attempted day and night sequence if any tick or position differed. The field's residents remain active. The separate hollow-tree walk at 4.7.0 also ran into combat during a scouting run and contributes no numbers. The allocation counter returned zero even with a known positive control. Ignore the byte columns in the raw profiler data.

[Preparation](Preparation.tsv) repeats just the placement pass on nine already generated Unity editor zones. After three warmups, 25 calls per site gave site medians of 4.13 to 6.46 ms. This is a generation cost on eligible locations. The pass does not run on a footstep. Editor fixtures have a different population mix from live games.

[Signal checks](Warning.tsv) time the same visible-tree query in five populated standalone Unity zones, including two with unseen threats. Each row represents 15 groups of 25,000 queries after warmup. The game watches a previously drawn Bell Tree and repaints its four pieces when the state changes. Other locations have no such watch. The figures cover the query alone and exclude a repaint. The active medians were 1.98 to 2.10 microseconds per call. With the nearest hostile fifteen cells away the median was 0.11 microseconds.

## Replaying a view

Use the [disposable FrameStudy player](../../../../../../Tools/FrameStudy/README.md#regional-survey). Build both revisions with the same recording tools and select the regular gameplay shots. The separate survey sweep runs only after those shots and is excluded from this gallery. The player starts a fresh world in an isolated save folder. The marks place the existing player without spending a turn. The actor, camera and clothing stay as spawned. Use one mark per call when you want the Look panel. For example, this records the first warning on seed 234.

```sh
out=$(mktemp -d)
printf 'zone\tx\ty\n2.0.0\t70\t11\n' > "$out/visit.tsv"
COO_GROVE_VIEW_SEED=234 COO_GROVE_VIEWS="$out/visit.tsv" \
    COO_GROVE_FILM="$out" COO_GROVE_LOOK=63,15 "$bin" \
    -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile "$out/game.log"
test -f "$out/done" && cat "$out/visits.tsv"
```

For other captures copy the zone, player X and player Y from [Views.tsv](Views.tsv), use the corresponding seed, and omit `COO_GROVE_LOOK` unless inspecting a visible trunk. Both revisions must agree on seed, zone, position, tick, sight mode and visible-cell count. Check the surroundings separately. The gate and tree coordinates in the study are observations. Production placement uses no list of selected addresses.
