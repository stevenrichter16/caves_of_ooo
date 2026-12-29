#!/bin/bash
set -eu
d="$HOME/coo-verification/runs/CombatCure20261216"
n="$HOME/coo-verification/clone4"
for i in {1..320};do if test -s "$d/display-red-summary";then break;fi;sleep 1;done
test -s "$d/display-red.xml";python3 "$d/lookxml.py" display-red|head -9
python3 "$d/readout.py"
git diff --check -- $(cat "$d/owned")
bash "$d/mirror.sh" "$d"
while read -r f;do cmp "$n/$f" "$f";cmp "$d/last/$f" "$f";done < "$d/owned"
python3 "$d/recheck.py"
bash "$d/build.sh" proof || { rg 'error CS|error |COO_BUILD_RESULT' "$d/proof-build.log"|tail -9|cut -c1-174;exit 1; }
bash "$d/proofplay.sh" > "$d/proof-results.log" 2>&1 &
play=$!
bash "$d/check.sh" confirmed '(FiftyCombatAdversarialTests|FieldMedicineTests|FieldMedicineAdversarialTests|FiftyCombatMedicineTests|TonicExamineServiceTests|StoneskinEffectTests|PoisonBalanceRegressionTests|GasStunConfusionTests|ParchedGlareTests|DensityEverydayGrammarTests|StatusEffectTests|ElectrifiedEffectTests|TonicEffectFactoryTests)' > "$d/confirmed-summary" 2>&1 || :
python3 "$d/lookxml.py" confirmed|head -12
wait "$play";cat "$d/proof-results.log"
