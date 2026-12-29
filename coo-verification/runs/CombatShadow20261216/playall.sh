set -eu
w=$1
while ! grep -q 'COO_BUILD_RESULT: Succeeded' "$w-build.log";do if grep -Eq 'error CS|COO_BUILD_RESULT: Failed' "$w-build.log";then exit 2;fi; sleep 2;done
for a in 'evade D,D' 'wait Period,Period' 'return D,A' 'fresh fresh';do
 set -- $a
 python3 checkgame.py "$w-$1" "$2" > "$w-$1.log" || { tail -3 "$w-$1.log"|cut -c1-164;exit 1; }
 tail -1 "$w-$1.log"|cut -c1-180
done
sed "s/live-traveler/$w-traveler/g" live-traveler.py > "$w-traveler.py"
python3 "$w-traveler.py" > "$w-traveler.log";tail -1 "$w-traveler.log"|cut -c1-154
python3 recheck.py
