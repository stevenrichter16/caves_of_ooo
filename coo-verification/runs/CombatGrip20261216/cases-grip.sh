#!/bin/bash
set -eu
d="$HOME/coo-verification/runs/CombatGrip20261216"
for spec in "$@";do
 tag=$(echo "$spec"|cut -d: -f2)
 python3 "$d/grip.py" "$spec" > "$d/$tag.log" 2>&1 || { echo "Failed $tag";tail -4 "$d/$tag.log"|cut -c1-163;exit 1;}
 echo "Checked $tag"
 grep -E '^(setup|action|repeat|wait[0-9]|continued|next) Normal [0-9]' "$d/$tag.log" |cut -c1-188|tail -3 || :
done
