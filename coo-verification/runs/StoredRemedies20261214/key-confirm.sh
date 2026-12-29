#!/bin/bash
set -eu
r="$HOME/coo-verification/runs/StoredRemedies20261214"
n="$HOME/coo-verification/clone4"
test ! -e "$n/Temp/UnityLockfile"
while IFS= read -r f; do git show "7c72be000:$f" > "$n/$f"; done < "$r/key-runtime-files"
bash "$r/check.sh" key-prior-pursuit 'ContainedEnemyTurnsKeepPlayerDoorRefusalsOutOfThePublicLog' || true
test ! -e "$n/Temp/UnityLockfile"
rsync -a --checksum --files-from="$r/key-owned" ./ "$n/"
bash "$r/check.sh" key-recheck 'ContainedEnemyTurnsKeepPlayerDoorRefusalsOutOfThePublicLog;ResealInPlace_LocksTheDoorAgain;CarriedKeyOpensItsMatchingLock;SaferLockedDoorUsesExistingMatchingKey' || true
python3 - "$r" <<'PY'
from pathlib import Path
import xml.etree.ElementTree as ET,sys
r=Path(sys.argv[1]);old=ET.parse(r/'key-prior-pursuit.xml');new=ET.parse(r/'key-recheck.xml')
failed=lambda x:{c.get('name'):c.findtext('failure/message','').strip() for c in x.findall('.//test-case[@result="Failed"]')}
print('Previous release',failed(old),'Final',failed(new),flush=True)
assert all(k=='ContainedEnemyTurnsKeepPlayerDoorRefusalsOutOfThePublicLog' and msg==failed(old).get(k) for k,msg in failed(new).items())
assert any(c.get('name','').endswith('BothCanBeToldTruthfully(True)') and c.get('result')=='Passed' for c in new.findall('.//test-case'))
PY
bash "$r/key-build.sh" keys
python3 "$r/key-play.py"
python3 "$r/key-save-compat.py"
