#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/FieldFixesDec13"
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone3)
bash "$r/sync.sh" clone3
out="$HOME/coo-builds/field-fixes-20261213/Caves of Ooo.app"
mkdir -p "$(dirname "$out")"
DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib" "$COO_UNITY" -batchmode -nographics -projectPath "$n" -buildTarget StandaloneOSX -buildOSXUniversalPlayer "$out" -quit -logFile "$r/mac-release.log" >/dev/null 2>&1
rg 'Build Finished, Result' "$r/mac-release.log" | tail -1
codesign --verify --deep --strict "$out"
