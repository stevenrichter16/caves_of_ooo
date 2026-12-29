set -eu
d="$HOME/coo-verification/runs/CombatConditions20261216"
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
rg -q "COO_BUILD_RESULT: Succeeded" "$d/checked-player-build.log"
test ! -d "$d/release-acid"
if pgrep -f '[.]app/Contents/MacOS/Wellmeet Keeper Field -batchmode' >/dev/null;then exit 1;fi
while read -r f;do cmp "$f" "$d/last/$f";cmp "$f" "$HOME/coo-verification/clone4/$f";done < "$d/owned"
(cd "$d";python3 -u confirm.py release acid wait cloud once frog > confirmed.log 2>&1) || { tail -8 "$d/confirmed.log"|cut -c1-223;exit 1; }
python3 "$d/verdict.py" release > "$d/release-review.txt"
set -eu;test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile";python3 "$d/traveler.py" > "$d/compat.log" 2>&1||{ tail -5 "$d/compat.log"|cut -c1-165;exit 2; };tail -1 "$d/compat.log";python3 "$d/recheck.py"
