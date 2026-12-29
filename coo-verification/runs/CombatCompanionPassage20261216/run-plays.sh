set -eu
cd "$(dirname "$0")"
for i in {1..165}; do
 if test -s proof-build.log && grep -q 'COO_BUILD_RESULT: Succeeded' proof-build.log && test ! -e "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs";then break;fi
 if test -s fixed-summary && grep -q 'FAIL ' fixed-summary;then head -4 fixed-summary;exit 1;fi
 sleep 2
done
grep 'COO_BUILD_RESULT: Succeeded' proof-build.log
for branch in live legacy wet follow stay defend apart change;do
 name=play-$branch
 python3 verify.py "$name" "$branch" >"$name.log" 2>&1 && { tail -1 "$name.log"|cut -c1-158; } || { echo "check $name";tail -4 "$name.log"|cut -c1-156; }
done
for branch in live legacy wet defend;do
 name=play-$branch
 if test -d "$name-save";then python3 reload.py "$name" > "$name-reload.log" 2>&1 && { tail -1 "$name-reload.log"|cut -c1-150; } || { echo "check reload $name";tail -4 "$name-reload.log"|cut -c1-155; };fi
done
python3 traveler-verified.py > traveler.log 2>&1|| { tail -5 traveler.log|cut -c1-160;exit 1; }
tail -1 traveler.log
python3 recheck.py
