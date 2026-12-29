import re, subprocess,sys
from pathlib import Path

commit=sys.argv[1]
assert re.fullmatch(r'[0-9a-f]{40}',commit)
base=Path('/Users/steven/coo-verification/builds')
previous=base/'mac-acb0c547c-20261129'
new=base/f'mac-{commit[:9]}-20261129'
new.mkdir(exist_ok=False)
old='acb0c547c88eccb1ef72984595ce9287afee9ead'
stage=(previous/'stage.py').read_text().replace(f"commit = '{old}'", f"commit = '{commit}'")
stage=stage.replace("old_commit = 'c216af284879624f3122485ac59574002df90812'",f"old_commit = '{old}'")
stage=stage.replace("old_destination = output.parent / 'mac-c216af284-20261128'", "old_destination = output.parent / 'mac-acb0c547c-20261129'")
stage=stage.replace("retained = (\n", "retained = (\n    output.parent / 'mac-acb0c547c-20261129/CavesOfOoo.app',\n")
(new/'stage.py').write_text(stage)
checks=(previous/'package-play.py').read_text().replace('PickupAccessSurvey20261129/archives/WetEntry','PeatWorksPaidClay20261129/archives/Repaired')
(new/'package-play.py').write_text(checks)
(new/'restore-play-preferences.py').write_text((previous/'restore-play-preferences.py').read_text())
print(new,flush=True)
subprocess.run([sys.executable,str(new/'stage.py')],check=True)
command=['/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity','-batchmode','-nographics','-quit','-projectPath',
         '/Users/steven/coo-verification/mac-82f5cc2df-20261127','-executeMethod','CodexCandidateBuild.Run','-logFile',str(new/'editor-build.log')]
subprocess.run(command,check=True)
subprocess.run([sys.executable,str(new/'package-play.py'),'verify'],check=True)
