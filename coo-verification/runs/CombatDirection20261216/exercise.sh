set -eu
cd "$(dirname "$0")"
tag=$1;shift
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
test ! -e "$HOME/coo-verification/clone4/Assets/Scripts/BuildOnly"
cmp "$HOME/coo-verification/clone4/ProjectSettings/ProjectSettings.asset" "clone-before-$tag-build.asset"
grep -q 'COO_BUILD_RESULT: Succeeded' "$tag-build.log"
python3 recheck.py
python3 -u target.py "$@"
python3 recheck.py
