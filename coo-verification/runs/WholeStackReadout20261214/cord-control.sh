#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
for ((i=0; i<60; i++)); do
 if ! coo_busy "$COO_CLONES/clone4"; then break; fi
 sleep 1
done
clone=$(coo_need_clone clone4)
f=Assets/Scripts/Presentation/UI/InventoryDecisionDetails.cs
cmp "$f" "$clone/$f"
git show HEAD:"$f" > "$clone/$f"
trap 'cp "$f" "$clone/$f"' EXIT
bash "$1/check.sh" prior-cord CommonMaterialsShareACompactFirstReadAndKeepTheFullInstructions
