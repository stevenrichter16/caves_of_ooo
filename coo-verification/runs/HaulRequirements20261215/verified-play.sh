set -eu
for ((i=0;i<205;i++));do if grep -q 'COO_BUILD_RESULT: Succeeded errors=0' run-reviewed;then break;fi;sleep 2;done
grep -q 'COO_BUILD_RESULT: Succeeded errors=0' run-reviewed
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
test ! -e field-coffer
for scene in weak coffer back chest plain sled cargo;do
 if ! python3 -u haulplay.py field "$scene" > "field-$scene.log" 2>&1;then echo "Review $scene";tail -3 "field-$scene.log"|cut -c1-174;else echo "Done $scene";fi
done
python3 -u last-copy.py >last-copy.log 2>&1
tail -2 last-copy.log|cut -c1-191
