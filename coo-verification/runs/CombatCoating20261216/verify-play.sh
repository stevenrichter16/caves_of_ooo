set -eu
d="$HOME/coo-verification/runs/CombatCoating20261216"
grep -q 'COO_BUILD_RESULT:.*Succeeded' "$d/proof-build.log" 
for seg in play:mire:mire again:loaded-mire:mire play:water:water play:resist:resist play:heal:heal play:injury:injury play:wash:wash again:loaded-water:water again:loaded-heal:heal;do
 name=$(echo "$seg"|cut -d: -f2)
 test ! -e "$d/$name"
 python3 "$d/coat-play.py" "$seg" > "$d/$name.log" 2>&1 || { echo "STOP $name";tail -8 "$d/$name.log"|cut -c1-206;exit 1; }
 echo "$name"
 grep 'Normal [0-9]\+ player=' "$d/$name.log" |tail -3 |cut -c1-196
done
if [ -d "$d/loaded-mire-save" ];then python3 "$d/coat-play.py" again:loaded-clean:loaded-mire > "$d/loaded-clean.log" 2>&1;fi
python3 "$d/traveler-final.py" > "$d/compatibility.log" 2>&1 || { tail -6 "$d/compatibility.log"|cut -c1-175;exit 1;}
tail -1 "$d/compatibility.log"|cut -c1-141
