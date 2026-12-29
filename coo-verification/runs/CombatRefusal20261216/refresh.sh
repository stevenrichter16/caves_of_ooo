#!/bin/bash
set -eu
d=$(cd "$(dirname "$0")" && pwd)
name=$1
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 - "$d/$name.xml" <<'PY'
import xml.etree.ElementTree as ET,sys
q=ET.parse(sys.argv[1]).getroot()
assert int(q.attrib['passed'])>200 and q.attrib['passed']==q.attrib['total'],q.attrib
PY
while read -r f;do cmp "$f" "$d/last/$f";cmp "$f" "$HOME/coo-verification/clone4/$f";done <"$d/owned"
bash "$d/build.sh" "$name"
python3 "$d/reviewed.py" >"$d/finalplay.log" 2>&1||{ tail -11 "$d/finalplay.log"|cut -c1-202;exit 1; }
rg '^stock:' "$d/finalplay.log" |cut -c1-147;python3 "$d/refined-copy.py" > "$d/refined-compat.log" 2>&1
cat "$d/refined-compat.log";python3 "$d/recheck.py"
