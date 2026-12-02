# Commands and native routing

Baseline:386283b77a18dc2a5eac2ab0fc6aa323ccb7bdb4. See owned-source-sha256.txt.

Core commands, with COO_REPO=/tmp/coo-design-lab-20261201,
DOTNET_CLI_HOME=/tmp/coo-dotnet-cli and NUGET_PACKAGES=/Users/steven/.nuget/packages:

```
python3 Tools/EditModeRunner/patch.py
dotnet build Tools/EditModeRunner/EditModeRunner.csproj --no-restore -nologo -v q -p:UseSharedCompilation=false -nodeReuse:false
dotnet Tools/EditModeRunner/bin/Debug/net8.0/EditModeRunner.dll --workers=1 --where 'class =~ /DesignLab|MachineMaterialProcess|StationQueryParity/' --result=/tmp/coo-design-verification-20261201/results/core-final-02.xml
python3 -m unittest discover -s Tools/DesignLab -p 'test_*.py' -v
```

Native clone creation: source Tools/CloneVerification/env.sh with
COO_MAIN=/tmp/coo-design-lab-20261201 and COO_CLONES=/tmp/coo-design-verification-20261201;
coo_sync "$COO_CLONES/clone" only while clone was idle/stopped. Full source checkout
is not sparse. Later explicitly copied only owned changed source files while
no native test was running. Packages/ProjectSettings and the workflow's four
ArtSource folders were initially synchronized as specified by coo_sync.

Terminal batch startup failed before compilation. Unity Hub opened the prepared
clone. MCP set_active_instance=clone@1d0eb21d566095a0; project_info confirmed
/private/tmp/coo-design-verification-20261201/clone. Native tests used run_tests
EditMode with exact fixture names reflected in each XML's full case identities.
Set DesignLab.ResultPath in SessionState before each final run; marked-clone
NativeResultCapture writes full NUnit XML. Earlier *leaves.xml and comparator
A/original-mutant receipts are raw ITestResultAdaptor.ToXml exports wrapped in
<test-results>, not fabricated NUnit summaries. Their leaf case names/results
are authoritative. Native shared-01 is empty/INVALID; shared-02 replaces it.

For compiler and import diagnostics see archived Editor logs. Current session's
MCP reconnect warnings are not game assertion failures. No native run is accepted
from a failed compile; the Activate access error was fixed and Editor reopened
before final native case execution.

Native final filter (136 cases): DesignLabVisibleStationTests,
DesignLabActionExplorationTests, DesignLabEmergencyChoiceTests,
DesignLabCausalSeamTests, MachineMaterialProcessActionTests,
MachineMaterialProcessPlanTests, StationQueryParityTests; all prefixed
CavesOfOoo.Tests. Final job: 9c18f966e0e44191a52417dcf300248b.
The final test DLL was compiled at 2026-12-02T01:43:59.954591Z and reflection
confirmed the newly added mutable-readiness method before execution.

Run NativeBatch only after checking marker, project, compilation, no active
TestRunnerApi run and idle play state. `DesignLabNativeBatch.Launch()` was used
for both Play attempts. The successful run is cde4030d73ba4e79ae0b1367bc3a0cf6.
Six PNGs/report are copied unchanged into play/. cleanup.json transcribes the
post-teardown live boolean comparisons; it does not reveal personal save IDs.
