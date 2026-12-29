set -eu
s="$HOME/coo-verification/runs/FurnitureAvailability20261214"
cd "$s"
for i in {1..450}; do
  if [ -s furniture-build.log ] && rg -q 'COO_BUILD_RESULT:.*Succeeded' furniture-build.log; then break;fi
  sleep 1
done
rg 'COO_BUILD_RESULT:.*Succeeded' furniture-build.log | tail -1
for name in seat bed busy sill vault; do python3 -u sit-and-rest.py "$name" > "verified-$name.log" 2>&1 || cat "verified-$name.log"; done
python3 check-final-save.py > compat.log 2>&1 || cat compat.log
