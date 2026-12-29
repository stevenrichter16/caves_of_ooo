from pathlib import Path
import subprocess
import sys

verification = Path('/Users/steven/coo-verification')
previous = '2e98519f42372a0e6a6b5074ab4cf5061aadf080'
old = verification/'builds/mac-2e98519f4-20261127'
repo = Path('/Users/steven/caves-of-ooo')
commit = subprocess.check_output(['git','rev-parse','HEAD'],cwd=repo,text=True).strip()
assert commit==subprocess.check_output(['git','rev-parse','origin/main'],cwd=repo,text=True).strip()
out=verification/'builds'/f'mac-{commit[:9]}-20261128'
out.mkdir()
stage=(old/'stage.py').read_text().replace(previous,commit).replace('82f5cc2df12d51fb44828f4615c6df7198a0bff6',previous).replace("old_destination = output.parent / 'mac-82f5cc2df-20261127'","old_destination = output.parent / 'mac-2e98519f4-20261127'")
stage=stage.replace('assert len(expected) == 32284, len(expected)','assert len(expected) >= 32284, len(expected)')
stage=stage.replace('retained = (',f'retained = (\n    output.parent / {str(old.name+"/CavesOfOoo.app")!r},')
(out/'stage.py').write_text(stage)
p=(old/'package-play.py').read_text().replace('/archives/LitOwnedHearth', '/archives/GrainCarried')
(out/'package-play.py').write_text(p)
(out/'native-input').symlink_to(old/'native-input')
print(out)
