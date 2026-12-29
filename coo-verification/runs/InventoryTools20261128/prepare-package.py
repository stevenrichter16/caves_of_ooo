import hashlib
import json
import re
import shutil
import subprocess
from pathlib import Path

root = Path('/Users/steven/coo-verification')
run = Path(__file__).resolve().parent
source = Path('/Users/steven/caves-of-ooo')
revision = (run/'published-revision.txt').read_text().strip()
assert re.fullmatch('[0-9a-f]{40}', revision)
assert subprocess.check_output(['git','rev-parse','HEAD','origin/main'],cwd=source,text=True).split() == [revision, revision]

previous = 'ab80451040aefbba5ecc7784f54197e8d391ab2b'
legacy = '84dc5250826f5e1d1b438757175de58d30dd80e6'
template = root/'builds'/'mac-ab8045104-20261128'
output = root/'builds'/f'mac-{revision[:9]}-20261128'
fixture = run/'mac-fixture'
archive = json.loads((fixture/'receipt.json').read_text())
assert all(hashlib.sha256((Path(archive['archive'])/name).read_bytes()).hexdigest()==digest
           for name,digest in archive['files'].items())

output.mkdir(exist_ok=False)
stage = (template/'stage.py').read_text()
for before,after in (('commit = '+repr(previous),'commit = '+repr(revision)),
                     ('old_commit = '+repr(legacy),'old_commit = '+repr(previous)),
                     ("old_destination = output.parent / 'mac-84dc52508-20261128'",
                      "old_destination = output.parent / 'mac-ab8045104-20261128'")):
    assert stage.count(before)==1
    stage=stage.replace(before,after,1)
stage=stage.replace('retained = (\n',"retained = (\n    output.parent / 'mac-ab8045104-20261128/CavesOfOoo.app',\n",1)
(output/'stage.py').write_text(stage)

play=(template/'package-play.py').read_text()
play, changed = re.subn(r"^fixture = Path\(.+\)$", 'fixture = Path('+repr(str(fixture))+')', play, flags=re.M)
assert changed==1
(output/'package-play.py').write_text(play)

restore=(template/'restore-play-preferences.py').read_text()
restore, changed = re.subn(r"^expected_game=.*$", 'expected_game='+repr(archive['game']),restore,flags=re.M)
assert changed==1
(output/'restore-play-preferences.py').write_text(restore)

shutil.copy2(template/'route-input', output/'route-input')
(run/'package-output.txt').write_text(str(output)+'\n')
print(output)
