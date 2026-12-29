set -eu
r="$HOME/coo-verification/runs/PackedLoanReturns20261214"
python3 -u "$r/return-tests.py" packed-direct direct > "$r/packed-direct.log" 2>&1
python3 -u "$r/return-tests.py" packed-talk talk > "$r/packed-talk.log" 2>&1
python3 -u "$r/return-tests.py" sill-talk talk sill-counter 52910 > "$r/sill-talk.log" 2>&1
python3 -u "$r/check-final-save.py" > "$r/compat.log" 2>&1
