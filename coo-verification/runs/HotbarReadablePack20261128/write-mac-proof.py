import hashlib
import json
import shutil
from pathlib import Path

run=Path(__file__).resolve().parent
out=Path((run/'package-output.txt').read_text().strip())
docs=Path('/Users/steven/caves-of-ooo/Docs')
proof=docs/'Verification/MachineSystems/HotbarReadablePack20261128'
read=lambda name:json.loads((out/(name+'.json')).read_text())
pins=read('package-pins')
build=pins['build']
protected=read('preservation')
process=read('process-readable-pack')
assert build['commit']==(run/'published-revision.txt').read_text().strip()
assert build['errors']==0 and 'Using device Apple M5' in (out/'player-readable-pack.log').read_text()
assert process['startPrivateSave']==protected['privateSlotAfter'] and protected['playerStopped']
assert protected['publishedAppAndRetainedAppsExact'] and all(protected['pinnedNormalPreferenceFilesMatchBytes'].values())
assert len(pins['retainedAppFiles'])==15 and len(pins['universalBinaries'])==6
screens = ('mac-inventory-categories.png','mac-hotbar-use.png')
for name in screens:
    shutil.copy2(out/name,proof/name)
receipt={'package':build['output'],'runtime':build['commit'],'hardware':'Apple M5','committedInputs':pins['committedInputs'],
         'buildSeconds':build['seconds'],'errors':build['errors'],'warnings':build['warnings'],
         'packagedFiles':len(pins['appFiles']),'architectures':pins['universalBinaries'],'retainedApps':pins['retainedAppFiles'],
         'preservation':protected,'nativePlay':{'inputs':['Continue','Open Equipment','Switch to Inventory','Select next item','Close','Use En Garde'],
             'screens':{name:hashlib.sha256((proof/name).read_bytes()).hexdigest() for name in screens}},
         'physicalIntelTested':False,'steamDeckTested':False}
(proof/'mac-package.json').write_text(json.dumps(receipt,indent=2)+'\n')
readme=proof/'README.md'
readme.write_text(readme.read_text()+"\nThe universal Mac package reproduced ordinary Continue, the categorized\nInventory and En Garde's visible cooldown on Apple M5.\n[Mac inventory](mac-inventory-categories.png) · [Mac cooldown](mac-hotbar-use.png) · [Mac package receipt](mac-package.json)\n")
plan=docs/'MACHINE-SYSTEMS-EXECUTION-PLAN.md'
plan.write_text(f"""**Current Mac app has the polished skill hotbar and larger Inventory — November 28, 2026, America/Chicago.**
Runtime {build['commit'][:9]} passed ordinary Continue, categorized Inventory and En Garde
activation on Apple M5. The Mac package used {pins['committedInputs']:,} committed inputs
with zero build errors and six universal binaries. Fifteen prior apps,
the normal saves and both preference files matched their recorded hashes.
[Mac screenshots and receipt](Verification/MachineSystems/HotbarReadablePack20261128/mac-package.json)

"""+plan.read_text())
