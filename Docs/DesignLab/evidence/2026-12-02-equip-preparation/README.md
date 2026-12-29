# Local equip-preparation evidence

Baseline `3351ee04d`. [Setup, change and results](../../LOCAL-EQUIP-PREPARATION-2026-12-02.md).
The manifest pins changed source/tests and every archived runner input/receipt.
Initial and compiled-original runs each pass three controls and fail the four
stale-penalty cases. Corrected focus passes seven; final adjacent selection
passes 318 with zero skips. All builds succeeded before execution.

Extract into scratch, set the SDK/cache environment from
`equip-preparation-commands.json`, and point `COO_REPO` at this complete checkout:

```sh
python3 patch.py
dotnet restore EditModeRunner.csproj --configfile NuGet.Config
dotnet build EditModeRunner.csproj --no-restore -p:UseSharedCompilation=false -nodeReuse:false
COO_QUIET=1 dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 \
  --where "$(cat equip-preparation-final-selection.txt)" --result=reproduced.xml
```

For the counter-check, temporarily use `equip-preparation-mutant.csproj.txt`,
rebuild, and select `class =~ /DesignLabEquipPreparationTests/`; expect four
failures. Restore the normal project afterward. The same disclosed native API
stubs, stable-hash substitutions and exact test exclusions remain in force.
No native execution or independent review. The prior sound-arrival allocation
gate is still unresolved and is not included in this focused inventory run.
