# Record continuous Unity Game-view video

The verification recorder samples completed rendered Game-view frames in Play Mode, including the player's ordinary menus and HUD. It writes silent H.264 MP4 clips with the actual presentation time of each captured frame. It observes rendering without sending input, changing the game clock, rendering a second camera or accessing game objects for player information.

## Install in the verification clone

Use Python 3.8+ and FFmpeg with libx264 and ffprobe on the same machine. The encoder checks PATH, standard macOS/Homebrew and Unix binary directories. For other installs, set `BLIND_VIDEO_PYTHON`, `BLIND_VIDEO_FFMPEG` and `BLIND_VIDEO_FFPROBE` to the appropriate executable paths in the Editor's launch environment.

With Play stopped, copy `BlindGameVideo.cs` to `Assets/BlindCaptureLocal/BlindGameVideo.cs` and `encode_video.py` to `BlindStudyTools/encode_video.py` at the root of the verification clone. The C# script belongs outside an Editor folder so the recorder can attach to a play-mode object. The `UNITY_EDITOR` guard excludes the component from player builds. Wait for the Editor to compile, then start the attempt with the normal coordinator.

## Operate

With the private attempt adapter installed, use its existing commands from its tools directory:

```sh
python3 drive.py record 0001
python3 drive.py recording-status 0001
python3 drive.py end-recording 0001
```

The direct controls are `BlindGameVideo.StartRecording(absoluteOutputDirectory, 15, 30)`, `BlindGameVideo.Status()` and `BlindGameVideo.StopRecording()`. Keep the Game view rendering and visible. The recorder samples up to the requested rate (8–30 frames per second). Timestamps come from a monotonic clock. A frame gap exceeding two seconds starts a new segment and is recorded in `gaps.tsv`. Calling Stop finalizes the current segment even if the scheduled cut has yet to occur. Background encoders can finish after Play ends.

The adapter stores sessions under `attempts/0001/video/<UTC-start>-<unique-id>/`. At most 24 MiB of compressed source frames or the requested time (5–45 seconds) fills each segment. A display resize also starts a new segment. The default duration is 30 seconds. A high-resolution, detailed Game view can fill the byte limit sooner. Encoder output is at most 1440 pixels wide. Preserve the continuous originals when selecting representative clips.

## Check and recover

A published clip has both `segment-NNNN.mp4` and `segment-NNNN.json`. The receipt lists the original session-relative timestamp of every captured frame, the decoded MP4 frame count and duration check, its dimensions and SHA-256. The encoder publishes the result after ffprobe's decoded timestamps agree with every input timestamp. A finalized input ends in `.frames`. A recording still being written ends in `.open`. A failed encoding keeps its finalized source and writes `.error.txt`; use that intact input to retry after the failed worker exits:

```sh
python3 encode_video.py /absolute/session/segment-0001.frames
ffprobe -v error -select_streams v:0 -count_frames \
  -show_entries stream=codec_name,pix_fmt,nb_read_frames,duration \
  -of default=nw=1 /absolute/session/segment-0001.mp4
```

Pass `--keep-source` on a manual encode to retain the original JPEG stream as well. Each segment is a continuous live capture independently of the coordinator's still-frame requests. Keep descriptions of active input tied to what changed visibly in a clip.
