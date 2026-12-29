set -eu
r="$HOME/coo-verification/runs/DrinkFreshWater20261214"
for i in {1..160}; do
 if rg -q 'COO_BUILD_RESULT: Succeeded' "$r/water-build.log"; then break; fi
 if rg -q 'error CS|COO_BUILD_RESULT: Failed' "$r/water-build.log"; then exit 2; fi
 sleep 1
done
rg -q 'COO_BUILD_RESULT: Succeeded' "$r/water-build.log"
python3 -u "$r/compare-flasks.py" sill > "$r/sill.log" 2>&1
python3 -u "$r/compare-flasks.py" wellmeet > "$r/wellmeet.log" 2>&1
python3 -u "$r/empty-the-glass.py" > "$r/empty.log" 2>&1
python3 -u "$r/check-final-save.py" > "$r/compat.log" 2>&1
