set -eu
wr=$HOME/coo-verification/runs/CombatRinse20261216
for i in {1..200};do if grep -q 'COO_BUILD_RESULT: Succeeded' "$wr/$1-build.log";then break;fi;sleep 1;done
grep 'COO_BUILD_RESULT: Succeeded' "$wr/$1-build.log"
for x in water bank short glow dark resin;do
 w="$1-$x"
 python3 "$wr/wade.py" "$w" "$x"
 if [[ $x != bank && $x != dark ]];then python3 "$wr/wade.py" "loaded-$w" "$x" "$w-save";fi
done
python3 "$wr/live-traveler.py";python3 "$wr/recheck.py"
