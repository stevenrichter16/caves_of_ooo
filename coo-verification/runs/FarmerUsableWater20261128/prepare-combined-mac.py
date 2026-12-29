from pathlib import Path
import subprocess

root = Path('/Users/steven/coo-verification')
repo = Path('/Users/steven/caves-of-ooo')
previous = root/'builds/mac-2af18031c-20261128'
commit = subprocess.check_output(['git','rev-parse','HEAD'], cwd=repo, text=True).strip()
assert commit == subprocess.check_output(['git','rev-parse','origin/main'], cwd=repo, text=True).strip()
out = root/'builds'/f'mac-{commit[:9]}-20261128'
out.mkdir()
stage = (previous/'stage.py').read_text().replace(
    '2af18031c40e10fa39b7541fe4aa245affad445d',commit).replace(
    'fd6579219c3f859770d21dbfe4cfc0d81022b590','2af18031c40e10fa39b7541fe4aa245affad445d').replace(
    "old_destination = output.parent / 'mac-fd6579219-20261128'",
    "old_destination = output.parent / 'mac-2af18031c-20261128'").replace(
    'retained = (', "retained = (\n    output.parent / 'mac-2af18031c-20261128/CavesOfOoo.app',")
(out/'stage.py').write_text(stage)
(out/'package-play.py').write_text((previous/'package-play.py').read_text())
(out/'native-input').symlink_to(previous/'native-input')
(Path(__file__).resolve().parent/'package-path.txt').write_text(str(out)+'\n')
print(out)
