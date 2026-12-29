set -eu
d=$(dirname "$0")
while ps -p 10429 -o command= |grep -q 'CombatThaw20261216/run-live.sh evidence';do sleep 1;done
for i in scribe lost rest;do
 if ! test -e "$d/back-$i";then bash "$d/run-live.sh" evidence "back-$i:live-$i-save" || true;fi
done
bash "$d/run-live.sh" evidence move-stick back-stick:move-stick-save || true
python3 "$d/recheck.py"
d="$HOME/coo-verification/runs/CombatRoll20261216"
python3 "$d/roll.py" old-mix > "$d/old-mix.log" 2>&1 || { tail -7 "$d/old-mix.log" |cut -c1-178;exit 1; }
python3 "$d/roll.py" old-acid > "$d/old-acid.log" 2>&1 || { tail -7 "$d/old-acid.log"|cut -c1-178;exit 1; }
