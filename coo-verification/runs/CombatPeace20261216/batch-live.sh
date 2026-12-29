#!/bin/bash
set -eu
d="$HOME/coo-verification/runs/CombatPeace20261216"
while ps -p 70121 -o command= | grep -Fq "$d/proof.py"; do sleep 1; done
for spec in hit:hit:long rival:rival:stay cancel:cancel hunt2:check:hunt walk2:check:follow bolt2:check:hit rival2:check:rival;do
 tag="${spec%%:*}";python3 "$d/proof.py" "$spec" > "$d/b-$tag.log" 2>&1 || { echo "$tag failed";tail -3 "$d/b-$tag.log"|cut -c1-160;continue; };echo "$tag completed"
done
python3 "$d/traveler-final.py" > "$d/compatibility.log" 2>&1 || { tail -6 "$d/compatibility.log"|cut -c1-198;exit 1; }
tail -1 "$d/compatibility.log"|cut -c1-200
