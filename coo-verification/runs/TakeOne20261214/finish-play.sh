#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/TakeOne20261214"
cd /Users/steven/caves-of-ooo
for args in 'final-pointer click ../AffordableTrade20261214/space-for-one-in-crate' 'final-pad pad ../AffordableTrade20261214/space-for-one-in-crate' 'continued-crate resume final-pad-saved' 'final-pile pile ../AffordableTrade20261214/space-for-one' 'continued-ground resume final-pile-saved'; do
  read -r w k s <<< "$args"
  python3 -u "$r/verify-pickup.py" "$w" "$k" "$s" >> "$r/play-final.log" 2>&1
done
python3 -u "$r/check-final-save.py" > "$r/final-save.log" 2>&1
