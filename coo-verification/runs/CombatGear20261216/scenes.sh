set -eu
d=$(dirname "$0")
python3 "$d/recheck.py"
grep -q 'COO_BUILD_RESULT: Succeeded' "$d/wide-build.log"
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$d/round.sh" proof auto manual pack
for k in cards mouse pad cancel;do
 python3 "$d/variant.py" "proof-$k" "$k" > "$d/proof-$k.log" 2>&1 && tail -1 "$d/proof-$k.log"|cut -c1-140 || tail -6 "$d/proof-$k.log"|cut -c1-144
done
python3 "$d/traveler.py" >"$d/isolated.log" 2>&1 || tail -5 "$d/isolated.log"
tail -1 "$d/isolated.log"|cut -c1-160
python3 "$d/recheck.py"
