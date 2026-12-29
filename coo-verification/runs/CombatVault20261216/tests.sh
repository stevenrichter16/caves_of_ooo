set -eu
d=$(dirname "$0")
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 "$d/recheck.py"
bash "$d/mirror.sh" "$d"
bash "$d/check.sh" "$1" "$2" > "$d/$1-summary.txt" 2>&1 || true
if [ ! -s "$d/$1.xml" ]; then rg 'error CS' "$d/$1.log"|head -5;exit 1;fi
python3 "$d/out.py" "$1"
if [ -n "${3:-}" ];then
 python3 - "$d/$1.xml" <<'PY'
import sys,xml.etree.ElementTree as ET
r=ET.parse(sys.argv[1]).getroot()
assert r.get("passed")==r.get("total") and int(r.get("total"))>=100
assert sum(1 for e in r.iter("test-case") if e.get("methodname","").startswith("VaultObservation_"))>=4
PY
 bash "$d/build.sh" "$1"
fi
