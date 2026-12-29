# Local complete-session disposition evidence

Production baseline `b14f05126`; no runtime changes. See
[setup and results](../../LOCAL-DISPOSITION-SAVE-2026-12-02.md).
The archive and manifest pin runner inputs, all raw receipts, source for the
compiled counter-check, fixture selection metadata and the new test source.

New cases: 4/4. Pre-fix source pair from `754c7c99a`: 2 pass / 2 fail.
Restored focused selection: 31/31, zero skips. These counts overlap.
All builds succeeded before tests ran. No native tool or process was used.

Extract into scratch, set `COO_REPO` to this complete checkout, and follow the
recorded SDK/cache configuration in `disposition-save-commands.json`. Build
successfully before running:

```sh
python3 patch.py
dotnet restore EditModeRunner.csproj --configfile NuGet.Config
dotnet build EditModeRunner.csproj --no-restore -p:UseSharedCompilation=false -nodeReuse:false
COO_QUIET=1 dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 \
  --where "$(cat disposition-save-final-selection.txt)" --result=reproduced.xml
```

The optional counter-check replaces the project with
`disposition-save-mutant.csproj.txt`, rebuilds, and selects
`class =~ /DesignLabDispositionSaveTests/`. Expect two failures. Restore the
normal project afterward. This counter-check fails invalid custody before
saving; it is not evidence of a serializer bug. Native exclusions and stub/hash
limits from the preceding checkpoints remain unchanged.
