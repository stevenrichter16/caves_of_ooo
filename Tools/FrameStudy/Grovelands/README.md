# Walking the forest

The [study](../../../Docs/ArtReviews/Grovelands/README.md) uses the existing FrameStudy recorder, real keyboard events and live game turns. The camera starts at its ordinary scale. Only the optional second half of the atlas steps out. Capture uses a fixed presentation time origin per shot for lighting, no artificial weather. The timing player uses ordinary real time. Use separate output directories and a separate standalone process for every run.

1. Make a private copy of an idle warm Unity project outside Git. Put an empty `.grove-study` marker in it. Staging replaces Assets, Packages and ProjectSettings from a committed revision. A sparse source tree is sufficient. Check that the editor and any other standalone timing runs are closed.
2. From the worktree, run `python3 -B Tools/FrameStudy/Grovelands/stage.py REVISION PRIVATE_PROJECT build`. For EditMode use `tests` instead. This uses the same probe on both commits and produces a digest in the project. Build as in [FrameStudy](../run.sh) using a unique product name and output.
3. Set `COO_FOREST` to the absolute path of a table here, `COO_SYNC=1`, and either `COO_GROVE_FILM` for review or `COO_STUDY` for timing. Use 1920 × 1080, Flat16x24. No design override for play. Set `COO_FOREST_SEED` for a seed other than 65.
4. Check the done marker, player log, camera marks and step traces. The table columns give name, address, player X and Y, tick, keys, interval and hold in 24 Hz frames. A dash is a still. The two historical input sheets come from [the regional walk](../../../Docs/Verification/FrameStudy/Forest/Region/README.md).

## Playback

Use **60 fps** for recordings. The input tables retain the historic time units of one twenty-fourth of a second, independent of render rate. The recorder maps each key to the nearest actual displayed frame. It advances the game presentation at 1/60 s intervals, reads each backbuffer once and captures the associated stereo samples. No resampling of previously recorded gameplay. On earlier versions of the recorder set `COO_RATE=60` at launch as well. Verify the trace length, render rate, sound, time base and playback after muxing.

For the motion study alone, set `COO_STUDIES=1` at build time. Launch with `COO_TRIAL=1`, `2`, `3` or `0` and perform.tsv. Temporary atlas frames and shader alternatives remain in the private player. Keep studies and pixel reads out of performance builds. `COO_PIXELS=1` renders the camera three times at each requested `COO_KEEP` frame. Compare its first pair as a control. Then compare its second and third draw across the full world paint. Inspect the corresponding ordinary screenshot. For actual input state use `COO_OBSERVE=1` and optionally `COO_WATCH=x,y` for a cell's sight history. To read a copy of an older verification Quick slot via F6 pass `COO_IMPORT` with the absolute private game ID directory. The new recording directory gets an independent copy.

### Matched reviews

Use `COO_MAPS=1 COO_OBSERVE=1` here. The clock always captures 60 new frames per second. Leave the original 24-unit hold and spacing fields intact. Their conversion is tested independently on every frame. Use `COO_READ=1` only for the recognition walk in blind.tsv, which suppresses the free decorative particles in RegionalAtmosphere.Air. Preserve weather, foot contact, cloud hazards, sight and overlays.

For each hour, pass just the four lines of hours.tsv ending in that suffix in column one. Run each on a separate fresh launch in both builds. Keep every visit to the same site in its own intended order. The controls revisit the rain in the Sodden after leaving the forest. Use the wet boardwalk on the return. The earlier struggle.tsv can leave a following input unaccepted. The duel.tsv fight can change hit points even at an identical tick and position. Inspect combat separately. `COO_HATCHET=1` supplies a standard hatchet to the starting bag for the work site, destruction and pocket walks. `COO_OFFSET=18` for crosslight.tsv holds the moving light in the field of view during the pause. The default is eight seconds.

The following checks are offline and do not enter the Unity player. Run inside this directory. The optional format `take-folder:table` selects a named input when the take folder has a different name. Filenames without extensions in these commands refer to the tab-separated input lists.

