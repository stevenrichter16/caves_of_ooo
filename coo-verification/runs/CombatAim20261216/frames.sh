set -eu
cd "$(dirname "$0")"
tag=$1;shift
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
test ! -e "$HOME/coo-verification/clone4/Assets/Scripts/BuildOnly"
cmp "$HOME/coo-verification/clone4/ProjectSettings/ProjectSettings.asset" "clone-before-$tag-build.asset"
grep -q 'COO_BUILD_RESULT: Succeeded' "$tag-build.log"
python3 recheck.py
python3 - "$tag" <<'END'
from xml.etree import ElementTree as E
import sys
x=E.parse(sys.argv[1]+'.xml').getroot()
assert x.get('result')=='Passed' and x.get('passed')==x.get('total') and int(x.get('total'))>0
END
python3 -u aimshots.py "$@"
python3 recheck.py
