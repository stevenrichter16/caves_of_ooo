import re
import shutil
from pathlib import Path

root=Path('/Users/steven/coo-verification')
run=Path(__file__).resolve().parent
revision=(run/'published-revision.txt').read_text().strip()
assert re.fullmatch('[0-9a-f]{40}',revision)
previous='872128afcd09004ef927cad7af6c2641211aa5c0'
legacy='8f39a4663991a81e0e359e484917bfeee49d76c6'
older='mac-8f39a4663-20261128'
base='mac-872128afc-20261128'
template=root/'builds'/base
out=root/'builds'/f'mac-{revision[:9]}-20261128'
fixture=run/'archives'/'FirstPlume'
assert (fixture/'receipt.json').is_file()
out.mkdir(exist_ok=False)
stage=(template/'stage.py').read_text()
assert stage.count("commit = "+repr(previous))==1 and stage.count("old_commit = "+repr(legacy))==1
stage=stage.replace("commit = "+repr(previous),"commit = "+repr(revision),1)
stage=stage.replace("old_commit = "+repr(legacy),"old_commit = "+repr(previous),1)
before="old_destination = output.parent / "+repr(older)
assert stage.count(before)==1
stage=stage.replace(before,"old_destination = output.parent / "+repr(base),1)
stage=stage.replace("retained = (\n",f"retained = (\n    output.parent / '{base}/CavesOfOoo.app',\n",1)
(out/'stage.py').write_text(stage)
for name in ('route-input.swift','route-input'):
    shutil.copy2(template/name,out/name)
play=(template/'package-play.py').read_text()
play, changed=re.subn(r"^fixture = Path\(.+\)$","fixture = Path("+repr(str(fixture))+")",play,flags=re.M)
assert changed==1
(out/'package-play.py').write_text(play)
restore=(template/'restore-play-preferences.py').read_text()
restore, changed=re.subn(r"^expected_game=.*$",
    "expected_game=json.loads(Path("+repr(str(fixture/'receipt.json'))+").read_text())['game']",restore,flags=re.M)
assert changed==1
(out/'restore-play-preferences.py').write_text(restore)
(run/'package-output.txt').write_text(str(out)+'\n')
print(out)
