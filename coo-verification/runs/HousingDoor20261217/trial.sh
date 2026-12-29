set -eu
r="$HOME/coo-verification/runs/HousingDoor20261217"
p=Assets/Tests/EditMode/Gameplay/World/CampKitVerbsTests.cs
cl="$HOME/coo-verification/clone4"
test ! -e "$cl/Temp/UnityLockfile";cmp "$p" "$cl/$p"
cp "$p" "$r/$1-original.cs.txt"
python3 - "$r" "$1" <<'PY'
import pathlib,sys
r=pathlib.Path(sys.argv[1]);name=sys.argv[2]
s=(r/(name+'-original.cs.txt')).read_text()
needle='        // Matched wild surface, same movement and occlusion queries as actual play.'
assert s.count(needle)==1
(r/(name+'-draft.cs.txt')).write_text(s.replace(needle,(r/'first-tests.cs.txt').read_text()+needle))
PY
cp "$r/$1-draft.cs.txt" "$cl/$p"
bash "$r/check.sh" "$1" HousingDoor > "$r/$1-summary" 2>&1 || :
cmp "$cl/$p" "$r/$1-draft.cs.txt"
cp "$r/$1-original.cs.txt" "$cl/$p"
cmp "$cl/$p" "$p"
if test -s "$r/$1.xml"; then python3 "$r/lookxml.py" "$1";else rg 'error CS' "$r/$1.log"|head -5|cut -c1-162;fi
