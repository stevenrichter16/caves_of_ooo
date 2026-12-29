#!/bin/bash
set -eu
cd "$(dirname "$0")"
cl="$HOME/coo-verification/clone4"
grep -q 'COO_BUILD_RESULT: Succeeded errors=0' "$rev-build.log"
cmp "clone-before-$rev-build.asset" "$cl/ProjectSettings/ProjectSettings.asset"
test ! -e "$cl/Temp/UnityLockfile"
test ! -e "$cl/Assets/Editor/PlayHarnessBuild.cs"
test ! -e "$cl/Assets/Scripts/BuildOnly"
cmp PlayHarnessKeyDriver.cs unaltered-driver.txt
python3 recheck.py
for action in "$@";do
 w="$prefix-$action"
 python3 -u castverify.py "$w" "$action" "$prefix-pack-landed" >"$w.log" 2>&1 || { tail -9 "$w.log"|cut -c1-195;exit 1; }
 tail -2 "$w.log" |cut -c1-220
done
