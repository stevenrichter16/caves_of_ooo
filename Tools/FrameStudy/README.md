# Reproducing the frame study

The [performance report](../../Docs/Verification/FrameStudy/README.md) includes measured results and a sample archive. The scripts build a **disposable** macOS player from a git revision. They use a separate product ID and save root. The scripts keep the editor project, logs and raw samples in a fresh temporary folder outside this checkout. Use the Unity version in ProjectSettings, a working local package setup including the manifest's Unity MCP path, and Python 3.9 or later. Run from the repository root on a Mac with a display.

```sh
COO_RUNS=2 Tools/FrameStudy/run.sh 3490f7292664c71cdf13044d9f3214b7ac678622
COO_RUNS=2 Tools/FrameStudy/run.sh HEAD
COO_COMPARE=1 Tools/FrameStudy/run.sh HEAD
```

Set `COO_UNITY` to override the Unity executable. For a separate uncapped experiment use `COO_UNCAPPED=1` on both builds. Avoid overlays, recording, editor imports, input and background builds during timing. Check the actual resolution, quality, VSync and mode in each run's system.txt. The default settings for the study are a 1920×1080 window, Flat16x24 and the game's own frame pacing.

For the recorded samples, extract samples.zip in a fresh folder and pass run folders to the reporter. It pools frames and verifies the movement coordinates, ticks and event counts. It rejects comparison runs.

```sh
out=$(mktemp -d)
unzip -q Docs/Verification/FrameStudy/samples.zip -d "$out"
python3 Tools/FrameStudy/report.py "$out"/before-*
python3 Tools/FrameStudy/report.py "$out"/after-*
```

## Measurement

- The probe fixes the world seed to 65 only in the archived project. It sends an N keypress and uses the game's zone transition code to stage the player and clock. Travel uses keyboard events, normal turn processing and the normal camera. The script zooms in three steps after each transition. A 650 ms settling interval precedes each scenario.
- `start` samples the settled new game. `shore` and `repaint` use Overworld.0.8.0 at (28,16) and tick 3010. The latter requests 20 full invalidations at 120 ms intervals.
- `rain` and `wade` begin on the same shore at tick 3620. `night` and `walk` start in Overworld.6.5.0 at (31,9) and tick 9010. Each route sends 20 steps about 220 ms apart. The report selects movement frames by a changed world tick, independent of the renderer's decision to do a full or partial pass.
- `melee` places a high-HP GinFrog one square east and calls CombatSystem.PerformMeleeAttack six times at 900 ms intervals. This measures attack calls and their visuals without simulating an entire combat turn. The first call is separated from repeats. The labels cold-hit and repeat-hit denote attempts, regardless of hit roll.
- Frame time spans early Update to the next early Update. It includes rendering, presentation and waits. FPS is 1000 divided by mean frame time. The median uses the midpoint for even samples. Percentiles use nearest rank. Event-only samples have no FPS entry. Compare the 20 ms and 33.33 ms counts as well as the strict 60 Hz budget because presentation timing near 16.67 ms can fluctuate.
- Section timers use Stopwatch around existing code. Input includes Turns. Zone includes world painting, UI and weather. Full Paint includes Fov, Light, BaseCells and Environment. For incremental steps those counters can fall outside Paint, and BaseCells is only instrumented on a full pass. Compare Zone and frame totals across paths. Do not sum nested timers. These are CPU intervals, with no GPU timestamp queries.
- `cells` is the number of environment cells resolved, including neighbors. `envWrites` covers the environment renderer's instrumented writes only. `gc0` is cumulative. Managed byte counters read zero on the tested release player and are unusable for allocation conclusions.
- Comparison mode deliberately performs extra synchronous work. It compares submitted in-bounds world tiles before and after calling RenderZone at the same game state, including sprite or tile identity, per-cell tint and matrix. It skips popup maps and cannot verify arbitrary shader pixels, animated object poses or HUD composition. Every comparison refreshes the reference canvas. Use the separate timed runs to exercise consecutive incremental frames.
