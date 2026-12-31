# Reproducing the frame study

The [performance report](../../Docs/Verification/FrameStudy/Forest/README.md) includes measurements and archived samples. The scripts build a disposable macOS player from a committed game revision with its own product ID and save root. Run from the repository root on a Mac with a display, the Unity version listed in ProjectSettings, working local packages including the manifest's Unity MCP path, and Python 3.9 or later.

## Build and run

Use this checkout's probe for both builds. The baseline for the expanded study is `30d6313a67c7a221b4adbc8853ad7e991f031b5f`.

```sh
COO_RUNS=2 Tools/FrameStudy/run.sh 30d6313a67c7a221b4adbc8853ad7e991f031b5f
COO_RUNS=2 Tools/FrameStudy/run.sh HEAD
COO_COMPARE=1 Tools/FrameStudy/run.sh HEAD
COO_TRAVEL=1 Tools/FrameStudy/run.sh HEAD
```

Each invocation prints the path of a fresh temporary folder containing the archived project, revision, build, logs and `run-*` trial folders. Timing runs also produce a pooled `summary.csv`. The default is one trial in a 1920×1080 window using Flat16x24 and the game's frame pacing. Set `COO_UNITY` to override the Unity executable. For an uncapped experiment set `COO_UNCAPPED=1` on both builds. Check that the hardware, resolution, quality, VSync, frame limit and mode in both `system.txt` files agree. Avoid overlays, recording, input and other builds during timing.

## Analyze existing trials

Pass folders containing `system.txt` and the phase CSVs. Group runs from one revision and pacing configuration per invocation. To compare two builds, set `base` and `candidate` to their respective output folders.

```sh
python3 Tools/FrameStudy/report.py "$base"/run-*
python3 Tools/FrameStudy/report.py --csv "$candidate"/run-*
```

The original eight-phase probe is available at revision `30d6313a6`. The reporter also accepts the original eight-phase sample folders and leaves newer counters blank for those trials. For example, the original archive can be read with the following commands.

```sh
out=$(mktemp -d)
unzip -q Docs/Verification/FrameStudy/samples.zip -d "$out"
python3 Tools/FrameStudy/report.py "$out"/before-*
python3 Tools/FrameStudy/report.py "$out"/after-*
```

For Python analysis, `dict(report.batches(folder))` maps each scenario label to its raw rows. `report.summaries([folder1, folder2])` yields the same dictionaries exported by `--csv`. The reporter checks movement coordinates, tick changes, event counts and crowd size. It rejects comparison runs for timing.

## Scenarios

The probe fixes the world seed to 65 in the archived project, sends an N keypress, and uses the game's zone transitions to stage the player and clock. After each transition it zooms in three steps. Each phase starts after 650 ms of settling.

| Phase | Workload | Event sample |
| --- | --- | --- |
| `start` | Settled new game | |
| `shore` | Overworld.0.8.0 at (28,16), tick 3010 | |
| `repaint` | Twenty full invalidations on the shore, about 120 ms apart | `full` |
| `rain` | Same shore at tick 3620 | |
| `wade` | Twenty steps through the rainy shore | `wade-step` |
| `night` | Overworld.6.5.0 at (31,9), tick 9010 | |
| `walk` | Ten steps east and ten west through the grove | `walk-step` |
| `melee` | Six calls to CombatSystem.PerformMeleeAttack against a high-HP GinFrog, 900 ms apart | `hit` |
| `door` | Twelve alternating opens and closes of an adjacent VillageDoor | `door-toggle` |
| `crowd` | Busy idle with the player and 32 nearby Marlback Scrabblers and Gleaners | |
| `stride` | Sixteen batches moving eight of those creatures one tile per batch | `pack-move` |
| `turn-dagger` | Five keyboard attacks with the starting dagger against a hostile GinFrog | `dagger-turn` |
| `turn-sword` | Five keyboard attacks with a longsword | `sword-turn` |

`COO_TRAVEL=1` selects a separate test of Morrowfast (3.6.0) and Gleaners Cellar (11.10.1) at tick 4010. Each route follows a clear five-cell stretch nearest the center twice in both directions. The reporter checks every position and tick. Check the logged start coordinates agree before comparing revisions.

