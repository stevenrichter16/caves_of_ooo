#!/bin/bash
set -eu
r="$1"
bash "$r/check.sh" final "$(cat "$r/final-filter")" > "$r/final-summary" 2>&1 || :
python3 "$r/fails.py" "$r/final.xml"
if grep -q 'error CS' "$r/final.log";then exit 1;fi
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$r/build.sh" cache
python3 "$r/traveler.py" >"$r/compatibility.log" 2>&1
bash "$r/play-series.sh" "$r" wild
