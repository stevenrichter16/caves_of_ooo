#!/bin/bash
set -eu
d="$HOME/coo-verification/runs/CombatAftershock20261216"
while ps -p 73280 -o command=|grep -Fq "$d/final.xml";do sleep 2;done
python3 - "$d/final.xml" <<'PY'
import sys,xml.etree.ElementTree as E
a=E.parse(sys.argv[1]).getroot().attrib;assert int(a['passed'])>=127 and not int(a['failed']),a
PY
bash "$d/build.sh" proof || { rg 'error CS|BuildFailed' "$d/proof-build.log" |head -6|cut -c1-165;exit 1; }
for spec in bolt:arc illness:gas:gas illness:fungus:fungus checkstate:rebolt:arc checkstate:regas:gas checkstate:refungus:fungus; do
 tag=$(echo "$spec"|cut -d: -f2)
 python3 "$d/damage.py" "$spec" > "$d/$tag.log" 2>&1 || { echo "Failed $tag";tail -3 "$d/$tag.log" |cut -c1-190;continue; }
 echo "Checked $tag"
done
python3 "$d/traveler-final.py" > "$d/compatibility.log" 2>&1 || { tail -6 "$d/compatibility.log"|cut -c1-180;exit 1; }
tail -1 "$d/compatibility.log"|cut -c1-180