Travel uses keyboard events, normal turn processing and the normal camera. Each step advances the clock ten ticks. The reporter selects these frames by tick change, regardless of the renderer's full or partial path. The melee, door and crowd events directly exercise the named operations and their visuals with the player stationary. The door, crowd and stride phases require tick 9210 and position (31,9). Both crowd phases require at least 33 active actor views throughout. Active views can include offscreen actors.

The last two trials exercise input, combat and enemy turns. Check the player log for five inputs, five strikes, five weapon poses and five paid frames per weapon. The reporter counts only frames with a clock advance and nonzero input, turn and core attack timers. If a revision cannot stage a weapon, its warning appears in the log and its optional trial may be absent.

## Reading the numbers

- Whole phases include idle intervals. Use the event samples to see hitches that phase averages can hide. A `cold-` row takes the first event of its kind in each trial. A `steady-` row pools subsequent events. Melee retains the labels `cold-hit` and `repeat-hit`. They include attempted attacks regardless of hit roll. Cold here means first in the measured sequence, after scene setup.
- Frame time spans early Update to the next early Update, including rendering, presentation and waits. FPS is 1000 divided by mean frame time for whole phases. The median uses the midpoint for even samples. Percentiles use nearest rank. The over-budget columns count frames strictly longer than 1000/60, 20 and 1000/30 ms. Check all three because presentation near 16.67 ms can fluctuate.
- Section timings use Stopwatch and can overlap. Input includes Turns. Zone includes world painting, UI and weather. Full Paint includes Fov, Light, BaseCells and Environment. Incremental steps can run these sections outside Paint. BaseCells times only full passes. Compare Zone and frame totals across paths. The disposable build enables Unity Frame Timing Stats. `lastGpuMs` is the latest fresh GPU sample. The report uses positive samples from stationary phases only because the GPU measurement arrives later than the frame it describes. The Cell, Surface and Upper timers cover environment resolution, submitted surface comparisons and writes, and raised layers. Swing and BodyRead time melee startup and target sprite sampling.
- `baseCount` counts RenderCell calls. `catalogCount` counts material resolutions. `cells` includes neighbors resolved by the environment renderer. `envWrites` counts only its instrumented writes. `gc0` is cumulative. Managed byte counters read zero on the tested release player and cannot establish allocation costs.

## Validate submitted tiles

`COO_COMPARE=1` runs a separate check before and after a synchronous full RenderZone at the same game state. The reporter requires 68 ordered zero-mismatch results across 20 wading steps, 20 walking steps, 12 door toggles and 16 pack moves. Legacy logs contain 40 movement checks. Recheck one saved log with its matching trial folder.

```sh
python3 Tools/FrameStudy/report.py --check-paint "$check/player-1.log" "$check/run-1"
```

The check covers occupied and empty cells across the 80×25 world tilemaps, including tile or sprite identity, per-cell color and transform. It excludes popup maps. Shader pixels, actor poses and HUD composition need separate visual review. Each comparison refreshes the reference canvas, so use the timed runs to exercise consecutive incremental frames.

## Grovelands light and motion

Run the same route on both revisions using the tools in this checkout. The probe builds a standalone player with the recorded seed, its own save root and the original game controls. Keep any other Unity work and video recording separate from timing when possible.

```sh
COO_GROVE=1 Tools/FrameStudy/run.sh c2bdd13ec
COO_GROVE=1 Tools/FrameStudy/run.sh HEAD
```

For each daylight and night pass the probe enters Overworld.6.5.0 at (35,13), then measures three seconds of rest and seven seconds of walking. The 28 keyboard commands should return to the clearing at ticks 3290 and 9290. The walk summary includes all frames. The step row counts just the frames that change the player's cell. It has no FPS column since these frames are disjoint. The GPU column uses valid samples from stationary phases only.

A creature may block the path. The reporter rejects that run, including a move that costs a turn without reaching the intended cell. Reuse the same executable with a fresh destination to retry. Record the rejected run and the cause. For example, set `build` to the trial folder printed by the script and choose a unique directory below that folder.

