import json
from pathlib import Path
import re
import shutil
import subprocess
import sys

commit = sys.argv[1]
assert re.fullmatch(r'[0-9a-f]{40}', commit)
root = Path('/Users/steven/coo-verification')
previous = root / 'builds/mac-5f370b7ed-20261129'
project = root / 'mac-82f5cc2df-20261127'
package = root / 'builds' / f'mac-{commit[:9]}-20261129'
assert not (project/'Temp/UnityLockfile').exists()
package.mkdir(exist_ok=False)
prior = json.loads((previous/'input-pins.json').read_text())['commit']
template = (previous/'stage.py').read_text()
stage = re.sub(r"(?m)^commit = '[0-9a-f]+'$", f"commit = '{commit}'", template)
stage = re.sub(r"(?m)^old_commit = '[0-9a-f]+'$", f"old_commit = '{prior}'", stage)
stage = re.sub(r"(?m)^old_destination = output.parent / 'mac-[^']+'$", f"old_destination = output.parent / '{previous.name}'", stage)
stage = stage.replace("retained = (\n", f"retained = (\n    output.parent / '{previous.name}/CavesOfOoo.app',\n", 1)
(package/'stage.py').write_text(stage)
play = (previous/'package-play.py').read_text()
old = 'SillEarnedMending20261129/archives/EarnedMendingAtKesset'
new = 'PeatWorksCutter20261129/archives/VisitorSeen'
assert play.count(old)==1
(package/'package-play.py').write_text(play.replace(old,new))
for helper in ('restore-play-preferences.py','packaged_ui.py'):
    shutil.copyfile(previous/helper, package/helper)
shutil.copy2(root/'builds/mac-4102a2fb1-20261128/route-input',package/'route-input')
print(package,flush=True)
subprocess.run([sys.executable,str(package/'stage.py')],check=True)
subprocess.run(['/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity',
    '-batchmode','-nographics','-quit','-projectPath',str(project),
    '-executeMethod','CodexCandidateBuild.Run','-logFile',str(package/'editor-build.log')],check=True)
subprocess.run([sys.executable,str(package/'package-play.py'),'verify'],check=True)
