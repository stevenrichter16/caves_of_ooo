set -eu
r="$HOME/coo-verification/runs/CombatDrop20261216"
n="$HOME/coo-verification/clone4"
test ! -e "$n/Temp/UnityLockfile"
python3 - "$r" <<'PY'
from pathlib import Path
import sys,xml.etree.ElementTree as ET
d=Path(sys.argv[1])
exec((d/'check-broad.py').read_text().replace("r=Path(__file__).parent","r=d").split("p=get('direct')")[0])
PY
target=Assets/Tests/EditMode/Gameplay/Inventory/GameAuditQuantityRefreshTests.cs
test -z "$(git status --short -- "$target")"
cmp "$n/$target" "$target"
test "$(rg -c 'a.GetPart<StackerPart>\(\).MaxStack = partial' "$target")" = 1
python3 - "$target" <<'PY'
from pathlib import Path
import sys
p=Path(sys.argv[1])
s=p.read_text()
x='a.GetPart<StackerPart>().MaxStack = partial ? 3 : 99;'
assert s.count(x)==1
p.write_text(s.replace(x,'// Keep both limits compatible once the two lots are separate.\n            a.GetPart<StackerPart>().MaxStack = b.GetPart<StackerPart>().MaxStack = partial ? 3 : 99;'))
PY
printf '%s\n' "$target" >>"$r/owned"
bash "$r/mirror.sh" "$r"
bash "$r/check-direct.sh"
