set -eu
r=$(cd "$(dirname "$0")" && pwd)
cd "$r"
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
test ! -e "$HOME/coo-verification/clone4/Assets/Scripts/BuildOnly"
cmp "$HOME/coo-verification/clone4/ProjectSettings/ProjectSettings.asset" "$r/clone-before-verified-build.asset"
grep -q 'COO_BUILD_RESULT: Succeeded' verified-build.log
python3 recheck.py
python3 -u release-proof.py "$@"
python3 recheck.py
