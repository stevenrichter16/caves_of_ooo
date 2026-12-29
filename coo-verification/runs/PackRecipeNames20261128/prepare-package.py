from pathlib import Path
import subprocess
import sys

verification = Path('/Users/steven/coo-verification')
previous = 'fd6579219c3f859770d21dbfe4cfc0d81022b590'
old = verification/'builds/mac-fd6579219-20261128'
repo = Path('/Users/steven/caves-of-ooo')
commit = subprocess.check_output(['git','rev-parse','HEAD'],cwd=repo,text=True).strip()
assert commit==subprocess.check_output(['git','rev-parse','origin/main'],cwd=repo,text=True).strip()
out=verification/'builds'/f'mac-{commit[:9]}-20261128'
out.mkdir()
stage=(old/'stage.py').read_text().replace(previous,commit).replace('2e98519f42372a0e6a6b5074ab4cf5061aadf080',previous).replace("old_destination = output.parent / 'mac-2e98519f4-20261127'","old_destination = output.parent / 'mac-fd6579219-20261128'")
assert 'assert len(expected) >= 32284' in stage
stage=stage.replace('retained = (',f'retained = (\n    output.parent / {str(old.name+"/CavesOfOoo.app")!r},')
(out/'stage.py').write_text(stage)
p=(old/'package-play.py').read_text().replace('/archives/LitOwnedHearth', '/archives/GrainCarried')
(out/'package-play.py').write_text(p)
(out/'native-input').symlink_to(old/'native-input')
print(out)
