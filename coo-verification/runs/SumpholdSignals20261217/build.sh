#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone4)
source "$HOME/coo-verification/runs/SumpholdSignals20261217/sync.sh"
r="$HOME/coo-verification/runs/SumpholdSignals20261217"
tmp=$(cat "$r/new-player-dir")
echo "$tmp" > "$r/new-player-dir"
test ! -e "$n/Assets/Scripts/BuildOnly"
test ! -e "$n/Assets/Editor/PlayHarnessBuild.cs"
backup="$r/clone-before-${1}-build.asset"
cp "$n/ProjectSettings/ProjectSettings.asset" "$backup"
cleanup(){
  rm -f "$n/Assets/Editor/PlayHarnessBuild.cs" "$n/Assets/Editor/PlayHarnessBuild.cs.meta" "$n/Assets/Scripts/BuildOnly/PlayHarnessKeyDriver.cs" "$n/Assets/Scripts/BuildOnly/PlayHarnessKeyDriver.cs.meta"
  rmdir "$n/Assets/Scripts/BuildOnly"
  rm -f "$n/Assets/Scripts/BuildOnly.meta"
  cp "$backup" "$n/ProjectSettings/ProjectSettings.asset"
}
trap cleanup EXIT
mkdir -p "$n/Assets/Editor" "$n/Assets/Scripts/BuildOnly"
cp "$r/PlayHarnessBuild.cs" "$n/Assets/Editor/"
cp "$r/PlayHarnessKeyDriver.cs" "$n/Assets/Scripts/BuildOnly/"
ulimit -n 16384
COO_BUILD_OUT="$tmp/GroundRecipeEvidence.app" COO_BUILD_PRODUCT="Sumphold Signals" DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib" "$COO_UNITY" -batchmode -nographics -quit -projectPath "$n" -executeMethod PlayHarnessBuild.Mac -logFile "$r/${1}-build.log" >/dev/null 2>&1
rg 'COO_BUILD_RESULT:' "$r/${1}-build.log" |tail -1
