set -eu
z="$HOME/coo-verification/runs/CombatSkillConsent20261216"
for i in {1..160};do if grep -q 'COO_BUILD_RESULT: Succeeded' "$z/verified-build.log";then break;fi;sleep 1;done
grep 'COO_BUILD_RESULT: Succeeded' "$z/verified-build.log"
python3 "$z/multi.py" verified-pointer
for x in natural veto low stack cancel empty missing;do
 python3 "$z/plays.py" verified-$x $x
 if [[ $x == natural || $x == low || $x == stack ]];then python3 "$z/plays.py" recheck-$x $x verified-$x-saved;fi
done
python3 "$z/current-traveler.py"
python3 "$z/recheck.py"
