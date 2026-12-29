set -eu
m=$HOME/coo-verification/runs/CombatCrowd20261216
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$m/mirror.sh" "$m"
filter='(SkillImpactTests|CudgelSlamTests)'
if [[ "$1" != *red ]];then
 filter='(SkillImpactTests|CudgelSlamTests|CudgelGroundPoundTests|CudgelChargingStrikeTests|CudgelDisarmTests|ShortBladesBackstabTests|CombatSystemTests|CombatSystemSpecTests|FiftySecondCombatAdversarialTests|FiftySecondCombatSkillTests|DitchMateSlamTests|MessageLogTests|CombatWitness|StunnedEffectSaveTests|OnHitSkillEffectsTests|FloatingCombatTextTests|CombatAuditBugfixAdversarialTests|SaveSystemTests|SavedPartContractTests|DestructionSystemTests|MultiCellAbility)'
 bash "$m/build.sh" "$1"
fi
bash "$m/check.sh" "$1" "$filter" > "$m/$1-summary" 2>&1 || :
if [ -s "$m/$1.xml" ];then python3 "$m/lookxml.py" "$1";else rg 'error CS' "$m/$1.log"|head -4|cut -c1-161;exit 1;fi
