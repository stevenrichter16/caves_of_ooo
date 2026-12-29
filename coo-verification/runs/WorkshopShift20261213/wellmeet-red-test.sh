#!/bin/bash
set -eu
cd /Users/steven/caves-of-ooo
source Tools/CloneVerification/env.sh
shift_dir=/Users/steven/coo-verification/runs/WorkshopShift20261213
clone=$(coo_need_clone clone)
[ ! -e "$shift_dir/$2.xml" ]
for d in Assets Packages ProjectSettings; do rsync -a --delete --exclude 'InitTestScene*' "$d/" "$clone/$d/"; done
git show HEAD:Assets/Resources/Content/Data/PlaceDemands.json > "$clone/Assets/Resources/Content/Data/PlaceDemands.json"
DYLD_INSERT_LIBRARIES="$PWD/Tools/PlayHarness/nohid.dylib" "$COO_UNITY" -batchmode -nographics -projectPath "$clone" -runTests -testPlatform EditMode -testFilter "$1" -testResults "$shift_dir/$2.xml" -logFile "$shift_dir/$2.log" >/dev/null 2>&1 || :
python3 Tools/CloneVerification/summarize.py "$shift_dir/$2.xml"
