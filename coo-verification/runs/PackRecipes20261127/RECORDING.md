# Exact owned-window recording

`record-owned-window.swift` compiles on this machine (macOS 26 / installed Xcode SDK). The compiled `record-owned-window` binary and `--help` were checked. No window listing or recording was performed while preparing it.

1. Identify the existing Unity process PID through the task's authorized inspection tools.
2. Run `/Users/steven/coo-verification/runs/PackRecipes20261127/record-owned-window list PID`. This lists only that PID's shareable windows as JSON and does not activate the application.
3. Select the exact Game window ID from inspected evidence. For a docked Game view, the captured source is the entire Unity editor window; first configure the desired Game presentation through authorized Unity tooling. The helper never guesses a window from its title or size.
4. Run two separate recordings, e.g.:

```sh
/Users/steven/coo-verification/runs/PackRecipes20261127/record-owned-window record PID WINDOW_ID /Users/steven/coo-verification/runs/PackRecipes20261127/gameplay-first.mp4 10 30
/Users/steven/coo-verification/runs/PackRecipes20261127/record-owned-window record PID WINDOW_ID /Users/steven/coo-verification/runs/PackRecipes20261127/gameplay-second.mp4 10 30
```

Replace `PID` and `WINDOW_ID` with verified decimal IDs. Start the meaningful gameplay action after stdout reports `RECORDING_STARTED`. A recording command remains alive until native finalization completes, so launch it as a yielding exec process when actions must run concurrently. Re-list after reopening or replacing a window because IDs can change.

The helper uses ScreenCaptureKit's desktop-independent window filter, matches both Window ID and owner PID, and refuses any fallback or existing output file. It records live H.264 MP4 (or MOV if the extension is `.mov`) using native SCRecordingOutput. It does not use still-image assembly, display capture, app activation, keyboard/mouse actions, system audio, microphone, or cursor capture.

Capture resolution uses the filter's point-to-pixel scale and full content bounds, rounding each dimension up to an even integer for H.264. Aspect ratio is preserved. Duration starts when the native recorder reports recording started. A `.mp4.capture.json` sidecar includes PID, Window ID, title, dimensions, native duration, native file size, and observed complete screen frames.

Screen Recording permission must already permit the invoking executable/host. If macOS denies it, the helper reports failure and does not switch to another capture source. A hidden/minimized/closed source may stop updating; keep the intended window drawable and verify actual output. The helper leaves source rendering and Unity interactions to the caller.

Verify each resulting file with installed tools, substituting the filename:

```sh
/opt/homebrew/bin/ffprobe -v error -show_entries format=duration,size:stream=index,codec_name,codec_type,width,height,avg_frame_rate,nb_frames -of json /Users/steven/coo-verification/runs/PackRecipes20261127/gameplay-first.mp4
/opt/homebrew/bin/ffmpeg -v error -i /Users/steven/coo-verification/runs/PackRecipes20261127/gameplay-first.mp4 -f null -
/opt/homebrew/bin/ffmpeg -v error -ss 3 -i /Users/steven/coo-verification/runs/PackRecipes20261127/gameplay-first.mp4 -frames:v 1 /Users/steven/coo-verification/runs/PackRecipes20261127/gameplay-first-frame.png
```

Inspect at least one decoded frame from each clip and confirm expected Game content and motion across time. Positive filesize or a metadata report alone does not establish useful gameplay evidence.

Recompile if needed:

```sh
xcrun swiftc -swift-version 5 /Users/steven/coo-verification/runs/PackRecipes20261127/record-owned-window.swift -o /Users/steven/coo-verification/runs/PackRecipes20261127/record-owned-window -framework AppKit -framework ScreenCaptureKit -framework AVFoundation -framework CoreMedia
```
