set -eu
b=$HOME/coo-verification/runs/HousingBrace20261217
m=$HOME/coo-verification/runs/HousingRoom20261217
cl=$HOME/coo-verification/clone4
test=Assets/Tests/EditMode/Gameplay/World/CampKitVerbsTests.cs
test ! -f "$cl/Temp/UnityLockfile"
bash "$b/mirror.sh" "$b"
cp "$cl/$test" "$b/before-room"
python3 - "$m" "$cl/$test" "$b" <<'PY'
from pathlib import Path
import sys
m,t,b=map(Path,sys.argv[1:]);k='        [Test] public void HousingDoorControlAFreeGapIsUsableButNotAPlaceForAWall()'
s=t.read_text();assert s.count(k)==1
t.write_text(s.replace(k,(m/'first-tests.cs.txt').read_text()+k));(b/'with-room').write_text(t.read_text())
PY
restore(){ cmp "$cl/$test" "$b/with-room" && cp "$b/before-room" "$cl/$test"; }
trap restore EXIT
bash "$b/check.sh" early '(HousingBrace|HousingRoom)' > "$b/early-summary" 2>&1 || :
if [ -s "$b/early.xml" ];then python3 "$b/lookxml.py" early;else rg 'error CS' "$b/early.log"|head -4;fi
