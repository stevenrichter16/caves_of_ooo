set -eu
rr=$HOME/coo-verification/runs/CombatStanding20261216
for i in {1..120};do if [ -s "$rr/tierred.xml" ] && [ ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile" ];then break;fi;sleep 1;done
python3 - "$rr/tierred.xml" <<'PY'
import xml.etree.ElementTree as ET,sys
s=ET.parse(sys.argv[1])
fails=s.findall('.//test-case[@result="Failed"]')
assert len(fails)==4 and all('TierNotice' in f.get('name') for f in fails)
from pathlib import Path
p=Path('Assets/Scripts/Gameplay/AI/PlayerReputation.cs')
s=p.read_text().replace('{displayName} now considers you {GetAttitudeLabel(newAttitude)}.', 'Your standing with {displayName} is now {GetAttitudeLabel(newAttitude)}.');p.write_text(s)
p=Path('Assets/Tests/EditMode/Gameplay/AI/FactionAITests.cs')
s=p.read_text().replace('You are now {label} by the Villagers.', 'Your standing with the Villagers is now {label}.').replace('        [TestCase(49, 5, "Liked")]','        [TestCase(50, -1, "Neutral")]\n        [TestCase(-50, 1, "Neutral")]\n        [TestCase(49, 5, "Liked")]');p.write_text(s)
PY
bash "$rr/suite.sh" revised
