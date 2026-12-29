set -eu
d=$(dirname "$0")
k=$1
while test -e "$HOME/coo-verification/clone4/Temp/UnityLockfile";do sleep 1;done
python3 "$d/out.py" "$k"
python3 - "$d/$k.xml" <<'PY'
import sys,xml.etree.ElementTree as ET
r=ET.parse(sys.argv[1]).getroot()
assert int(r.get('total'))>100 and r.get("passed")==r.get("total")
assert len([s for s in r.iter('test-case') if s.get('methodname','').startswith('ThawNotice_')])==12
PY
bash "$d/build.sh" "$k"
bash "$d/run-live.sh" "$k" turn-step turn-double turn-scribe turn-lost turn-pad turn-warm turn-rest turn-skip traveler
