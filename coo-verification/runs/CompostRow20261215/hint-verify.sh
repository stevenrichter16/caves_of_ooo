set -eu
w=$(dirname "$0")
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
! pgrep -f '/Contents/MacOS/Wellmeet Keeper Field -batchmode' >/dev/null
bash "$w/mirror.sh" "$w"
bash "$w/check.sh" 'hint-red' 'ReagentFuelTests.EmptyFireSuggests' >"$w/hint-red-brief" 2>&1||:
head -5 "$w/hint-red-brief"
python3 - "$w" <<'PY'
from pathlib import Path
import sys,xml.etree.ElementTree as et
w=Path(sys.argv[1]);rows=list(et.parse(w/'hint-red.xml').iter('test-case'));assert len(rows)==3 and all(x.get('result')=='Failed' and 'kindling' in x.findtext('failure/message') for x in rows)
p=Path((w/'owned').read_text().splitlines()[-1]);assert p.name=='CampfireWorkActions.cs';s=p.read_text();old='Add fuel first. Use salvaged timber or dry knotflax chaff.';assert s.count(old)==1
p.write_text(s.replace(old,'Add fuel first. Gather kindling from clean, dry brush, or use salvaged timber or dry knotflax chaff.'))
(w/'earlier-suite').write_text((w/'combined').read_text())
(w/'combined').write_text('(ReagentFuelTests|CampFireUxTests|CampHearthTests|FiniteHearthCoolingTests|LiquidHearthFuelTests|ActionTimeDeclarationTests|PortableKindlingTests)\n')
PY
bash "$w/checkbuild.sh" 'reader' >"$w/run-reader" 2>&1
head -6 "$w/run-reader"
