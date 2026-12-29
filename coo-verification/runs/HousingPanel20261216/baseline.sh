set -euo pipefail
h=$HOME/coo-verification/runs/HousingPanel20261216
f=Assets/Tests/EditMode/Gameplay/World/CampKitVerbsTests.cs
cl=$HOME/coo-verification/clone4
test ! -e "$cl/Temp/UnityLockfile";cmp "$cl/$f" "$f";git show "HEAD:$f" |cmp - "$f"
cp "$cl/$f" "$h/unchanged.cs"
python3 - "$f" "$h" <<'PY'
import pathlib,sys
p,h=map(pathlib.Path,sys.argv[1:])
s=p.read_text();i=s.index('        // ── placement hints')
(h/'test-draft.cs').write_text(s[:i]+(h/'first-tests.cs.txt').read_text()+s[i:])
PY
cleanup(){
 test ! -e "$cl/Temp/UnityLockfile" && cmp "$h/test-draft.cs" "$cl/$f" && cp "$h/unchanged.cs" "$cl/$f" && cmp "$cl/$f" "$f"
}
trap cleanup EXIT
cp "$h/test-draft.cs" "$cl/$f"
bash "$h/check.sh" initial-red 'HousingPanel' > "$h/summary" 2>&1 || :
if [ -s "$h/initial-red.xml" ]; then python3 "$h/lookxml.py" initial-red; else rg 'error CS' "$h/initial-red.log"|head -6|cut -c1-231;exit 1;fi
