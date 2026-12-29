set -eu
cd "$HOME/coo-verification/runs/CombatGuest20261216"
w=$1
python3 cross.py "$w-road" > "$w-road.log"
tail -1 "$w-road.log"|cut -c1-230
for run in "natural $w-road-return" "empty" "earned" "person" "snake" "expire" "reload $w-empty-saved" "reload $w-earned-saved" "reload $w-person-saved" "reload $w-expire-saved"; do
 set -- $run
 name="$w-$1"
 if [ "$1" = reload ];then name="$2-check"; fi
 python3 controlled.py "$name" "$@" > "$name.log"
 echo "$name"
 tail -1 "$name/guest.txt"|cut -c1-235
done
python3 live-traveler.py > traveler.log;tail -1 traveler.log|cut -c1-148
python3 recheck.py
