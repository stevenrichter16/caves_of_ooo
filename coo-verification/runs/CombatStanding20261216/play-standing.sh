set -eu
rr=$HOME/coo-verification/runs/CombatStanding20261216
for i in {1..180};do if grep -q 'COO_BUILD_RESULT: Succeeded' "$rr/$1-build.log";then break;fi;sleep 1;done
grep 'COO_BUILD_RESULT: Succeeded' "$rr/$1-build.log"
for x in cap near tier floor;do
 found=""
 for j in 1 2 3 4 5; do
  w=$1-$x-$j
  python3 "$rr/stand.py" "$w" "$x"
  if test -s "$rr/$w/defended.txt";then found=$w;echo "$found" > "$rr/$1-$x-name";break;fi
 done
 if test -n "$found";then python3 "$rr/stand.py" "again-$found" load "$found-saved";else echo "No earned result $x";fi
done
python3 "$rr/live-traveler.py"
python3 "$rr/recheck.py"
