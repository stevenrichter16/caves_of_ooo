#!/bin/bash
set -eu
d="$HOME/coo-verification/runs/CombatGrip20261216"
bash "$d/check.sh" final "$(cat "$d/filter2")"
python3 - "$d/final.xml" <<'PY'
import xml.etree.ElementTree as ET,sys
x=ET.parse(sys.argv[1]); a=x.getroot().attrib
assert int(a['failed'])==0 and int(a['passed'])>=550,a
assert len([t for t in x.iter('test-case') if t.get('classname','').endswith('.UpperBestiaryTests') and t.get('result')=='Passed'])==118
PY
bash "$d/build.sh" proof || { rg 'error CS|BuildFailed' "$d/proof-build.log" |head -6|cut -c1-186;exit 1; }
bash "$d/cases-grip.sh" play:jet:before:jet play:zap:before:zap play:blocked:before:still+block+jet play:wait:before:still+wait play:cancel:before:cancel bank:haul:bank