```sh
bin=$(find "$build/Study.app/Contents/MacOS" -type f -maxdepth 1 | head -1)
trial=$(mktemp -d "$build/trial.XXXXXX")
COO_STUDY="$trial" COO_GROVE=1 "$bin" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile "$trial/player.log"
python3 Tools/FrameStudy/grove_report.py "$trial"
```

Film in a separate process. Each take saves 384 PNGs per period at 24 fps with a trace of every command, player position and world tick. Idle holds make the recording longer than the timed route. The camera, player, route and starting time remain the same. Ambient animation and other creatures may vary. Use `COO_GROVE_STILLS=1` for a quick check with four images per period. With the same `bin` as above, run the following for each revision.

```sh
film=$(mktemp -d "$build/film.XXXXXX")
COO_GROVE_FILM="$film" "$bin" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile "$film/player.log"
python3 Tools/FrameStudy/check_grove.py "$film"
```

Pass both film directories to `check_grove.py` to compare the traces. Pool valid timing directories from one build by passing them together to `grove_report.py`.

### Regional walks

Set `COO_GROVE_SITE` to run a 28-input walk in a different clearing,
for both timing and film. Use the same location on both builds. Each
player writes `site.txt` beside its traces. The reporters check this
against the known origin and reject mixed locations. Archives without
a marker use the original spring at 6.5.0.

| Seed 65 | Start | Formation |
|---|---|---|
| 6.5.0 | 35,13 | Original spring walk. Watch for combat on the return. |
| 2.8.0 | 39,12 | Spring grove |
| 0.0.0 | 17,10 | Tendril fen |
| 7.5.0 | 42,15 | Fruiting wall |
| 1.1.0 | 34,16 | Composting field |
| 4.0.0 | 10,13 | Composting field beside the yoke tree |
| 4.7.0 | 6,13 | Rectangular walk under the hollow tree. Nearby wildlife can interrupt it. |

```sh
COO_GROVE=1 COO_GROVE_SITE=2.8.0 Tools/FrameStudy/run.sh HEAD
```

Each location starts a fresh game. Reuse the built executable with a
fresh trial folder for the remaining sites. As on the original route,
leave the residents active. Inspect the film if a movement key spent
a turn in combat. Keep rejected trials separate from timing summaries.

### Regional survey

The [regional review](../../Docs/Verification/FrameStudy/Forest/Region/README.md)
uses a separate run of the instrumented player. Point `bin` at the already
built study executable. Use the same instrumenter and table for both revisions.

```sh
output=$(mktemp -d)
COO_GROVE_VIEWS="$PWD/Docs/Verification/FrameStudy/Forest/Region/Sites.tsv" \
COO_GROVE_FILM="$output" "$bin" -screen-fullscreen 0 -screen-width 1920 \
    -screen-height 1080 -logFile "$output/game.log"
test -f "$output/done" && wc -l "$output/visits.tsv"
```

The first three columns give the seed-65 wilderness address and player
coordinates. The remaining columns supply captions. Every gameplay view
finishes before the survey reveals all cells on both levels. The study
records coordinates, visibility counts, world ticks and filenames. The
35-site table produces 140 images and a header row. Keep this session
separate from frame timings and normal saves.

For a different seed, supply `COO_GROVE_VIEW_SEED` with the view table.
The seed override applies only to stills from a table. Walks and timings
continue to use 65. With a single row, set `COO_GROVE_LOOK=x,y` to take
two extra pictures with the Look cursor on a visible object. The neutral
image always comes first. See the [landmark study](../../Docs/Verification/FrameStudy/Forest/Region/Anchors/README.md)
for the exact player positions and Look coordinates.

## Entry timing on the Beating and Sodden walks

The player leaves the sampler disarmed for one Update after preparing each mark, including the previous walk's synchronous CSV export. It checks the new Update timestamp before entering the zone. A completed run records `entryClock=isolated` in system.txt. Each entry still has two full intervals, beginning with the cache lookup and transition frame. This measures entering a zone in the running player, including its first paint and presentation.

Use the same current probe on both commits. The reporter retains older walks for diagnostics, prefixes older cache-labeled entries with `unisolated-` and rejects pairing them with isolated runs. Their export cost cannot reliably be subtracted from an archived interval.
