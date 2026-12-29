from pathlib import Path
import json
import re
import shutil
import subprocess
import sys

commit=sys.argv[1]
assert re.fullmatch(r'[0-9a-f]{40}',commit)
root=Path('/Users/steven/coo-verification')
previous=root/'builds/mac-f7fa2cab1-20261129'
project=root/'mac-82f5cc2df-20261127'
output=root/'builds'/f'mac-{commit[:9]}-20261129'
assert not (project/'Temp/UnityLockfile').exists()
assert not (project/'Library/EditorInstance.json').exists()
output.mkdir(exist_ok=False)
prior=json.loads((previous/'input-pins.json').read_text())['commit']
stage=(previous/'stage.py').read_text()
stage=re.sub(r"(?m)^commit = '[0-9a-f]+'$",f"commit = '{commit}'",stage)
stage=re.sub(r"(?m)^old_commit = '[0-9a-f]+'$",f"old_commit = '{prior}'",stage)
stage=re.sub(r"(?m)^old_destination = output.parent / 'mac-[^']+'$",f"old_destination = output.parent / '{previous.name}'",stage)
stage=stage.replace("retained = (\n",f"retained = (\n    output.parent / '{previous.name}/CavesOfOoo.app',\n",1)
(output/'stage.py').write_text(stage)
play=(previous/'package-play.py').read_text()
old="fixture = Path('/Users/steven/coo-verification/runs/PeatWorksCutter20261129/archives/VisitorSeen')"
assert play.count(old)==1
(output/'package-play.py').write_text(play.replace(old,"fixture = run / 'fixture'"))
fixture=output/'fixture'
fixture.mkdir()
checkpoint=root/'checkpoints/FishActivity20261127'
game='50e670c30b6d48feb82756df64bd1cbc'
receipt={'archive':str(checkpoint/'Due8450'/game),'game':game,'files':json.loads((checkpoint/'Due8450-pins.json').read_text())}
(fixture/'receipt.json').write_text(json.dumps(receipt,indent=2)+'\n')
for name in ('restore-play-preferences.py','packaged_ui.py','route-input'):
    shutil.copy2(previous/name,output/name)
shutil.copy2(Path(__file__).with_name('verify-trap-app.py'),output/'verify-trap-app.py')
print(output,flush=True)
subprocess.run([sys.executable,str(output/'stage.py')],check=True)
subprocess.run(['/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity',
    '-batchmode','-nographics','-quit','-projectPath',str(project),'-executeMethod','CodexCandidateBuild.Run',
    '-logFile',str(output/'editor-build.log')],check=True)
subprocess.run([sys.executable,str(output/'package-play.py'),'verify'],check=True)
