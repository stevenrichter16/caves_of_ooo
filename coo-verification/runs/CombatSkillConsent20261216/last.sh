set -eu
z="$HOME/coo-verification/runs/CombatSkillConsent20261216"
for i in {1..160};do if grep -q 'COO_BUILD_RESULT: Succeeded' "$z/label-build.log";then break;fi;sleep 1;done
grep 'COO_BUILD_RESULT: Succeeded' "$z/label-build.log"
python3 "$z/plays.py" label-natural natural
python3 "$z/plays.py" label-reload natural label-natural-saved
python3 "$z/plays.py" prior-continue stack verified-stack-saved
python3 "$z/last-traveler.py"
python3 "$z/recheck.py"
