#!/bin/bash
set -eu
d=$(cd "$(dirname "$0")" && pwd)
name=${1:-final}
for i in {1..180}; do if [ -s "$d/$name.xml" ] && [ ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile" ];then break;fi;sleep 1;done
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 - "$d/$name.xml" <<'PY'
import xml.etree.ElementTree as ET,sys
q=ET.parse(sys.argv[1]).getroot()
assert int(q.attrib['passed'])>=100 and q.attrib['passed']==q.attrib['total'],q.attrib
PY
while read -r f;do cmp "$f" "$d/last/$f";cmp "$f" "$HOME/coo-verification/clone4/$f";done <"$d/owned"
bash "$d/build.sh" "$name"
python3 "$d/traveler.py" > "$d/compat.log" 2>&1
cat "$d/compat.log"
python3 "$d/verify.py" >"$d/play.log" 2>&1||{ tail -10 "$d/play.log"|cut -c1-219;exit 1; }
tail -6 "$d/play.log"|cut -c1-179;python3 "$d/recheck.py"
