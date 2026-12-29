set -eu
cw=$HOME/coo-verification/runs/CombatCrowd20261216
for i in {1..235};do if grep -q 'COO_BUILD_RESULT: Succeeded' "$cw/$1-build.log";then break;fi;sleep 1;done
grep 'COO_BUILD_RESULT: Succeeded' "$cw/$1-build.log"
for x in "${@:2}";do
 w="$1-$x"
 python3 "$cw/crowd.py" "$w" "$x"
 if [[ $x != wall && $x != hidden && $x != pad ]];then python3 "$cw/crowd.py" "loaded-$w" "$x" "$w-save";fi
done
if test ! -d "$cw/live-traveler-traveler-copy";then python3 "$cw/live-traveler.py";fi
python3 "$cw/recheck.py"
