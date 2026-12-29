#!/bin/bash
set -eu
cd /Users/steven/caves-of-ooo
source Tools/CloneVerification/env.sh
n=$(coo_need_clone "$1")
r="$HOME/coo-verification/runs/FieldFixesDec13"
for d in Assets Packages ProjectSettings; do rsync -a --delete --exclude 'InitTestScene*' "$d/" "$n/$d/"; done
cp "$r/CurrentTravelerProbe.cs" "$n/Assets/Tests/EditMode/Gameplay/CurrentTravelerProbe.cs"
COO_FIX_RUN="$r" DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib" "$COO_UNITY" -batchmode -nographics -projectPath "$n" -runTests -testPlatform EditMode -testFilter "$2" -testResults "$r/$3.xml" -logFile "$r/$3.log" >/dev/null 2>&1 || :
rg 'error CS' "$r/$3.log" | head -5 || :
python3 Tools/CloneVerification/summarize.py "$r/$3.xml"
