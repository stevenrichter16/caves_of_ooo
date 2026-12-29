# Local pre-launch split-refund evidence

Baseline `05b8e4194`; CORE-RUN only. See
[question, findings and limits](../../LOCAL-THROW-SPLIT-REFUND-2026-12-02.md).
The archive retains raw passing and failing receipts, failed compilation,
the invalid fire-clay test, the intermediate stale-penalty implementation,
original source for the compiled counter-check, final runner inputs and
extraction metadata. `manifest.json` pins all 67 members and changed sources.
No binaries, package cache or owner project files are included.

The final result is `throw-split-qualified.xml`: **725 passed, zero skipped**.
The final original-source counter-check is `throw-split-penalty-mutant.xml`:
**5 passed, 11 failed**, from 16 new cases. Prior receipts describe earlier
snapshots; do not substitute them for final verification or sum their counts.

Extract into a scratch directory and set `COO_REPO` to this source checkout.
The recorded SDK is 10.0.105, running the net8 runner with major roll-forward.
Use the archived offline NuGet configuration and available package cache.
`throw-split-commands.json` records actual command arguments, environment and
working directory. Run the test command only if build succeeds:

```sh
python3 patch.py
dotnet restore EditModeRunner.csproj --configfile NuGet.Config
dotnet build EditModeRunner.csproj --no-restore -p:UseSharedCompilation=false -nodeReuse:false
COO_QUIET=1 dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 \
  --where "$(cat throw-split-final-selection.txt)" --result=reproduced.xml
```

To reproduce the original-source counter-check, save the normal project file,
replace it with `throw-split-mutant.csproj.txt`, rebuild successfully, then
select `class =~ /DesignLabThrowSplitRefundTests/`. Expect 11 failures from
the final 16 cases. Restore the normal project before further qualification.
Both archived original source files were byte-checked against baseline Git.

`throw-split-quantity-selection.json` pins exact copied source and omissions:
eight CraftRestorationRefreshesAfterEveryRestoredQuantity cases and two
MissingOutputRestoresTinkerStackIngredientPenalty cases require native log
assertions. `delivery-throw-selection.json` records the two native-fixture
lifecycle exclusions. No selected assertion was rewritten. Native-dependent
GameAuditSplitIdentityTests and WeaponUnitTests were not qualified by this run.
Shared fixtures/probes are extracted verbatim and their hashes recorded.
Deterministic hash substitutions are not Unity seed parity. Independent
review, native play, full native regressions and profiling remain pending.
