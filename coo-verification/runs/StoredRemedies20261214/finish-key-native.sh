#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/StoredRemedies20261214"
n="$HOME/coo-verification/clone4"
for attempt in $(seq 1 360); do
  if [ -s "$r/key-green.xml" ] && [ ! -e "$n/Temp/UnityLockfile" ]; then break; fi
  sleep 2
done
python3 - "$r/key-green.xml" <<'PY'
import sys,xml.etree.ElementTree as ET
root=ET.parse(sys.argv[1]).getroot()
failed=[(c.get('name'),c.findtext('failure/message','').strip()[:320]) for c in root.findall('.//test-case[@result="Failed"]')]
print(root.attrib.get('total'),'total;',failed,flush=True)
assert not failed
PY
bash "$r/key-build.sh" keys
python3 "$r/key-play.py"
python3 "$r/key-save-compat.py"
