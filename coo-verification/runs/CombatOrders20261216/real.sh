set -eu
r=$(dirname "$0")
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
rg -q 'COO_BUILD_RESULT: Succeeded' "$r/$1-build.log"
shift;file=$1;shift
python3 "$r/verify-orders.py" "$@" > "$r/$file.log" 2>&1 || { tail -9 "$r/$file.log"|cut -c1-350;exit 1; }
grep '^Run ' "$r/$file.log"|tail -8;python3 "$r/recheck.py"
