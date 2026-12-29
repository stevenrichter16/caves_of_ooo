#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/TakeOne20261214"
for args in 'working-pointer click ../AffordableTrade20261214/space-for-one-in-crate' 'working-pad pad ../AffordableTrade20261214/space-for-one-in-crate' 'resume-control resume working-pad-saved'; do
  read -r w k s <<< "$args"
  python3 -u "$r/verify-pickup.py" "$w" "$k" "$s" >> "$r/controls-live.log" 2>&1
done
