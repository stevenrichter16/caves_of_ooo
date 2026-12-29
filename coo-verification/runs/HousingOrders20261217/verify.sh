set -eu
cd "$HOME/coo-verification/runs/HousingOrders20261217"
for i in {1..220}; do
 if test -s "$1-build.log" && grep -q 'COO_BUILD_RESULT: Succeeded' "$1-build.log" && test -s "$2.log"; then
  python3 -Bu lastcheck.py "$3" > "$3.txt" 2>&1 || { tail -10 "$3.txt"; exit 1; }
  tail -4 "$3.txt"
  python3 -Bu live.py > "$3-safe.txt" 2>&1;head -2 "$3-safe.txt";python3 recheck.py;exit 0
 fi
 if test -s loadedgreen.xml && ! head -2 loadedgreen.xml|grep -q 'failed="0"';then python3 lookxml.py loadedgreen;exit 3;fi
 sleep 1
done
exit 4
