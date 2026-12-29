set -eu
w="$(dirname "$0")"
n="$HOME/coo-verification/clone4"
test ! -e "$n/Temp/UnityLockfile"
test "$(git rev-parse HEAD)" = "$(cat "$w/baseline-commit")"
while read -r f;do cmp "$n/$f" "$w/last/$f";cmp "$f" "$w/last/$f";git show "HEAD:$f"|cmp - "$w/stock/$f";done <"$w/owned"
while read -r f;do cp "$w/stock/$f" "$n/$f";done <"$w/owned"
bash "$w/check.sh" upstream "$(cat "$w/regression")" > "$w/upstream-brief" 2>&1 || :
head -1 "$w/upstream-brief"
bash "$w/verifyrev.sh" wider "$(cat "$w/regression")"
python3 - "$w" <<'PY'
from xml.etree import ElementTree as ET
from pathlib import Path
import sys
def get(p):
 t=ET.parse(Path(sys.argv[1])/(p+'.xml')).getroot()
 return {e.get('fullname'):(e.get('result'),(e.findtext('failure/message') or '').strip()) for e in t.iter('test-case')}
a,b=get('upstream'),get('wider')
print('Changes',len(a),len(b),len(b.keys()-a.keys()),[k for k in a if a[k]!=b.get(k)])
assert all(b.get(k)==v for k,v in a.items()) and all(b[k][0]=='Passed' for k in b.keys()-a.keys())
PY
