set -eu
q="$HOME/coo-verification/runs/StoredProvisions20261214"
for i in {1..180}; do
 if rg -q 'COO_BUILD_RESULT: Succeeded' "$q/stored-build.log"; then break;fi
 if rg -q 'error CS|COO_BUILD_RESULT: Failed' "$q/stored-build.log";then exit 2;fi
 sleep 1
done
rg -q 'COO_BUILD_RESULT: Succeeded' "$q/stored-build.log"
python3 -u "$q/eat.py" chest > "$q/chest.log" 2>&1
python3 -u "$q/eat.py" box > "$q/campbox.log" 2>&1
python3 -u "$q/check-final-save.py" > "$q/compat.log" 2>&1
