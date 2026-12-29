set -eu
m=$HOME/coo-verification/runs/CombatStanding20261216
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$m/mirror.sh" "$m"
filter='(H1OathTests|H1ClothClaimTests|FactionAITests)'
if [[ "$1" != *red ]];then
 filter='(H1OathTests|H1ClothClaimTests|FactionAITests|FactionDisplayNameTests|OathAdversarialTests|CanonFactionRosterTests|GrantsRepAsFollowerPartTests|ChoirOfferingAccessTests|ReputationTests|EndingRoutesKeptTests|SavedPartContractTests|CombatWitnessTests|GroveLawTests|MessageLogTests|SaveSystemTests|ConcordAccountTests|DialogueActionTests|ConversationActionsTests|HospitalityTests|TentRightTests|CombatSystemTests|CombatSystemSpecTests)'
 bash "$m/build.sh" "$1"
fi
bash "$m/check.sh" "$1" "$filter" > "$m/$1-summary" 2>&1 || :
if [ -s "$m/$1.xml" ];then python3 "$m/lookxml.py" "$1";else rg 'error CS' "$m/$1.log"|head -4|cut -c1-161;exit 1;fi
