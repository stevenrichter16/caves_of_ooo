# Local body-contact arrival evidence

Baseline `640ff2045`; changed production/test hashes and every archive member
are pinned in `manifest.json`. See [results and limits](../../LOCAL-SOUND-ARRIVAL-2026-12-02.md).
The archive contains 70 files, including all failed runs and temporary diagnostic
inputs. SDK 10.0.105/runtime 10.0.5 executes net8.0 with RollForward=Major.
This uses the same disclosed Unity API/presentation stubs, five deterministic
hash substitutions and explicit native-dependent exclusions as preceding local
checkpoints. It is CORE-RUN evidence only.

Focused arrival/body-contact/decoy selection: 58 pass. Original-source counter-
check: one pass, six arrival failures. **Default broad selection: 810 pass and
one unresolved allocation failure in each of two runs.** The changed-runtime
and instrumented 811-pass diagnostics do not substitute for that failed gate.
All builds succeeded before execution; overlapping counts are not additive.

Extract into scratch and set the environment recorded in
`sound-arrival-commands.json`, with `COO_REPO` pointing to this complete checkout.
Build successfully before running:

```sh
python3 patch.py
dotnet restore EditModeRunner.csproj --configfile NuGet.Config
dotnet build EditModeRunner.csproj --no-restore -p:UseSharedCompilation=false -nodeReuse:false
COO_QUIET=1 dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 \
  --where "$(cat sound-arrival-final-selection.txt)" --result=reproduced.xml
```

`sound-arrival-results.json` inventories every result and failure. Diagnostic
plans were recorded before their runs. For the compiled original-source check,
temporarily use `sound-arrival-mutant.csproj.txt`, rebuild, and select
`class =~ /DesignLabSoundArrivalTests/`; expect six failures. Restore afterward.

The instrumented project requires copying
`sound-arrival-instrumented-body-test.cs.txt` to
`Stubs/InstrumentedBodyContactTests.cs`; it excludes only the original test file.
It allocates measurement arrays before the measured interval, samples each query,
and prints afterward while retaining the original assertions. This diagnostic
copy is not game/test source or the normal runner input. Remove it before
restoring/rebuilding the normal project. The runtime-setting diagnostic adds
only `DOTNET_TC_OnStackReplacement=0`. Neither is a required or accepted project
configuration. Root self-review only; independent/native review remain pending.
