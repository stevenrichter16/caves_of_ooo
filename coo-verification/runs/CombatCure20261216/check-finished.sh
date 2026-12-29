#!/bin/bash
set -eu
d="$HOME/coo-verification/runs/CombatCure20261216"
cl="$HOME/coo-verification/clone4"
for i in {1..170};do
  if test -s "$d/scenes.log" && test ! -e "$cl/Assets/Editor/PlayHarnessBuild.cs";then break;fi
  sleep 1
done
test -s "$d/scenes.log";test ! -e "$cl/Assets/Scripts/BuildOnly"
while read -r f;do cmp "$f" "$d/last/$f";cmp "$f" "$cl/$f";done < "$d/owned"
arg="($(tr ';' '|' < "$d/filters")|FiftyCombatMedicineTests|DensityEverydayGrammarTests|ParchedGlareTests|CarriedFlaskDrinkingTests|GasPoisonPartTests|ShadeAwningTests|PoisonBalanceRegressionTests|BearTrapBleedingBugClosureTests|InventoryTransactionTests|AcidRinseTests|FieldMedicineSourceTests|DensityEverydayAdversarialTests|FiftyCombatEffectTests|GameAuditConsumableBenchTests|GameAuditMortalDeathAdversarialTests|TonicStatSurge|HealthRestorationTests|FiftyCombatSupplyTests|ThrowCursorInputTests|CombatLog|Treatment|FiftyCombatStatus|StoredTonic|PoisonGasGroundReadoutTests|SavedPartContractTests)"
printf '%s\n' "$arg" > "$d/broad-filter"
bash "$d/check.sh" broad "$arg" > "$d/broad-summary" 2>&1 || :
python3 "$d/lookxml.py" broad|head -15
