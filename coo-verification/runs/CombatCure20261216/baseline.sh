#!/bin/bash
set -eu
d="$HOME/coo-verification/runs/CombatCure20261216"
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone4)
test "$(git rev-parse --short=9 HEAD)" = 17744e883
while read -r f;do
 cmp "$d/last/$f" "$n/$f"
 if [[ "$f" == Assets/Scripts* ]]; then
  git show "HEAD:$f" > "$n/$f"
  git show "HEAD:$f" | cmp - "$n/$f"
 fi
done < "$d/owned"
bash "$d/check.sh" field-baseline 'FieldMedicineTests' > "$d/field-baseline-summary" 2>&1 || :
head -8 "$d/field-baseline-summary"|cut -c1-144
