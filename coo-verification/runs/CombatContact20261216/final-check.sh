set -eu
d=$(dirname "$0")
python3 "$d/recheck.py"
grep -q 'COO_BUILD_RESULT: Succeeded' "$d/green-build.log"
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 "$d/paired.py" final hands feet other left > "$d/final-play.log" 2>&1 || { tail -5 "$d/final-play.log" |cut -c1-177;exit 1; }
grep '^final-' "$d/final-play.log"|cut -c1-192
python3 "$d/keep-location.py" hands feet other left > "$d/reload.log" 2>&1 || { tail -6 "$d/reload.log"|cut -c1-171;exit 1; }
grep '^continued' "$d/reload.log"
python3 "$d/traveler.py" > "$d/isolated.log" 2>&1 || { tail -6 "$d/isolated.log"|cut -c1-176;exit 1; }
tail -1 "$d/isolated.log"
python3 "$d/recheck.py"
