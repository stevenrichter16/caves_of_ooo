#!/bin/bash
set -eu
cd "$(dirname "$0")"
clone="$HOME/coo-verification/clone4"
grep 'COO_BUILD_RESULT: Succeeded errors=0' visible-build.log | tail -1
grep -q 'COO_BUILD_RESULT: Succeeded errors=0' visible-build.log
cmp clone-before-visible-build.asset "$clone/ProjectSettings/ProjectSettings.asset"
test ! -f "$clone/Temp/UnityLockfile"
test ! -e "$clone/Assets/Editor/PlayHarnessBuild.cs"
test ! -e "$clone/Assets/Scripts/BuildOnly"
cmp unaltered-driver.txt PlayHarnessKeyDriver.cs
python3 recheck.py
for t in "$@";do
  name="$suffix-$t"
  python3 -u carrier-live.py "$name" "$t" "$suffix-c-paid" >"$name.log" 2>&1 || { tail -10 "$name.log"|cut -c1-266;exit 1; }
  grep -E "^(PASS|input=Normal)" "$name.log"|cut -c1-230 |tail -2
done
