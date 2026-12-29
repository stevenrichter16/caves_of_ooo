set -eu
cd "$(dirname "$0")"
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 recheck.py
for m in "$@";do
 w="$ref-$m"
 python3 -u mire.py "$w" "$m" "$ref-step" >"$w.log" 2>&1 || { tail -7 "$w.log"|cut -c1-138;exit 1; }
 tail -2 "$w.log"|cut -c1-164
done
python3 recheck.py
