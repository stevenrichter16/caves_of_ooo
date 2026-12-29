#!/bin/bash
set -eu
cd "$(dirname "$0")"; dir="$HOME/coo-verification/clone4"
n="${1:?}";id="${2:?}"
grep -q "COO_BUILD_RESULT: Succeeded" "$n-build.log"
test ! -e "$dir/Assets/Editor/PlayHarnessBuild.cs";test ! -e "$dir/Temp/UnityLockfile"
cmp "clone-before-$n-build.asset" "$dir/ProjectSettings/ProjectSettings.asset"
python3 recheck.py
result=0
python3 -u fieldproof.py "$id" >"$id.log" 2>&1 || { tail -8 "$id.log"|cut -c1-148;result=1; }
grep '^receipt' "$id.log" |cut -c1-107|tail -10
python3 -u gearcheck.py "$id-gear" room-taken >"$id-gear.log" 2>&1 || { tail -7 "$id-gear.log"|cut -c1-145;result=1; }
bash playchecks.sh save "$id"
python3 recheck.py
exit "$result"
