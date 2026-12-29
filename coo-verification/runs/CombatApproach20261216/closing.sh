set -eu
d="$HOME/coo-verification/runs/CombatApproach20261216"
cl="$HOME/coo-verification/clone4"
for i in {1..150};do
  if test -s "$d/traveler-results.log" && grep -q 'Verified original save' "$d/traveler-results.log";then break;fi
  sleep 2
done
grep 'Verified original save' "$d/traveler-results.log"
test ! -f "$cl/Temp/UnityLockfile"
bash "$d/mirror.sh" "$d"
bash "$d/check.sh" concise 'AbilityDetailsTests|AbilityClarityTests|ElementalPortTests|WardGleamRecordsEachActualEquipmentCleanseAtTheCasterAndRefusesWhenClean|CudgelChargingStrikeTests|AdjacentAttackConfirmationTests' > "$d/concise-summary"
head -3 "$d/concise-summary"
python3 -c 'import sys,xml.etree.ElementTree as E;r=E.parse(sys.argv[1]).getroot();assert int(r.get("failed"))==0 and int(r.get("passed"))>25' "$d/concise.xml"
test ! -f "$cl/Temp/UnityLockfile"
bash "$d/build.sh" concise || { rg 'error CS|BuildFailed' "$d/concise-build.log"|head -4;exit 1; }
cd "$d";sed "s/n.archive(j,'yard-save')/n.archive(j,'shorter-card-save')/" yard.py > shorter.py
python3 -u -c "import shorter; shorter.study('shorter-card')" > shorter-results.log
python3 -u ward.py mixed clean actor many pack > ward-results.log 2>&1 || { tail -10 ward-results.log; exit 1; }
