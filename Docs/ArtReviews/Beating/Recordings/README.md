# Gameplay recordings · standing handoff

**At every resume, after each capture batch, comparison or export, at intervals no longer than 30 minutes while working, and before a pause, handoff or finish**, inspect this task’s scratch, verification and export locations. Do this during the session. Do not install a background job.

1. Run `df -k /System/Volumes/Data`. Check the actual paths, task provenance, owning user, Git tracking, hard links, symlinks, open files and active capture and encoder processes. A matching owner or filename alone proves nothing. Cross-check the run log, trace, input sheet and the links actually given to the user.
2. Permanently delete **individual task-generated gameplay videos** with no concrete current use, including unique takes, aborted attempts, superseded comparisons, intermediates and duplicate exports. Leave source, builds, saves, entire directories, non-video files, tracked media, other agents’ work, user footage and uncertain items untouched. Do not follow links to delete a target.
3. Protect active writes and encodes, current deliverables, working user links and explicitly required evidence. Record the consumer and release event for every temporary exception. Delete the video as soon as its event passes unless another protection applies. Recheck links, the count and free space using the same command. Report the measured change separately from apparent file sizes.

### Current inventory

- The campaign root is `~/coo-verification/beating-1230`. The test project is its `-unity` sibling. Use the existing `feature/beating-visual-overhaul` worktree. The other Beating directories belong to separate work.
- [Shared paths](Shared.txt) are relative to that campaign root. Keep the 161 MP4s that back direct links, the linked cloth GIF and the delivered gameplay ZIP. The ZIP contains the frame-matched library and traces, so it does not need separate copies of its source movies. Six review symlinks reference already protected movies. Update this inventory for new links.
- **Temporary exceptions at B46 start** · None. Never treat an old master as evidence merely because a take appears in the index.
- On 31 December 2026 at 19:59 UTC, removed 735 individual files, comprising 420 MKVs, 314 MP4s and one confirmed 296-frame raw RGB video crop. The initial free space was 32,940,052 KiB. Immediately across deletion it rose from 34,491,324 to 68,011,056 KiB, a measured gain of 33,519,732 KiB. Other work changed the volume between session start and deletion. All shared paths and ZIP entries were verified again.

### Recreate a shot

[Shot index](Shots.tsv) records 418 captured gameplay routes. Each row preserves the original take name, a committed replay revision for its phase, seed, address, local cell, level, tick, camera, weather, original visibility mode, rate and input sequence. Early experiments often ran between commits. Use the take name and retained trace for those variations. The phase revision can reproduce the walk without guaranteeing the pixels of discarded, uncommitted drafts. Interrupted rows preserve the commands issued before termination. See [the delivered film index](../Direction/Evidence/Gameplay.tsv) for exact milestone names and digests.

For example, to replay the full-visibility B43 bank walk from this worktree in the campaign’s idle, disposable verification project, use a fresh output name. The saved row starts at (38,18) in 17,14 on seed 65 at tick 3010, dry daylight, ground level, 1920×1080 and automatic zoom 14.3438. Match the trace before comparing frames 99 and 100. Use full visibility from boot for development. Announce a separate ordinary-sight replay in advance if needed.

~~~sh
export R="$HOME/coo-verification/beating-1230" COO_MAIN="$PWD"
export S="$R/metal" COO_DESIGN=1 COO_BEATING_SEED=65
export COO_MOVIE=1 COO_RATE=60 COO_SYNC=1
label="bank-$(date -u +%Y%m%dT%H%M%SZ)"
awk -F '\t' 'BEGIN {OFS=FS} $1=="Raw43s" && $5=="lee" {print $5,$6,$7,$8,$9,$10,$11,$12}' \
  Docs/ArtReviews/Beating/Recordings/Shots.tsv > "$R/$label.tsv"
python3 Tools/FrameStudy/Beating/stage.py a1d5841ed "$S/project" &&
  bash "$R/build.sh" "$label" &&
  bash "$R/film.sh" "$label" "$label" "$R/$label.tsv" &&
  cmp "$R/Raw43s/lee.tsv" "$R/$label/lee.tsv" &&
  bash Tools/FrameStudy/Beating/export.sh "$R/$label/lee"
~~~

The campaign wrappers are local. [Stage](../../../../Tools/FrameStudy/Beating/stage.py) installs the recorder only in a disposable clone. [Capture](../../../../Tools/FrameStudy/Beating/BeatingFilm.cs) reads the eight columns from `COO_BEATING` and writes to `COO_GROVE_FILM`. For other shots, select the row by take and shot, set its seed, rate and `COO_BURN_TRIAL`, then compare the first mark and trace. For comparison montages use the component walks. The eight-direction demonstration uses the `Teeth35f` rows in compass order from north clockwise. The three sail studies use `Sails37A-lee` through `Sails37C-lee`. Check the temporary exceptions immediately after capture, export and comparison.

### B63 pause check

On 31 December 2026 at 21:45 UTC the repeat inventory found zero additional eligible movies and verified all 163 shared paths. In a separate cleanup requested for assets, removed 357 superseded 1920×1080 PNGs from 12 completed still comparisons. Immediately around that removal, `df -k /System/Volumes/Data` reported 43,160,588 → 43,479,944 KiB free, a net increase of 319,356 KiB. The scratch ledger is `RecordingCare/stills-pause.tsv`. Keep the B63 matched sets and previously linked shots, all live video links, the GIF and the approved delivery ZIP. No temporary video exceptions. The current screenshot recipe and locations are in the [pause record](../README.md#b63--pause-record-31-december-2026). No source artwork, builds, saves, directories, other campaigns or uncertain files were removed.
