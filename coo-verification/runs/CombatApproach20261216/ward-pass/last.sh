set -eu
d="$HOME/coo-verification/runs/CombatApproach20261216"
cl="$HOME/coo-verification/clone4"
for n in {1..90}; do if test -s "$d/ward-fixed-traveler.log" && grep -q 'Verified original save' "$d/ward-fixed-traveler.log" && test -s "$d/ward-confirmed-summary" && ! test -f "$cl/Temp/UnityLockfile"; then break; fi; sleep 2; done
grep 'Verified original save' "$d/ward-fixed-traveler.log"
test ! -f "$cl/Temp/UnityLockfile"
python3 -c 'import sys,xml.etree.ElementTree as E;r=E.parse(sys.argv[1]).getroot();assert int(r.get("failed"))==0 and int(r.get("passed"))>500' "$d/ward-confirmed.xml"
bash "$d/build.sh" ward-confirmed || { rg 'error CS|BuildFailed' "$d/ward-confirmed-build.log" |head -6; exit 1; }
cd "$d"
WARD_LABEL=ward-final- python3 -u ward.py mixed film actor many pack clean > ward-verified-mac.log 2>&1 || { tail -8 ward-verified-mac.log;exit 1; }
python3 -u ward.py reload-ward-final-mixed reload-ward-final-film reload-ward-final-many reload-ward-final-actor reload-ward-final-pack > ward-verified-continue.log 2>&1 || { tail -9 ward-verified-continue.log;exit 1; }
sed "s/rescue-final-/ward-confirmed-/g" traveler-final.py > ward-confirmed-traveler.py
python3 -u ward-confirmed-traveler.py > ward-confirmed-traveler.log 2>&1 || { tail -6 ward-confirmed-traveler.log; exit 1; }
tail -3 ward-confirmed-traveler.log
for opt in book loan study; do
 python3 -u ward-lesson.py "$opt" > "ward-learn-$opt.log" 2>&1 || tail -5 "ward-learn-$opt.log"
done
