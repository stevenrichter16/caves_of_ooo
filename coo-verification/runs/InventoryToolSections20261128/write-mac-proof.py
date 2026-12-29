import hashlib
import json
import shutil
from pathlib import Path

run=Path(__file__).resolve().parent
out=Path((run/'package-output.txt').read_text().strip())
docs=Path('/Users/steven/caves-of-ooo/Docs')
proof=docs/'Verification/MachineSystems/InventoryToolSections20261128'
read=lambda name:json.loads((out/(name+'.json')).read_text())
pins=read('package-pins')
build=pins['build']
protected=read('preservation')
assert build['commit']==(run/'published-revision.txt').read_text().strip()
assert build['errors']==0 and 'Using device Apple M5' in (out/'player-tool-sections.log').read_text()
assert protected['playerStopped'] and protected['privateFixtureUnchanged']
assert protected['publishedAppAndRetainedAppsExact'] and all(protected['pinnedNormalPreferenceFilesMatchBytes'].values())
assert len(pins['retainedAppFiles'])==17 and len(pins['universalBinaries'])==6
names=('mac-tool-sections-overview.png','mac-tool-sections-later.png','mac-tool-sections-ready-tray.png')
for name in names:
    shutil.copy2(out/name,proof/name)
receipt={'package':build['output'],'runtime':build['commit'],'hardware':'Apple M5','committedInputs':pins['committedInputs'],
         'buildSeconds':build['seconds'],'errors':build['errors'],'warnings':build['warnings'],
         'packagedFiles':len(pins['appFiles']),'architectures':pins['universalBinaries'],'retainedApps':pins['retainedAppFiles'],
         'preservation':protected,'nativePlay':{'inputs':['Continue','Inventory','Tools','Traps & fishing','Scraper','Standing tray','World actions','Gather'],
             'screens':{name:hashlib.sha256((proof/name).read_bytes()).hexdigest() for name in names},
             'capture':str(out/'mac-tool-sections-walkthrough.mp4'),
             'captureSha256':hashlib.sha256((out/'mac-tool-sections-walkthrough.mp4').read_bytes()).hexdigest()},
         'physicalIntelTested':False,'steamDeckTested':False}
(proof/'mac-package.json').write_text(json.dumps(receipt,indent=2)+'\n')
readme=proof/'README.md'
readme.write_text(readme.read_text()+"""\nThe universal Mac package was played on Apple M5. The fresh captures
show eleven entries, full flask-state labels, the later sections and the
same tray ready to gather.
[First sections](mac-tool-sections-overview.png) · [Later sections](mac-tool-sections-later.png) · [Placed tray](mac-tool-sections-ready-tray.png) · [Mac package receipt](mac-package.json)
""")
plan=docs/'MACHINE-SYSTEMS-EXECUTION-PLAN.md'
plan.write_text(f"""**Current Mac app includes the categorized Tools tab — November 28, 2026, America/Chicago.**
Runtime {build['commit'][:9]} verified the compact categorized Tools rows,
full flask states and the ordinary tray Gather path on Apple M5.
The universal app used {pins['committedInputs']:,} committed inputs with
zero errors. Seventeen prior apps and the recorded normal game state
matched their pinned files.
[Mac screenshots and receipt](Verification/MachineSystems/InventoryToolSections20261128/mac-package.json)

"""+plan.read_text())
