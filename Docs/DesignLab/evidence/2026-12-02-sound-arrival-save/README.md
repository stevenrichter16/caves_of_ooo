# Local saved sound-arrival evidence

Production baseline `dd74bdc4f`, unchanged by this qualification. See
[setup and outcomes](../../LOCAL-SOUND-ARRIVAL-SAVE-2026-12-02.md).
Manifest pins source and archive members, including the actual exported gzip,
identity receipt, all logs/XML, successful builds, original-source counter-check,
normal runner inputs and unchanged exclusion metadata.

Six new cases and the linked separate-process export/import pass. Original
arrival source gives two passes/four failures. The restored adjacent selection
has **73 passes and one unresolved allocation failure**. None of these counts
is added to earlier coverage or represented as a full native acceptance result.

Use the recorded SDK/cache environment in `arrival-save-commands.json`, extract
the archive into scratch and point `COO_REPO` to this complete checkout. Then:

```sh
python3 patch.py
dotnet restore EditModeRunner.csproj --configfile NuGet.Config
dotnet build EditModeRunner.csproj --no-restore -p:UseSharedCompilation=false -nodeReuse:false
COO_QUIET=1 dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 \
  --where "$(cat arrival-save-final-selection.txt)" --result=reproduced.xml
```

For process-boundary reproduction, choose a new scratch
`COO_ARRIVAL_RESTART_PATH`, run the explicit
`CavesOfOoo.Tests.DesignLabSoundArrivalSaveTests.ExportSoundArrivalForFreshProcess`
with `--test=<full name>`, wait for process exit, then run
`ImportSoundArrivalInFreshProcess` in a new process with the same environment.
Both must pass; export refuses to overwrite an existing save. The archived
import result records distinct PIDs, with no fixture state copied between them.

To counter-check, temporarily replace the project with
`arrival-save-mutant.csproj.txt`, rebuild, and select the six ordinary new cases
as recorded. Restore the normal project afterward. No Unity APIs beyond the
disclosed stubs, native Continue, independent review or performance claim.
