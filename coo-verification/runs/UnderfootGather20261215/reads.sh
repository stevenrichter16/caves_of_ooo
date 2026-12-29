set -eu
cd "$(dirname "$0")"
grep -q 'COO_BUILD_RESULT: Succeeded errors=0' verified-build.log
cmp clone-before-verified-build.asset "$HOME/coo-verification/clone4/ProjectSettings/ProjectSettings.asset"
cmp PlayHarnessKeyDriver.cs unaltered-driver.txt
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
test ! -e "$HOME/coo-verification/clone4/Assets/Scripts/BuildOnly"
test ! -e "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs"
python3 recheck.py
play(){
 python3 -u readproof.py "$@" >"$1.log" 2>&1 || { tail -12 "$1.log"|cut -c1-210;exit 1; }
 tail -2 "$1.log"|cut -c1-168
}
play "$1" eight-soundings
play "$1-again" "$1-after" move
bash playchecks.sh save "$1"
python3 recheck.py
