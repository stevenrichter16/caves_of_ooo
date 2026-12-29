import hashlib
import json
import shutil
from pathlib import Path

run=Path(__file__).resolve().parent
out=Path((run/'package-output.txt').read_text().strip())
docs=Path('/Users/steven/caves-of-ooo/Docs')
proof=docs/'Verification/MachineSystems/InventoryTools20261128'
read=lambda name:json.loads((out/(name+'.json')).read_text())
pins=read('package-pins')
build=pins['build']
protected=read('preservation')
assert build['commit']==(run/'published-revision.txt').read_text().strip()
assert build['errors']==0 and 'Using device Apple M5' in (out/'player-inventory-tools.log').read_text()
assert protected['playerStopped'] and protected['privateFixtureUnchanged']
assert protected['publishedAppAndRetainedAppsExact'] and all(protected['pinnedNormalPreferenceFilesMatchBytes'].values())
assert len(pins['retainedAppFiles'])==16 and len(pins['universalBinaries'])==6
names=('mac-tools-scraper.png','mac-tools-ready-tray.png','mac-tools-world-action.png')
for name in names:
    shutil.copy2(out/name,proof/name)
receipt={'package':build['output'],'runtime':build['commit'],'hardware':'Apple M5','committedInputs':pins['committedInputs'],
         'buildSeconds':build['seconds'],'errors':build['errors'],'warnings':build['warnings'],
         'packagedFiles':len(pins['appFiles']),'architectures':pins['universalBinaries'],'retainedApps':pins['retainedAppFiles'],
         'preservation':protected,'nativePlay':{'inputs':['Continue','Inventory','Tools','Scraper','Standing tray','World actions','Gather'],
             'screens':{name:hashlib.sha256((proof/name).read_bytes()).hexdigest() for name in names},
             'capture':str(out/'mac-tools-walkthrough.mp4'),
             'captureSha256':hashlib.sha256((out/'mac-tools-walkthrough.mp4').read_bytes()).hexdigest()},
         'physicalIntelTested':False,'steamDeckTested':False}
(proof/'mac-package.json').write_text(json.dumps(receipt,indent=2)+'\n')
readme=proof/'README.md'
readme.write_text(readme.read_text()+"\nThe universal Mac package reproduced the counted tools list and the\nstanding tray’s ordinary Gather flow on Apple M5.\n[Mac scraper](mac-tools-scraper.png) · [Mac tray](mac-tools-ready-tray.png) · [Mac Gather menu](mac-tools-world-action.png) · [Mac package receipt](mac-package.json)\n")
plan=docs/'MACHINE-SYSTEMS-EXECUTION-PLAN.md'
plan.write_text(f"""**Current Mac app includes Inventory Tools — November 28, 2026, America/Chicago.**
Runtime {build['commit'][:9]} verified the Tools tab, shared counted rows
and ordinary tray Gather on Apple M5. The app contains six universal
binaries and used {pins['committedInputs']:,} committed inputs with zero errors.
Sixteen prior retained apps, normal saves and both preference files
matched their recorded hashes.
[Mac screenshots and receipt](Verification/MachineSystems/InventoryTools20261128/mac-package.json)

"""+plan.read_text())
