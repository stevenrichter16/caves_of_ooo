import re
import shutil
from pathlib import Path
run=Path(__file__).resolve().parent
head=(run/'published-revision.txt').read_text().strip()
assert re.fullmatch(r'[0-9a-f]{40}',head),head
base=Path('/Users/steven/coo-verification/builds')
prior=base/'mac-8f39a4663-20261128'
out=base/('mac-'+head[:9]+'-20261128')
out.mkdir(exist_ok=False)
old='8f39a4663991a81e0e359e484917bfeee49d76c6'
content=(prior/'stage.py').read_text().replace("commit = '"+old+"'","commit = '"+head+"'").replace("old_commit = '4102a2fb1db04394cdc28a6efc03dd1bb15c322e'","old_commit = '"+old+"'")
content=content.replace("old_destination = output.parent / 'mac-4102a2fb1-20261128'","old_destination = output.parent / '"+prior.name+"'")
content=content.replace('retained = (', "retained = (\n    output.parent / '"+prior.name+"/CavesOfOoo.app',",1)
(out/'stage.py').write_text(content)
play=(prior/'package-play.py').read_text().replace('/Users/steven/coo-verification/runs/OlderdeepLampReadout20261128/archives/OlderdeepAdjacentLamp',str(run/'archives'/'NewLockerPulled'))
(out/'package-play.py').write_text(play)
for name in ('route-input','route-input.swift','restore-play-preferences.py'):
    shutil.copy2(prior/name,out/name)
(run/'package-output.txt').write_text(str(out)+'\n')
source=Path('/Users/steven/coo-verification/runs/OlderdeepLampReadout20261128/mac-input.py')
(run/'mac-input.py').write_text(source.read_text())
print(out)
