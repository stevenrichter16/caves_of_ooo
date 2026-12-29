#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone4)
r="$HOME/coo-verification/runs/LedgerSecondPatch20261213/traveler-compat"
ulimit -n 16384
DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib" "$COO_UNITY" -batchmode -nographics -projectPath "$n" -runTests -testPlatform EditMode -testFilter "$2" -testResults "$r/$1.xml" -logFile "$r/$1.log" >/dev/null 2>&1 || :
python3 Tools/CloneVerification/summarize.py "$r/$1.xml"