```sh
python3 -B Review/walks.py "$old" "$new" Visits.tsv dawn high dusk dark rain new-growth unpick
python3 -B Review/walks.py "$old" "$new" Crossings.tsv plank:controls
python3 -B Review/control.py "$old/plank" "$new/plank" > ControlPixels.tsv
python3 -B Review/repeat.py "$old" "$new" plank tide > TwoRepetitions.tsv
swiftc Review/Header.swift -o "$scratch/heading"
python3 -B Review/pair.py "$old/high" "$new/high" pool-high 157 Fen.png "Tendril Fen" Day --header "$scratch/heading"
python3 -B Review/film.py Return.mp4 --take "$new/pool" --table mirror
```

The control pixel report reads PNGs with Pillow and numpy. The paired stills use ImageMagick and macOS AppKit. The caption lives outside the full, pixel-verified screenshots. For a tight view supply e.g. `--crop 980x612+368+267` and label it as such. The film check runs ffmpeg and ffprobe on the final MP4. It checks all presentation timestamps, the command grid, native camera and resolution, decoded stereo, adjacent frame checksums and any near-black transition. The optional `--frames` mode checks an edit without claiming it is a continuous take. Capture, export and image comparison must run outside frame-cost trials.


For the two repetitions use a new process on each of four visits. Start from the same fresh game. Keep frames 35,71,85,110,131,161,211 as well as the automatic first, middle and last camera records. The report includes the count of visibly changing pixels under each build, both cross-build comparisons without any exclusions, and a separate exact test of pixels that agreed between runs in both builds.

The living cast uses bole.tsv (low branch), hulk.tsv (seed 234 at the bells), march.tsv and shallow.tsv (water and combat), listen.tsv and choir.tsv (approach both levels), palm.tsv (hold for two cycles), offering.tsv and cup.tsv (ask about the contents, give, leave, save, walk and restore), decline.tsv (leave with the original pack). Keep the original F5/F6 saves private. Verify the actual HP and inventory from the walk log. The earlier input to end the conversation with Down/Enter returned to the first question instead. Escape closes the conversation.

To diagnose cell selection by material in a **different** build, run `python3 -B Review/detail.py PRIVATE_PROJECT` immediately after the build staging step and before starting Unity. Copy the updated digest. This counts actual calls and sampled time inside the shared selector and just after it. It writes a separate table per walk. Base is the direct call and edge is the request during a neighbor pass. State 0 is hidden, 1 is visible but unexplored, 2 is visible and explored and 3 is visible water. Call categories can include the same object more than once. Keep this player out of performance pairs.

To split fog shading from uploads, apply `Review/texture.py PRIVATE_PROJECT` immediately after detail.py. Run it on both diagnostic builds. The totals are measured inside each walk, outside the level entries. Counters read once at the end of a walk lose all the previous frames, so accumulate elapsed ticks inside the walk. The veil rows give elapsed, transfer and remaining milliseconds, number of changed tiles, whole tiles cleared, unchanged tiles checked, then numbers of individual redrawn quadrants in unexplored ground, memory beside the unknown, interior memory, sight beside the unknown and interior sight. The last two counters are base and neighbor catalog calls. Compare outputs only when the probe hashes and all 224 step positions agree. The official comparison omits both instruments.

For the final timing runs with only the common probe, use a unique name and guarded launch per invocation. Keep terminal recording, video encoders and other benchmarks off the device. The first phase of each route is entry, followed by an idle interval and the scripted walk. Check the two startup intervals separately. Each directory needs the UTC start and end stamps and a positive exclusivity check, as well as the product revision and probe identity in the parent directory.

```sh
python3 -B score.py "$report" --check-overlap old="$a" new="$b" new="$c" old="$d" old="$e" new="$f"
python3 -B Review/sections.py "$report" old="$a" new="$b" new="$c" old="$d" old="$e" new="$f"
```

Both commands use the same chronological arguments. Do not add the overlapping timers. The second report joins the accepted movement rows to the nested samples, lists all excursions over 33.33 ms and verifies the run intervals. The GPU counter is historical and can lag a frame. Neither these figures nor a movie frame rate are interchangeable with the movement sample.
