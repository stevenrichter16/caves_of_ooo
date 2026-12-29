# Local partial-drop preparation and custody evidence

Baseline `754c7c99a`; CORE-RUN only. See
[findings and limits](../../LOCAL-PARTIAL-DROP-2026-12-02.md).
`core-receipts.tar.gz` retains passing/failing receipts, two incorrect test
snapshots involving automatic equipment, the intermediate implementation,
the original source pair, runner inputs and explicit fixture selections.
`manifest.json` pins each raw member and the final changed source files.

Authoritative final receipts:

- `partial-drop-qualified.xml`: 800 passed, zero skipped.
- `partial-drop-qualified-mutant.xml`: 4 passed / 7 failed from 11 new cases.
  The rollback pickup case counts 4 daggers where only 3 should remain.

The earlier `partial-drop-final.xml` is an earlier test snapshot, not the final
qualification. Do not add overlapping counts. Native and independent review
are pending; API stubs and stable-hash substitutions do not establish engine
or seed parity. Two TradeUI cases are omitted exactly, with hashes in
`partial-drop-transfer-selection.json`. Original source tests remain intact.
Prior lifecycle/quantity native exclusions and extracted helpers are pinned
by their separately named selection metadata in the archive.

Extract into scratch, set `COO_REPO` to this complete checkout, and use the
recorded SDK/cache settings. Exact arguments and environment are in
`partial-drop-commands.json`. Execute tests only after successful build:

```sh
python3 patch.py
dotnet restore EditModeRunner.csproj --configfile NuGet.Config
dotnet build EditModeRunner.csproj --no-restore -p:UseSharedCompilation=false -nodeReuse:false
COO_QUIET=1 dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 \
  --where "$(cat partial-drop-final-selection.txt)" --result=reproduced.xml
```

For the counter-check, preserve the normal project, replace it with
`partial-drop-mutant.csproj.txt`, rebuild successfully and select
`class =~ /DesignLabPartialDropTests/`. Expect seven failures. Restore the
normal project before later verification. The archived original StackerPart
and DropPartialCommand were byte-checked against baseline Git.
