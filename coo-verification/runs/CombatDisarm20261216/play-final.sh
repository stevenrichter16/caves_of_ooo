set -eu
d="$HOME/coo-verification/runs/CombatDisarm20261216"
bash "$d/dis-arm.sh" single:one pair-real:both cancelled:cancel
for k in single pair-real; do python3 "$d/finish-play.py" "re-$k" "$k" >"$d/re-$k.log" 2>&1 || { tail -7 "$d/re-$k.log"|cut -c1-170;exit 1; };done
if [ -d "$d/re-single-save" ];then python3 "$d/finish-play.py" re-take re-single >"$d/re-take.log" 2>&1 || { tail -6 "$d/re-take.log"|cut -c1-156;exit 1; };fi
bash "$d/check-traveler.sh"
