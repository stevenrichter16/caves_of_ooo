set -eu
m=$HOME/coo-verification/runs/CombatSkillConsent20261216
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$m/mirror.sh" "$m"
filter='(DensityEverydayGrammarTests|AxeRendArmorTests|ShatterArmorEffectTests|DirectedMeleeTargetingTests)'
if [[ "$1" != *red ]];then
 filter='(DensityEverydayGrammarTests|AxeRendArmorTests|ShatterArmorEffectTests|DirectedMeleeTargeting|Wsp83EndToEndTests|SkillActiveAbilityBehaviorTests|SkillActivatedAbilityTests|EffectDescriberTests|EffectRemovalCauseTests|TurnManagerTests|SaveSystemTests|SavedPartContractTests|EquipmentComparisonAdversarialTests|InventoryLedgerViewTests|DensityPhase1DodgeTests|SlotArmorComparison|CombatSystemSpecTests|BodyPartSystemTests|CombatAuditBugfixAdversarialTests|ProtectionReadoutTests|CombatArmor|ArmorLocation|ArmorValue|InventoryScreenDataTests|MessageLogTests|CombatSystemTests|CombatWitnessTests|CudgelConkTests|ShatteringBlows|ShatteredRime|VerdigrisBloom|CudgelSlamTests|AxeHookAndDragTests|SkillRegistryTests)'
 bash "$m/build.sh" "$1"
fi
bash "$m/check.sh" "$1" "$filter" > "$m/$1-summary" 2>&1 || :
if [ -s "$m/$1.xml" ];then python3 "$m/lookxml.py" "$1";else rg 'error CS' "$m/$1.log"|head -4|cut -c1-161;exit 1;fi
