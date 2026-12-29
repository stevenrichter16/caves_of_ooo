set -eu
v="$HOME/coo-verification/runs"
d="$v/CombatConditions20261216"
echo '(GasSleepPartTests)' > "$d/repeat-filter"
set -eu
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 "$d/recheck.py"
bash "$d/mirror.sh" "$d"
tag=repeat
bash "$d/check.sh" "$tag" "$(cat "$d/$tag-filter")" > "$d/$tag-summary" 2>&1 || { rg 'error CS' "$d/$tag.log" |cut -c1-184 |head -5;head -7 "$d/$tag-summary"|cut -c1-155; exit 2; }
head -10 "$d/$tag-summary"|cut -c1-153
python3 - "$d" <<'PY'
from pathlib import Path
import sys,xml.etree.ElementTree as ET
d=Path(sys.argv[1])
t=ET.parse(d/'repeat.xml')
assert set(q.get('name') for q in t.iter('test-case') if q.get('result')=='Failed')==set('RemovingTheTickItself_DoesNotRepeatAnEarlierVisit('+v+')' for v in ['True','False'])
PY
python3 "$d/stable-ticks.py"
cp "$d/green-filter" "$d/checked-filter"
set -eu
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 "$d/recheck.py"
bash "$d/mirror.sh" "$d"
tag=checked
bash "$d/check.sh" "$tag" "$(cat "$d/$tag-filter")" > "$d/$tag-summary" 2>&1 || { rg 'error CS' "$d/$tag.log" |cut -c1-184 |head -5;head -7 "$d/$tag-summary"|cut -c1-155; exit 2; }
head -10 "$d/$tag-summary"|cut -c1-153
python3 - "$d" <<'PY'
from pathlib import Path
import sys,xml.etree.ElementTree as ET
d=Path(sys.argv[1])
def failed(tag):
 t=ET.parse(d/(tag+'.xml'));return {(q.get('fullname'),q.findtext('failure/message'))for q in t.iter('test-case') if q.get('result')=='Failed'}
assert failed('checked')==failed('baseline') and len(failed('baseline'))==3
print('Exactly three identical failures pre/post.')
PY
set -eu
tag=checked-player
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 "$d/recheck.py";while read -r f;do cmp "$f" "$d/last/$f";cmp "$f" "$HOME/coo-verification/clone4/$f";done < "$d/owned"
bash "$d/build.sh" "$tag" || { rg 'error CS|Build failed' "$d/$tag-build.log"|tail -5|cut -c1-152;exit 2; }
rg 'COO_BUILD_RESULT: Succeeded' "$d/$tag-build.log" |tail -1
python3 "$d/recheck.py"
