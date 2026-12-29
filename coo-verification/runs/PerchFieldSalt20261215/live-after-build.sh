#!/bin/bash
set -eu
cd "$(dirname "$0")"
n=$HOME/coo-verification/clone4
test ! -e "$n/Temp/UnityLockfile"
test ! -e "$n/Assets/Editor/PlayHarnessBuild.cs"
test ! -e "$n/Assets/Scripts/BuildOnly/PlayHarnessKeyDriver.cs"
cmp clone-before-checked-build.asset "$n/ProjectSettings/ProjectSettings.asset"
grep 'COO_BUILD_RESULT: Succeeded' checked-build.log|tail -1
grep -q 'COO_BUILD_RESULT: Succeeded' checked-build.log
grep -q "'failed': '0'" checked-brief
test -z "$(pgrep -f '^.*/Contents/MacOS/Wellmeet Keeper Field -batchmode' || :)"
bash finish-live.sh
