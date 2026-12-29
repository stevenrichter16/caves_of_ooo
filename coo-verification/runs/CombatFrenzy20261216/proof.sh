set -eu
d="$HOME/coo-verification/runs/CombatFrenzy20261216"
cl="$HOME/coo-verification/clone4"
test ! -e "$cl/Temp/UnityLockfile"
test -e "$d/retained.xml"
grep -q '^Verified original save' "$d/trial-run.log"
! grep -q INSPECT "$d/trial-run.log" || exit 12
while read -r f;do cmp "$f" "$cl/$f";cmp "$f" "$d/last/$f";done < "$d/owned"
python3 "$d/recheck.py"
bash "$d/build.sh" proof
cd "$d"
function check_play(){
local prog="$1" name="$2";shift 2
python3 "$prog.py" "$name" "$@" >"$name.log" 2>&1 && tail -1 "$name.log"|cut -c1-120 || { echo "INSPECT $name";tail -3 "$name.log"|cut -c1-135; }
}
check_play playf proof-normal normal
check_play playf proof-wait wait
check_play playf proof-restore normal proof-normal-saved
check_play playf proof-earlier normal before-normal-saved
check_play playf proof-expiry-check normal proof-normal-end
for m in veto warm hibernate;do check_play probe "proof-$m" "$m";done
for m in npc-close npc-wall npc-open;do check_play playf "proof-$m" "$m";done
for m in npc-close npc-wall;do check_play playf "proof-$m-check" normal "proof-$m-saved";done
python3 proof-traveler.py > proof-traveler.log 2>&1
tail -1 proof-traveler.log;python3 recheck.py
