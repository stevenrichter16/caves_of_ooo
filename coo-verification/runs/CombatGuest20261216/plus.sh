set -eu
t=$HOME/coo-verification/runs/CombatGuest20261216
cl=$HOME/coo-verification/clone4
test ! -f "$cl/Temp/UnityLockfile"
bash "$t/mirror.sh" "$t"
bash "$t/check.sh" "$1" '(W3ContentTests|W3HostAdversarialTests|H1OathTests|H1OathAdversarialTests|OathTests|OathAdversarialTests|ConcernWorldTests|ConcernConversationTests|ConcernRegistryTests|GantryGuestClothTests|FirstTentCompositionTests|FirstTentCompositionAdversarialTests|DensityEverydayGrammarTests|W2ContentTests|SavedPartContractTests|StoryletPartTests|TurnManagerTests|SkillActiveAbilityBehaviorTests|BerserkEffectTests|ConcernApproachKindsTests|ConcernConfrontTests|GantryHostOathTests|ConcernHostTests|ConcernContentTests|PlayerReputationTests|H1ClothClaimTests|EffectDescriberTests|CommittedMeleeTests|CompanionCombatTests|FactionManagerTests|KillGoalTests|WorldClockTests|LedgerTests|PlaceConsequencesTests|FoundingTrustTests|EffectRemovalCauseTests)' >"$t/$1-summary" 2>&1 || :
if [ ! -e "$t/$1.xml" ];then rg 'error CS' "$t/$1.log"|head -7|cut -c1-226;exit 1;fi
python3 "$t/lookxml.py" "$1" |head -8
if [ "$2" = build ];then bash "$t/build.sh" "$1";fi
