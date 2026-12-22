#!/bin/sh
# Isolated investigator pre-check. Never opens Unity or the simulator stores.
set -eu
umask 077
cd "$(dirname "$0")/.."
COO_REPO=$(git rev-parse --show-toplevel)
export COO_REPO
cache=${NUGET_PACKAGES:-"$HOME/.nuget/packages"}
dir=$(mktemp -d "${TMPDIR:-/tmp}/coo-worker.XXXXXXXX")
echo "Retaining runner, NUnit results and build logs in $dir"
mkdir "$dir/home" "$dir/packages"
cp -R ../EditModeRunner "$dir/run"
export HOME="$dir/home" DOTNET_CLI_HOME="$dir/home" TMPDIR="$dir/home"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=1
export DOTNET_NOLOGO=1 MSBUILDDISABLENODEREUSE=1 UseSharedCompilation=false
export NUGET_PACKAGES="$dir/packages" COO_QUIET=1
for dep in nunit/3.14.0 nunitlite/3.14.0 newtonsoft.json/13.0.3 microsoft.netcore.app.ref \
    microsoft.aspnetcore.app.ref microsoft.netcore.app.host.osx-arm64 \
    microsoft.netcore.app.host.linux-x64 netstandard.library microsoft.netcore.platforms
do
    [ -d "$cache/$dep" ] || continue
    mkdir -p "$NUGET_PACKAGES/$(dirname "$dep")"
    cp -R "$cache/$dep" "$NUGET_PACKAGES/$dep"
done
cd "$COO_REPO"
python3 "$dir/run/select_tests.py" Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests*.cs \
    Assets/Tests/EditMode/Gameplay/World/DensityLootCensusTests.cs \
    Assets/Tests/EditMode/Gameplay/World/Travel/RoadsideTests*.cs \
    Assets/Tests/EditMode/Gameplay/AI/FirstHourAmbushSaveTests.cs \
    Assets/Tests/EditMode/Gameplay/World/Travel/JourneyBindingTests.cs \
    Tools/PlayerSimulator/Review/WorkerChecks.cs
cd "$dir/run"
echo '<configuration><packageSources><clear/></packageSources></configuration>' > NuGet.Config
python3 patch.py
dotnet --version
dotnet build --disable-build-servers --configfile NuGet.Config -nologo -v q > build.log 2>&1 || {
    tail -15 build.log
    exit 2
}
status=0
for pattern in Pilot Curing
do
    dotnet bin/Debug/net8.0/EditModeRunner.dll --workers=1 --result="$pattern.xml" \
        --where "class =~ /TradeFoundingTests/ and method =~ /^$pattern/" > "$pattern.log" 2>&1 || status=1
    grep -E 'Failed :|Error :|Overall result|Test Count' "$pattern.log" || tail -15 "$pattern.log"
done
exit "$status"
