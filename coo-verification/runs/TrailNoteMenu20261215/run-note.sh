#!/bin/bash
set -eu
cd "$(dirname "$0")"
n=$HOME/coo-verification/clone4
test ! -e "$n/Temp/UnityLockfile"
test ! -e "$n/Assets/Editor/PlayHarnessBuild.cs"
test ! -e "$n/Assets/Scripts/BuildOnly/PlayHarnessKeyDriver.cs"
cmp "clone-before-$1-build.asset" "$n/ProjectSettings/ProjectSettings.asset"
grep -q 'COO_BUILD_RESULT: Succeeded' "$1-build.log"
grep -q "'failed': '0'" "$1-brief"
test -z "$(pgrep -f '^.*/Contents/MacOS/Wellmeet Keeper Field -batchmode' || :)"
python3 recheck.py
prove(){
 echo "Testing $2"
 python3 -u noteplay.py "$@" > "$2.log" 2>&1 || { tail -12 "$2.log"|cut -c1-264;exit 1; }
 tail -2 "$2.log"|cut -c1-180
}
prove world "$1-world"
prove back "$1-return" "$1-world-paid"
prove pack "$1-pack"
prove blocked "$1-torch"
bash playchecks.sh save "$1"
python3 recheck.py
