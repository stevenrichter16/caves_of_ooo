set -eu
source Tools/CloneVerification/env.sh
r="$HOME/coo-verification/runs/PackedLoanReturns20261214"
while [ ! -f "$r/final-save-compatibility.json" ] || [ ! -f "$r/before-wallet-guard.xml" ] || [ ! -f "$r/final.xml" ] || coo_busy "$COO_CLONES/clone4"; do sleep 2; done
bash "$r/build.sh" release-candidate
python3 -u "$r/return-tests.py" exact-tally talk > "$r/exact-tally.log" 2>&1
python3 -u "$r/check-exact-save.py" > "$r/exact-compat.log" 2>&1
