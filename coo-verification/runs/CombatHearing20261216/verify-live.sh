set -eu
d=$(dirname "$0")
test -s "$d/green.xml"
rg 'COO_BUILD_RESULT:' "$d/after-build.log"|tail -1
python3 "$d/recheck.py"
for thing in race early late waits felt pad traveler; do
 case "$thing" in
 race) set -- race.py ;;
 early) set -- circuit.py final PaleStalker-0-step-r PaleMatriarch-0-step-r ;;
 late) set -- circuit.py final PaleStalker-6-step PaleMatriarch-6-step ;;
 waits) set -- circuit.py final PaleStalker-0-wait PaleStalker-6-wait PaleMatriarch-0-wait PaleMatriarch-6-wait ;;
 felt) set -- circuit.py final PaleMatriarch-0-felt-r PaleStalker-6-felt-r ;;
 pad) set -- circuit.py final PaleStalker-0-pad PaleMatriarch-6-padfelt ;;
 traveler) set -- traveler.py ;;
 esac
 echo "$(date) $thing"
 python3 "$d/$@" >"$d/live-$thing.log" 2>&1 || { tail -7 "$d/live-$thing.log" | cut -c1-230; }
 python3 "$d/recheck.py"
done
