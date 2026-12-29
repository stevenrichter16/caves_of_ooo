set -eu
d="$HOME/coo-verification/runs/CombatDisarm20261216"
bash "$d/test.sh" final filter
python3 - "$d" <<'PY'
import xml.etree.ElementTree as E,sys,pathlib
d=pathlib.Path(sys.argv[1])
def tests(tag):
 return {e.get('fullname'):e.get('result') for e in E.parse(d/(tag+'.xml')).iter('test-case')}
v=tests('final');a=tests('red')
assert all(v.get(k)=='Passed' for k in a)
assert all(t in ('Passed','Skipped') for t in v.values())
PY
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$d/build.sh" proof || { rg 'error CS|BuildFailed' "$d/proof-build.log" |head -4|cut -c1-213;exit 1; }
