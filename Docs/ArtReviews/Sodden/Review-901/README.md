# Rendering review · 267e8a812

The [case comparison](repair.tsv) matches each original test name with the reviewer's result, a second run of the supplied patch on 901e4fc1a, and the corrected player code. The four observed failures reproduce without the changes. The controls include two actual losses on stairs.

## The same moment on Metal

[These five crops](Ordinary.png) use ordinary sight on the Mac standalone. Left is 901e4fc1a. Right is 267e8a812. Same map seed 65, starting build, camera at 14.3438, 1920 × 1080 output, HUD and commands. The [replay procedure](../../../../Tools/FrameStudy/Sodden/Review/README.md) describes the staged cases. See the [measured state](actions.tsv) for each input and the subsequent reference repaint. `fog` uses ordinary sight. `scene` and `movie` use full disclosure inside the disposable recorder.

| Crop | What to check |
|---|---|
| Causeway fight | Both bodies remain readable. Melee takes the same seven HP, 3 + 4. The stack now points up to the traveler. |
| Peat Cuts | The first chip opens the split beside the basket, without motion or a reference redraw. |
| Causeway at dusk | A distant span receives the same darkening as the nearer deck with the traveler in brine. |
| Before dawn in rain | The span brightens on the turn. The old player catches up at the reference redraw. |
| Bog Face | The short shadow below the reed stays put under the visitor. Subtle at gameplay size. The shore marker stays at 16. |

## The last flask

[Height and night](Brine.png) at (53,4–6) in the Reed Maze. Each light has two rows, old then revised. Across each row, read full, six units left, standing in those six, standing on the spent bed, then one step south. A briny coating can persist on the traveler over empty ground. The silver at the waterline is independent of the low mint interaction outline.

The [film checks](movies.tsv) use a real-time 60 Hz recording clock. Frames count pairs. [Redraw comparisons](repaint.tsv) cover the whole walk, the same walk under ordinary fog, and four walks past obstructions. The [fine tint reproduction](tint.tsv) injects the two measured colors into one remembered tile on two consecutive turns, alongside controls with natural light. None of these are performance samples.

## Other places

The [Open Mire at dusk](Sky.png) pairs the original 4f9c22964 on the left with 267e8a812 at the same seed, position, lighting and tick on the right. Full sight for this comparison. The [surrounding world](neighbors.tsv) uses a private copy of the original save in both players so local clothing and cosmetics are identical. All 37 checks, including HUD and hotbar, matched both as PNG files and decoded pixels.

## Which runs count

* [First command check](trigger.tsv). Delaying an unconditional N on a fresh life until the world is ready can cause a southeast step. A neutral first frame leaves the start intact.
* [Cache checks](visits.tsv). The second visit to 18,2 is a hit in both walks. The [excluded run](../../../../Tools/FrameStudy/excluded.tsv) and any aggregate using it are withdrawn.
* [Unity comparisons](suites.tsv). Filters overlap. The presentation selection is compared twice, including against the original runtime with the repaired fixture. A repaired test harness alone says nothing about player behavior. [Unresolved cases](existing.tsv) include matching failures, skips and inconclusives from the original branch.

## Movement and saved edits

The [twelve short walks](walks.tsv) compared 2,262 frames and 313 inputs against 4f9c22964. All non-camera state and settled camera positions match. The original camera jumps on the affected stairs and on some wet flinches. Relative to that version, 102 moving frames track the feet differently by at most one cell in each axis. Repeated the comparison against 4712f53ae, which already includes the walk correction. All 2,262 frames match, camera included. The ten-route comparison has 92 moving camera differences against 4f9c22964 and none against cde7420c9. Keep frames with different camera origins out of direct image comparisons.

[Play checks](play.tsv) on 267e8a812. Eleven independent starts, 21 scenes and 504 commands. The logs check live state after attacks, taking stock, district toll and repair, both ways round the rootway, save and load, the legacy board, a felled tree and the basket at both ends of the day. Use the [playback and action procedures](../../../../Tools/FrameStudy/Sodden/README.md#standalone-play-checks) to replay them. Combat moved an existing hostile onto the upper route in the disposable player. It kept normal pursuit, damage and death.

[Eight regional films](regional.tsv) add 3,950 pairs of frames and 157 commands at 60 Hz. Daylight and moonlight at the cut, two paths through reeds and the wade in the Copse have five exact camera matches. The 14,2 and 13,1 reed paths are both dry underfoot. The wet loop in 16,8 differs on 42 camera frames, the upper fight on 28 and the Open Mire wade on 77. Those three compare inputs and results with explicitly different in-motion framing.
