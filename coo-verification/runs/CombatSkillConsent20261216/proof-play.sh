set -eu
z="$HOME/coo-verification/runs/CombatSkillConsent20261216"
for i in {1..160};do if grep -q 'COO_BUILD_RESULT: Succeeded' "$z/proof-build.log";then break;fi;sleep 1;done
grep 'COO_BUILD_RESULT: Succeeded' "$z/proof-build.log"
for x in natural veto low stack cancel empty missing;do
 python3 "$z/plays.py" proof-$x $x
 if [[ $x == natural || $x == low || $x == stack ]];then python3 "$z/plays.py" reload-$x $x proof-$x-saved;fi
done
python3 "$z/live-traveler.py"
python3 "$z/recheck.py"
