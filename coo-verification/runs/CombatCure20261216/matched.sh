#!/bin/bash
set -eu
d="$HOME/coo-verification/runs/CombatCure20261216"
n="$HOME/coo-verification/clone4"
for i in {1..235};do if grep -q "Verified original save" "$d/finish-queued.log";then break;fi;sleep 1;done
grep -q "Verified original save" "$d/finish-queued.log"
python3 "$d/recheck.py"
while read -r f;do cmp "$n/$f" "$f";cmp "$d/last/$f" "$f";done < "$d/owned"
bash "$d/build.sh" paired || { rg "error CS|error |COO_BUILD_RESULT" "$d/paired-build.log"|tail -9|cut -c1-174;exit 1; }
cd "$d"
for n in proof-venom proof-venomcover;do
 python3 medic.py "$n" > "$n.log" 2>&1 || { tail -5 "$n.log";exit 1; }
 tail -1 "$n.log"
done
python3 relief.py check-proof-venom check-proof-venomcover > reloaded-pair.log 2>&1
python3 recheck.py
