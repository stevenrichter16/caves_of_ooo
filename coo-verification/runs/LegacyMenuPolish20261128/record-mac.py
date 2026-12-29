from pathlib import Path
from xml.etree import ElementTree as E
import json,hashlib,shutil
run=Path(__file__).resolve().parent
root=Path((run/'package-output.txt').read_text().strip())
docs=Path('/Users/steven/caves-of-ooo/Docs')
proof=docs/'Verification/MachineSystems/LegacyMenuPolish20261128'
read=lambda name:json.loads((root/(name+'.json')).read_text())
pins=read('package-pins')
b=pins['build']
preserve=read('preservation')
assert b['commit']==(run/'published-revision.txt').read_text().strip() and b['errors']==0
assert len(pins['retainedAppFiles'])==18 and len(pins['universalBinaries'])==6
assert preserve['publishedAppAndRetainedAppsExact'] and preserve['playerStopped']
assert preserve['privateFixtureUnchanged'] and all(preserve['pinnedNormalPreferenceFilesMatchBytes'].values())
for label in ('ledger-menus-retry','ledger-start-build'):
    assert 'Using device Apple M5' in (root/f'player-{label}.log').read_text()
baseline=E.parse(run/'old-spell-catalog.xml').getroot()
fail=baseline.findall('.//test-case[@result="Failed"]')
assert len(fail)==1 and 'Expected: 49' in fail[0].findtext('failure/message')
names=('mac-01-world-actions.png','mac-02-object-reader.png','mac-03-abilities.png','mac-04-graphics.png','mac-starting-build.png')
for n in names: shutil.copy2(root/n,proof/n)
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
video=root/'menus-walkthrough.mp4'
receipt={'runtime':b['commit'],'package':b['output'],'hardware':'Apple M5','errors':b['errors'],'warnings':b['warnings'],'committedInputs':pins['committedInputs'],
         'binaries':pins['universalBinaries'],'priorApps':pins['retainedAppFiles'],'packageFiles':len(pins['appFiles']),
         'packagePreservation':preserve,'screens':{name:sha(root/name) for name in names},
         'video':str(video),'videoSha256':sha(video),'baselineCatalog':{'case':fail[0].get('fullname'),'priorResult':fail[0].findtext('failure/message').strip()}}
(proof/'mac-package.json').write_text(json.dumps(receipt,indent=2)+'\n')
summary=proof/'README.md'
summary.write_text(summary.read_text()+"""\n## Mac build

On Apple M5, the packaged game reproduced World Actions, the selected
action reader, the actual tray catch, the ability list and graphics
settings. A second launch previewed the new starting build choices.
The original test save and both current preference file pins were
exact after both runs. The isolated Editor preference observation
above has its own earlier baseline. The spell catalogue count
assertion also failed with the same message on the previous runtime.

[Packaged world actions](mac-01-world-actions.png) · [Packaged reader](mac-02-object-reader.png) ·
[Ability list](mac-03-abilities.png) · [Graphics](mac-04-graphics.png) ·
[Starting choices](mac-starting-build.png) · [Package and recording receipt](mac-package.json)
""")
p=docs/'MACHINE-SYSTEMS-EXECUTION-PLAN.md'
p.write_text(f"""**Current Mac app includes the shared menu redesign — November 28, 2026, America/Chicago.**
Runtime {b['commit'][:9]} passed actual tray gathering, details, abilities,
settings and initial build selection on Apple M5. Six universal
binaries and 18 retained apps matched their package records. The
legacy spell-catalog count failure reproduced on the previous runtime.
[Mac player and screenshots](Verification/MachineSystems/LegacyMenuPolish20261128/mac-package.json)

"""+p.read_text())
