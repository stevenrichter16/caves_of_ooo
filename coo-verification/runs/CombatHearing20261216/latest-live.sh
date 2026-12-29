set -eu
d=$(dirname "$0")
test -s "$d/green.xml"
rg 'COO_BUILD_RESULT:' "$d/idle-build.log"|tail -1
python3 "$d/recheck.py"
for thing in felt race early late waits pad traveler; do
 case "$thing" in
 race) set -- latest-race.py ;;
 early) set -- circuit.py checked PaleStalker-0-step-r PaleMatriarch-0-step-r ;;
 late) set -- circuit.py checked PaleStalker-6-step PaleMatriarch-6-step ;;
 waits) set -- circuit.py checked PaleStalker-0-wait PaleStalker-6-wait PaleMatriarch-0-wait PaleMatriarch-6-wait ;;
 felt) set -- circuit.py checked PaleMatriarch-0-felt-r PaleStalker-6-felt-r ;;
 pad) set -- circuit.py checked PaleStalker-0-pad PaleMatriarch-6-padfelt ;;
 traveler) set -- latest-traveler.py ;;
 esac
 echo "$(date) $thing"
 python3 "$d/$@" >"$d/latest-$thing.log" 2>&1 || { tail -7 "$d/latest-$thing.log" | cut -c1-230; }
 python3 "$d/recheck.py"
done
