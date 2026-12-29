#!/bin/bash
set -eu
d="$HOME/coo-verification/runs/CombatGrip20261216"
while ps -p 79517 -o command=|grep -q "$d/final.xml"; do sleep 1;done
python3 - "$d" <<'PY'
from pathlib import Path
import sys,xml.etree.ElementTree as ET
r=Path(sys.argv[1]);x=ET.parse(r/'final.xml')
assert int(x.getroot().attrib['failed'])==0
events={t.get('fullname') for t in x.iter('test-case') if t.get('result')=='Passed'}
before={t.get('fullname') for t in ET.parse(r/'land.xml').iter('test-case')}
assert len(before)==118 and before<=events
print(len(before),'earlier cases in',len(events),'passing checks')
PY
test ! -e "$d/proof-build.log"
bash "$d/build.sh" proof || { rg 'error CS|BuildFailed' "$d/proof-build.log" |head -6|cut -c1-186;exit 1; }
bash "$d/cases-grip.sh" play:jet:before:jet play:zap:before:zap play:blocked:before:still+block+jet play:wait:before:still+wait play:cancel:before:cancel bank:haul:bank
bash "$d/replay-grip.sh"
