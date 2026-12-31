# Gameplay recordings

## Standing handoff rule

Check at every resumption, after every capture batch, comparison or export, at least every 30 minutes while working, and before pausing, handing off or finishing. Do this manually. No background job. Record `df -k /System/Volumes/Data` immediately before and after cleanup. Report the number removed, actual change in available KiB and purpose of retained groups.

Inspect the private scratch, verification and export roots below. Confirm real paths, origin from this task's run records, file owner and identity, Git tracking, open handles, writers and encoders. Ignore uncertain ownership, other agents' work, personal footage, tracked material, active writes, working user links, deliverables and explicitly required evidence. Use the real file, never a symlink. Permanently delete **individual verified gameplay videos only** when they have no specific present use. This includes one-offs, failures, obsolete comparisons, intermediate encodes, raw takes and duplicate exports. Never sweep directories, source, saves, builds or other files. Record every temporary exception with its purpose and release event. Remove it immediately when that event occurs.

## Reproduction

The independent project and raw takes are in `~/coo-verification/grovelands2-1231` under `player` and `recordings/Rushes`. Anonymous crops used `room/First`. The delivery root is `~/.codex/visualizations/2026/12/31/01a2cd6d-ea28-7b00-be32-9494f98f4672/Grovelands`. The inventory and per-file revisions are in the private `cleanup.jsonl`.

[Input sheets](../../../Tools/FrameStudy/Grovelands) give each address, exact starting cell, tick, inputs, spacing and hold. Initial shots use seed 65, surface, standard traveler, Flat16x24, 1920 × 1080, default camera 14.3438, normal HUD and sight, dry Flourishing, Height 3010 or Dark 9010, synchronized presentation, offset 8, 24 fps real-speed playback. Rebuild a committed product in an isolated project with the recorded probe, wait for exclusive use of the machine and take a fresh output name. Here is the first nave.

```sh
V="$HOME/coo-verification/grovelands2-1231"
S=Tools/FrameStudy/Grovelands
"$V/build" replay01 24a0db36a
COO_MOVIE=1 COO_MAPS=1 "$V/window" replay01 replay01/take "$S/roof.tsv"
"$V/mux" "$V/replay01/take/aisle" "$V/replay01/aisle.mp4"
```

Use [the recorder instructions](../../../Tools/FrameStudy/Grovelands/README.md) in another environment. The local wrappers set the synchronized clock, run the real player and mux its stereo stream. Use stills and traces alone for checks without motion. Leave COO_MOVIE unset for those.

| Input sheet | Product revisions and marks |
| --- | --- |
| roof.tsv | 3e81daab0, 24a0db36a, c5087cd52. Both marks. FirstWalk/Before and After use aisle on the first two. |
| pools.tsv | 3e63b8fe4, 3d496beb0, c5087cd52. Three marks. Water/Fork and Broken use glass on the first two. |
| below.tsv | 3e81daab0, eb6b3db32. Low road day and night. |
| banks.tsv | 3e81daab0 stairs, c5087cd52 banks. Root, shelf and field. |
| boundary.tsv | 3e81daab0 border. East to the fen. |
| oyster.tsv | 3e81daab0, 81d474b5b, e4ffb6683. Arc, inside and hook. |
| rows.tsv | 3e81daab0, 7bb82e8b5, e4ffb6683. Work and quiet. |
| blind.tsv | 3fdb8e409 A–H, 3d496beb0 D and G. Review crops use `"$V/excerpts" tilth room` on tilth/blind. Start at frames 29, 35, 115, 101, 24, 18, 17, 13 respectively. Take 48 frames cropped 1456 × 914 from (0,0), silent. |

## Retention log

December 31 19:55 UTC. Removed 51 finished source videos and eight anonymous review crops. Available 32,966,676 → 33,467,416 KiB, a gain of 500,740 KiB. Four early proof exports in FirstWalk and Water are protected working links. No temporary exceptions. Resume check 19:57 UTC found the same four and no more gameplay videos. Unity package documentation is outside scope.

20:19 UTC resumption and the following bank and action batches. No additional video. Recreate the stills on 1291b2a72 with `COO_HATCHET=1 COO_OBSERVE=1 COO_MAPS=1`, the save, high, cut or drink input sheet and `COO_KEEP=220,341,866,1056`. The D key means down. F5 and F6 use the private save root.

### Reflection close approach

After the water correction at 2f0fb37c0, use [mirror.tsv](../../../Tools/FrameStudy/Grovelands/mirror.tsv). Seed 65, 7.3 (31,15) at 3010, ordinary HUD and fog, default zoom and equipment, dry Height, 1920 × 1080, offset 8. Run `COO_RATE=60 COO_MOVIE=1 COO_MAPS=1 "$V/window" willow willow/pool "$S/mirror.tsv"`. Mux the glass take with the standard command above into `$O/Water/Return.mp4`.

Temporary exception for `willow/pool/glass.mkv` only while the requested short clip is being muxed and checked. Remove the source as soon as the visual, sound and duration checks on the MP4 finish. Protect the delivered link.

20:40 UTC. Return.mp4 delivered, 475 native frames, 60/1 fps, AAC stereo, duration 7.917 s. Checked the reflection, water entry, settling, decoded sound level and frame count. Released the one MKV. Available 56,943,520 → 56,949,908 KiB (+6,388). Five working links protected. No pending exception for that take.

