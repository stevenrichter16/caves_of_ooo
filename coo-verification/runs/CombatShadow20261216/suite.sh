set -eu
m=$HOME/coo-verification/runs/CombatShadow20261216
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$m/mirror.sh" "$m"
filter='(UpperBestiaryTests|CombatIntentReadoutTests|LookQueryServiceTests|CellStatusReadoutTests)'
if [ "$1" != red ];then
 filter='(UpperBestiaryTests|CombatIntentReadoutTests|LookQueryServiceTests|CellStatusReadoutTests|CommittedMeleeTests|WayfarerShadeTests|FlatThreatCueLayerTests|CombatWitnessTests|MessageLogTests|SaveSystemTests|SavedPartContractTests|CampAwningTests|KillGoalTests|ExamineDocumentBuilderTests|TurnManagerTests|H1ClothClaimTests|H1OathTests|OathTests|CombatVisibilityTests|UpperBestiaryAdversarialTests)'
 bash "$m/build.sh" "$1"
fi
bash "$m/check.sh" "$1" "$filter" > "$m/$1-summary" 2>&1 || :
if [ -s "$m/$1.xml" ];then python3 "$m/lookxml.py" "$1";else rg 'error CS' "$m/$1.log"|head -4|cut -c1-161;exit 1;fi
