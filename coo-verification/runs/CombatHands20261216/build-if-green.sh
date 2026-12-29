set -eu
d="$HOME/coo-verification/runs/CombatHands20261216"
cl="$HOME/coo-verification/clone4"
python3 - "$d" <<'PY'
import xml.etree.ElementTree as E,sys,pathlib
d=pathlib.Path(sys.argv[1])
def tests(tag):
 return {e.get('fullname'):e.get('result') for e in E.parse(d/(tag+'.xml')).iter('test-case')}
v=tests('final');a=tests('red')|tests('extra-red')
fails=[(k,v.get(k)) for k in a if v.get(k)!='Passed']
print('Missing or failing', fails[:4]);assert not fails
assert all(x in ('Passed','Skipped') for x in v.values())
print('Passed all',len(a),'initial cases')
PY
test ! -e "$cl/Temp/UnityLockfile"
while read -r f;do cmp "$f" "$d/last/$f";cmp "$f" "$cl/$f";done < "$d/owned"
bash "$d/build.sh" "$1" || { rg 'error CS|BuildFailed' "$d/$1-build.log" |head -6|cut -c1-223;exit 1; }
