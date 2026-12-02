# Design-lab verification

Use the complete lab checkout and override `COO_MAIN` when running the project's
CloneVerification workflow. Never synchronize or run tests in the owner's open
project. The local campaign used `/tmp/coo-design-lab-20261201` as source and
`/tmp/coo-design-verification-20261201/clone` as the disposable Unity project.

Core precheck: select explicit files with `Tools/EditModeRunner/select_tests.py`,
run `patch.py`, gate execution on successful `dotnet build`, then run NUnitLite
with `--workers=1 --where 'class =~ /DesignLab|MachineMaterialProcess|StationQueryParity/'`.
The archived selection manifest omits DesignLabCausalSeamTests: its seed64 vent
is absent under the runner's hash/stub environment. Retain that failed result;
run the five causal cases natively instead. Do not use the native-only scenario
scripts as part of the core claim.

Native Editor fallback (when batch startup cannot obtain licensing IPC): open
only the prepared clone through Unity Hub and route MCP explicitly to its
instance. Verify `Application.dataPath` before any mutation. Pin source while a
run is active. Check current compilation succeeds before every run.

For durable full NUnit XML from MCP, mark the disposable clone with an empty
`.design-lab-verification` file, copy `NativeResultCapture.cs.txt` to
`Assets/Editor/DesignLabLocal/DesignLabNativeResultCapture.cs` **in that clone**,
refresh and wait for compilation. Before each run execute:

```csharp
UnityEditor.SessionState.SetString("DesignLab.ResultPath", "/absolute/new-result.xml");
```

The callback refuses to overwrite receipts and clears its destination after a
run. Missing/empty output is invalid. The marker is also required by the lab's
Play witness launcher. Run `CavesOfOoo.Editor.DesignLabNativeBatch.Launch()` only
after tests and cleanup are idle. It owns temporary saves and restores scenes,
input settings, bootstrap settings and last-save preference through the existing
NativeSaveIsolation workflow. Reports and six captures are written to
`Docs/Verification/DesignLab/evidence/Native/<runId>/` in the clone. Inspect `complete`, the
eight check names, errors, screenshots and restoration; launching is not passing.

For repeatable native class filters see the case manifests and raw XML in the
local evidence directory. Disjoint partition coverage and a whole combined run
are different evidence. Never add overlapping reruns into a larger count.
