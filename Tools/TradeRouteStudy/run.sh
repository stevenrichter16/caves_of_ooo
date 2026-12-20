#!/bin/sh
# Run outside Assets, with private copies of the .NET runner and generated files.
set -eu
study=$(CDPATH='' cd -- "$(dirname "$0")" && pwd)
COO_REPO=$(CDPATH='' cd -- "$study/../.." && pwd)
export COO_REPO COO_QUIET=1
runner="$COO_REPO/Tools/EditModeRunner"
out=$(mktemp -d "${TMPDIR:-/tmp}/ooo-trade-study.XXXXXXXX")
echo "Study output in $out"
cd "$out"
cp -R "$runner/Stubs" "$runner/Program.cs" "$runner/EditModeRunner.csproj" "$runner/patch.py" .
cp "$study/RouteStudy.cs" "$study/Dispatch.cs" .
if [ "${1:-}" = "--cargo" ]; then
    cp "$study/CargoCrossingAudit.cs" .
fi
cat > tests.props <<'PROPS'
<Project><ItemGroup>
<Compile Include="$(RepoRoot)/Assets/Tests/EditMode/Gameplay/World/DensityLootCensusTests.cs" />
<Compile Include="RouteStudy.cs;Dispatch.cs" />
<Compile Include="CargoCrossingAudit.cs" Condition="Exists('CargoCrossingAudit.cs')" />
</ItemGroup></Project>
PROPS
python3 patch.py
dotnet build -nologo -v q > build.log 2>&1 || { tail -30 build.log; exit 1; }
# A fresh process per experiment isolates all static state.
if [ "${1:-}" = "--cargo" ]; then
    exec dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 --result=CargoCrossings.xml \
        --where "class == CavesOfOoo.Tests.RouteStudyTests and method == CargoCrossings"
fi
if [ "${1:-}" = "--controls" ]; then
    export STUDY_SEEDS=${STUDY_SEEDS:-64,1729}
    exec dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 --result=Controls.xml \
        --where "class == CavesOfOoo.Tests.RouteStudyTests and method == Controls"
fi
for test in Survey Dispatch; do
    dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 --result="$test.xml" \
        --where "class == CavesOfOoo.Tests.RouteStudyTests and method == $test"
done
python3 "$study/summarize.py" "$out"
