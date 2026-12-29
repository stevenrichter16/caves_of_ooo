import hashlib,json,shutil
from pathlib import Path

run=Path(__file__).resolve().parent
out=Path((run/'package-output.txt').read_text().strip())
docs=Path('/Users/steven/caves-of-ooo/Docs')
proof=docs/'Verification/MachineSystems/DialogueViewportCenter20261128'
read=lambda name:json.loads((out/(name+'.json')).read_text())
pins=read('package-pins')
build=pins['build']
protected=read('preservation')
process=read('process-centered')
assert build['commit']==(run/'published-revision.txt').read_text().strip()
assert build['errors']==0 and 'Using device Apple M5' in (out/'player-centered.log').read_text()
assert process['startPrivateSave']==protected['privateSlotAfter'] and protected['playerStopped']
assert protected['publishedAppAndRetainedAppsExact'] and all(protected['pinnedNormalPreferenceFilesMatchBytes'].values())
assert len(pins['retainedAppFiles'])==14 and len(pins['universalBinaries'])==6
image=proof/'centered-mac-rack.png'
shutil.copy2(out/image.name,image)
receipt={'package':build['output'],'runtime':build['commit'],'hardware':'Apple M5','committedInputs':pins['committedInputs'],
         'buildSeconds':build['seconds'],'errors':build['errors'],'warnings':build['warnings'],
         'packagedFiles':len(pins['appFiles']),'architectures':pins['universalBinaries'],'retainedApps':pins['retainedAppFiles'],
         'preservation':protected,'nativePlay':{'inputs':['Continue','Interact southwest','Chat','Open rack','Close'],
                 'visual':'Dialog card centered in map, clear of sidebar and hotbar',
                 'image':image.name,'sha256':hashlib.sha256(image.read_bytes()).hexdigest()},
         'physicalIntelTested':False,'steamDeckTested':False}
(proof/'mac-package.json').write_text(json.dumps(receipt,indent=2)+'\n')
readme=proof/'README.md'
readme.write_text(readme.read_text()+"\nThe current universal Mac package displayed the centered card in an ordinary\nTally Continue on Apple M5. [Mac screenshot](centered-mac-rack.png) ·\n[Package and preservation receipt](mac-package.json)\n")
plan=docs/'MACHINE-SYSTEMS-EXECUTION-PLAN.md'
plan.write_text("""**Current Mac app centers the conversation card — November 28, 2026, America/Chicago.**
Runtime 84dc52508 retains the new conversation style and centers it in the
gameplay viewport. Apple M5 ordinary Continue reached Darret’s centered
rack. The build used 32,316 committed inputs, with zero errors and six
universal binaries. Fourteen prior apps, normal saves and preferences
matched their recorded files.
[Mac screenshot and receipt](Verification/MachineSystems/DialogueViewportCenter20261128/mac-package.json)

"""+plan.read_text())
