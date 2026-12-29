import hashlib
import json
from pathlib import Path

run=Path(__file__).resolve().parent
repo=Path('/Users/steven/caves-of-ooo')
out=Path((run/'package-output.txt').read_text().strip())
dest=repo/'Docs/Verification/MachineSystems/FilterHoodGasContact20261128'
def read(section):
    return json.loads((out/(section+'.json')).read_text())
pins=read('package-pins')
process=read('process-plume')
keep=read('preservation')
build=pins['build']
assert build['commit']==(run/'published-revision.txt').read_text().strip() and build['errors']==0
assert process['startPrivateSave']==keep['privateSlotAfter']
assert all(keep['pinnedNormalPreferenceFilesMatchBytes'].values()) and keep['playerStopped']
assert len(pins['retainedAppFiles'])==12 and keep['publishedAppAndRetainedAppsExact']
log=(out/'player-plume.log').read_text(errors='replace')
assert 'Using device Apple M5' in log and '[ActionMenu:ui-open] actions=2' in log
src=out/'01-mac-plume-warning.png'
image=dest/'mac-plume-warning.png'
image.write_bytes(src.read_bytes())
state=json.loads((run/'guard-after.json').read_text())
assert all(not v['changed'] for v in state.values())
receipt={'package':build['output'],'runtime':build['commit'],'hardware':'Apple M5',
         'buildSeconds':build['seconds'],'errors':build['errors'],'warnings':build['warnings'],
         'committedInputs':pins['committedInputs'],'packagedFiles':len(pins['appFiles']),
         'architecture':pins['universalBinaries'],'retainedApps':pins['retainedAppFiles'],
         'preservation':keep,'normalQuickAndTracked':state,
         'ordinaryContinue': {'image':image.name,'sha256':hashlib.sha256(image.read_bytes()).hexdigest(),
                              'input':['Continue','Interact east'], 'position':[43,12],'tick':3000,'HP':40,
                              'lines':['Air: poison gas (wear a filter)','On the ground: bog mire'],
                              'privateSlotUntouched':True,'scope':'Standalone presentation check. Contact gameplay was separate Editor evidence.'},
         'physicalIntelTested':False,'steamDeckTested':False}
(dest/'mac-package.json').write_text(json.dumps(receipt,indent=2)+'\n')
print({k:receipt[k] for k in ('runtime','committedInputs','packagedFiles','buildSeconds','errors','warnings')})
