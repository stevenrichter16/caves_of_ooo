set -eu
d="$HOME/coo-verification/runs/CombatCoating20261216"
while ps -p 84739 -o command= |grep -q "$d/final.xml";do sleep 2;done
test -e "$d/final.xml";python3 "$d/summary.py" "$d/final.xml"|head -6
python3 - "$d" <<'PY'
import xml.etree.ElementTree as ET,sys,pathlib
r=pathlib.Path(sys.argv[1]);s=ET.parse(r/'final.xml');a=s.getroot().attrib
assert int(a['failed'])==0 and int(a['passed'])>=200
before={t.get('fullname') for t in ET.parse(r/'red.xml').iter('test-case')}
now={t.get('fullname') for t in s.iter('test-case') if t.get('result')=='Passed'}
assert len(before)==27 and before<=now
PY
test ! -e "$d/proof-build.log";test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$d/build.sh" proof || { rg 'error CS|BuildFailed' "$d/proof-build.log" |head -6 |cut -c1-190;exit 1; }
