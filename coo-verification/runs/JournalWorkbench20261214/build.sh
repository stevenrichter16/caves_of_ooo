#!/bin/bash
set -eu
r=$(dirname "$0")
test ! -e Assets/Scripts/BuildOnly
test ! -e Assets/Editor/PlayHarnessBuild.cs
cp ProjectSettings/ProjectSettings.asset "$r/harness-original-settings.asset"
cleanup(){
  rm -f Assets/Editor/PlayHarnessBuild.cs{,.meta} Assets/Scripts/BuildOnly/PlayHarnessKeyDriver.cs{,.meta} Assets/Scripts/BuildOnly.meta
  rmdir Assets/Scripts/BuildOnly
  cp "$r/harness-original-settings.asset" ProjectSettings/ProjectSettings.asset
}
trap cleanup EXIT
mkdir -p Assets/Scripts/BuildOnly
cp "$r/PlayHarnessBuild.cs" Assets/Editor/
cp "$r/PlayHarnessKeyDriver.cs" Assets/Scripts/BuildOnly/
ulimit -n 16384
COO_BUILD_OUT="$r/RouteQuotes.app" COO_BUILD_PRODUCT="Journal Workbench" DYLD_INSERT_LIBRARIES=/Users/steven/caves-of-ooo/Tools/PlayHarness/nohid.dylib /Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity -batchmode -nographics -projectPath "$PWD" -quit -executeMethod PlayHarnessBuild.Mac -logFile "$r/harness-build.log" >/dev/null 2>&1
rg COO_BUILD_RESULT "$r/harness-build.log" |tail -1
