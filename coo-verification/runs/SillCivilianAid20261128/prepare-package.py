from pathlib import Path
import shutil
import subprocess
import sys

here = Path(__file__).resolve().parent
root = here.parents[1]
previous = root / 'builds/mac-a6534b3a2-20261128'
before = 'a6534b3a2fed460da8616c9517a4f248286d477e'
commit = subprocess.check_output(['git','rev-parse','HEAD'],cwd='/Users/steven/caves-of-ooo',text=True).strip()
assert commit == sys.argv[1] and len(commit)==40
output = previous.parent / ('mac-' + commit[:9] + '-20261128')
output.mkdir(exist_ok=False)
stage = (previous/'stage.py').read_text()
stage = stage.replace('old_commit = \'af24144867a6d9bd7c2e91b0c9fe78ebdd42e824\'',f'old_commit = {before!r}')
stage = stage.replace(f'commit = \'{before}\'',f'commit = {commit!r}',1)
stage = stage.replace("old_destination = output.parent / 'mac-af2414486-20261128'","old_destination = output.parent / 'mac-a6534b3a2-20261128'")
stage = stage.replace("retained = (\n","retained = (\n    output.parent / 'mac-a6534b3a2-20261128/CavesOfOoo.app',\n")
(output/'stage.py').write_text(stage)
play=(previous/'package-play.py').read_text().replace('runs/BrineRimDryCrust20261128/archives/ScrapedAtRim','runs/SillCivilianAid20261128/archives/SillCalmEarnedBaseline')
(output/'package-play.py').write_text(play)
for leaf in ('route-input','route-input.swift'):
    shutil.copy2(previous/leaf,output/leaf)
prefs=(previous/'restore-play-preferences.py').read_text().replace('BrineRimDryCrust20261128/archives/ScrapedAtRim','SillCivilianAid20261128/archives/SillCalmEarnedBaseline').replace("json.loads(after['PT_Run'])['Date']==1795858757539","json.loads(after['PT_Run'])['Date'] >= int(saved.stat().st_mtime * 1000) - 1000")
(output/'restore-play-preferences.py').write_text(prefs)
(here/'package-output.txt').write_text(str(output)+'\n')
print(output,flush=True)
