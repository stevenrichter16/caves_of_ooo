set -eu
cd "$(dirname "$0")"
cmp "clone-before-$1-build.asset" "$HOME/coo-verification/clone4/ProjectSettings/ProjectSettings.asset"
grep -q "COO_BUILD_RESULT: Succeeded" "$1-build.log"
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
test ! -e "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs"
for cmd in "$1-g g" "$1-c c" "$1-back resume $1-g-taken";do
 log="${cmd%% *}.log"
 python3 -u groundplay.py $cmd >"$log" 2>&1 || tail -6 "$log"|cut -c1-206
done
bash playchecks.sh save "$1";python3 recheck.py
