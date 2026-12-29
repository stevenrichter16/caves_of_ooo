set -eu
d=$HOME/coo-verification/runs/CombatFrenzy20261216
cl=$HOME/coo-verification/clone4
bash "$d/mirror.sh" "$d"
while read -r f;do cmp "$f" "$cl/$f";done < "$d/owned"
python3 "$d/recheck.py"
bash "$d/check.sh" green '(BerserkEffectTests|SkillActiveAbilityBehaviorTests|DensityCombatTacticsTests|DensityCombatAdversarialTests|PyromancyPortTests|CryomancyHibernateTests|SkillActivatedAbilityTests|HibernatingEffectTests|SkillCrossInteractionTests|PyromancyHeartFlameTests|SpellcraftLeyTapTests|WeakenedStackingAdversarialTests|DensityPhase1DodgeTests|Wsp83EndToEndTests|Wsp84SkillSystemAdversarialTests|EffectRoundTripPrivateStateTests)' >"$d/green-summary" 2>&1 || :
if ! test -s "$d/green.xml";then rg 'error CS' "$d/green.log"|head -4;exit 1;fi
python3 "$d/lookxml.py" green |head -9
bash "$d/build.sh" trial || { rg 'error CS|COO_BUILD_RESULT:' "$d/trial-build.log"|tail -7|cut -c1-152;exit 1; }
