set -eu
r="$HOME/coo-verification/runs/LooseFood20261214"
for n in $(seq 1 100); do
 if rg -sq 'COO_BUILD_RESULT: Succeeded' "$r/reviewed-build.log"; then break; fi
 sleep 1
done
rg 'COO_BUILD_RESULT: Succeeded' "$r/reviewed-build.log"
python3 -u "$r/latest-play.py" > "$r/latest-play.log" 2>&1
python3 -u "$r/check-final-save.py" > "$r/compat.log" 2>&1