**All new gameplay video is 60 fps.** The previous archive notes above describe historical material. Use `COO_RATE=60` for a previous study build. New recorder builds set 60 fps internally. The hold and key columns remain in their original time units. Preserve the original four links. Re-record aisle.tsv with baseline and flute, fork.tsv with glass and ripple2 at the original conditions into `FirstWalk/Before60.mp4`, `FirstWalk/After60.mp4`, `Water/Fork60.mp4` and `Water/Broken60.mp4`. For these four only, each raw `recordings/Rushes/<build>/sixty/<mark>.mkv` is needed through muxing, full decode and trace checks of its own export. Release it immediately thereafter.

20:50 UTC. The four replacements are delivered, with 985 captured frames each for the two folded pool cuts (3e63b8fe4 and 3d496beb0) and 1,385 each for the first aisle (3e81daab0 and 24a0db36a). The out and back walk has identical camera, input, floor and turn traces on all 66 steps. The saved pictures use the same historical phase offset of eight seconds. Use `"$V/sixty" glass ripple2 baseline flute` with fresh destinations to recreate these. Each of the four replacement streams was released after its own 60/1 fps decode and audio check. Measured gains of 12,524, 12,536, 26,868 and 27,896 KiB. No remaining temporary exception. 64 removed to date, 586,952 KiB total of the observed changes. Nine protected links. Four tracked films in the original forest evidence are outside this task.

22:15 UTC. Resumed and checked the scratch, source takes and exports throughout the new body comparisons. No unneeded video. Nine working links and the four existing tracked reference films remain protected. All hand and combat crops to here are from stills, ordinary sight and normal HUD, 867e9dfeb. Run `"$V/roles" welcome live march listen choir shallow bole hulk dormant elm`, `"$V/mouth" welcome`, `"$V/gifts" welcome visit offering cup decline`. hulk and elm use seed 234. Other takes use 65. Read the named tables for real starts and turns.

22:34 UTC. On resumption after the exact tint comparison, 37,629,332 → 37,629,320 KiB (−12). No eligible video. The same nine active links and four earlier tracked films. No temporary exception.

### Final takes · 4e5170b4a

The circle player contains production code 4e5170b4a. All new exports use the normal Flat16x24 game, golden traveler, equipment and HUD, ordinary sight, default zoom 14.3438, 1920 × 1080 and 60 actual captured frames/s with original stereo game sound. Dry Flourishing, seed 65, surface, offset 8 seconds except where specified. Address, start, time, full key sequence and duration are in the table named below. All exports go under the delivery root's Walks folder. Set the same input sheet, `COO_RATE=60 COO_MOVIE=1 COO_MAPS=1 COO_OBSERVE=1`, the seed and the given offset for the window command above. A new project needs its own unused build and take IDs.

| Clip | Table | Camera and conditions |
| --- | --- | --- |
| Crossing | boundary | 6.3 (66,14), 3010 east into 7.3. One uncut walk. |
| Nave | crosslight | 0.5 (35,14), 3010. COO_OFFSET=18. |
| Water | mirror | 7.3 (31,15), 3010. |
| Opening | through | 3.9 (45,16), 3010. COO_HATCHET=1. |
| Pocket | unpick | 6.2 (46,13), 3010. COO_HATCHET=1. |
| Offering | offering | 7.3 (60,8), 3010. F5 and F6 use an isolated slot. |
| Lash | shallow | 7.3 (37,13), 9010. |
| Bells | elm | 2.0 (68,17), 9010. COO_FOREST_SEED=234. |

Temporary exception for each active `recordings/Rushes/circle/screen-<table>/<first-column>.mkv`. It supplies only the matching final export. Release each source immediately on completing that file's mux, full decode, frame, gameplay trace and stereo checks. The command `"$V/deliver-film" circle boundary crosslight mirror through unpick offering shallow elm` checks after every stage and removes each verified source before the next. The nine previous links remain protected. No other temporary purpose.

### Pause on 31 December

All eight MKV exceptions ended by 23:02:04 UTC. Each source was removed individually after its export passed. Available space as measured with `df -k /System/Volumes/Data` changed by +20,724, +18,676, +6,432, +10,488, +13,552, +18,688, +11,496 and +8,448 KiB. Total +108,504 KiB for those eight. Across all deletion windows, **72 videos removed, +695,456 KiB**. These are actual observed changes on the shared volume. Zero eligible videos on resumption, after the tour, the comparison plates and the interactive smoke test.

The nine [final files](Screening/Walks) are required deliverables and remote review evidence. The local links in Walks at the delivery root and the tracked screening files use the same physical movies on this Mac. Do not edit in place. The nine earlier delivered links remain protected. The four pre-existing tracked Forest films are outside this job. No temporary video exception or job is active. Check again first on resume, following the standing rule above.

The [cut sheet](../../../Tools/FrameStudy/Grovelands/Review/cuts.tsv) gives zero-based, half-open spans. Use `python3 -B Tools/FrameStudy/Grovelands/Review/tour.py FRESH_WALKS Tools/FrameStudy/Grovelands/Review/cuts.tsv` with the eight source deliveries and a fresh output path. The four shelf strikes skip the menus. No speed changes. Tour runs for 3,240 frames with stereo sound. The [movie records](Walks/films.jsonl) include exact frame counts and file hashes. All nine have regular 60 Hz presentation, 48 kHz stereo, no completely black interval and no identical adjacent decoded frames.
