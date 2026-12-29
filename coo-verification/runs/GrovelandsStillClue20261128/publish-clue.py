import hashlib
import json
import shutil
import xml.etree.ElementTree as ET
from pathlib import Path

run=Path(__file__).resolve().parent
docs=Path('/Users/steven/caves-of-ooo/Docs')
proof=docs/'Verification/MachineSystems/GrovelandsStillClue20261128'
read=lambda name: json.loads((run/(name+'.json')).read_text())['data']['result']
before=read('before-reader')
after=read('after-reader')
sections={entry['Heading']:entry['Text'] for entry in after['sections']}
assert len(before['sections'])==1 and len(after['sections'])==2
assert sections['Description']==before['sections'][0]['Text']
assert 'mending tonic' in sections['How to use']
guard=json.loads((run/'guard-after.json').read_text())
assert all(not g['changed'] for g in guard.values())
red=ET.parse(run/'red.xml').getroot()
green=ET.parse(run/'final.xml').getroot()
assert (red.get('failed'),red.get('passed'))==('1','13')
assert (green.get('failed'),green.get('passed'))==('0','570')
proof.mkdir(exist_ok=False)
screens={}
for label in ('before','after'):
    name=label+'-fen-reader.png'
    shutil.copy2(run/'screens'/name,proof/name)
    screens[name]=hashlib.sha256((proof/name).read_bytes()).hexdigest()
position={field:read('after-after')[field] for field in ('zone','x','y','tick','hp','focus','items')}
(proof/'observations.json').write_text(json.dumps({
    'before':before['sections'],'after':after['sections'],'play':position,'screens':screens,
    'tests':{'redControls':13,'redMissingClue':1,'focusedPassed':570},
    'preservation':guard,'editorAfter':read('final-environment'),
    'fixture':str(read('after-fork')['checkpoint'])
},indent=2)+'\n')
(proof/'README.md').write_text("""# The Fen’s grove-red clue

The shared Examine reader shows what to do with harvested grove-red.
At an alchemy still, cleanse one fruit into pulp. Brew the pulp alone
for a mending tonic. The original warning to eat nothing red still
appears as written. The new clue uses the current visible, unspent
source and its actual authored yield.

Two copies of the same earned Fen save loaded through normal Continue.
Three steps reached the original red growth east of the traveler.
Interact → Examine showed the warning, and the new reader also showed
the preparation clue. Examining spent no time or materials. The
traveler remained at tick 4050 with 38 HP and the fruit was unharvested.
The previously verified harvest, still and tonic chain remains in the
original route record.

The native baseline lost the clue test and passed 13 controls. The final
570 focused tests passed, including both readers and hidden, stale,
carried, spent, wrong-yield and malformed sources. Independent review
checked the context and the matched screens. This was Editor gameplay.

[Old reader](before-fen-reader.png) · [Updated reader](after-fen-reader.png) · [Exact state and checks](observations.json) · [Earlier harvest, preparation and healing](../GrovelandsRedDetox20261128/README.md)
""")
plan=docs/'MACHINE-SYSTEMS-EXECUTION-PLAN.md'
plan.write_text("""**Fen grove-red names the optional still preparation — November 28, 2026, America/Chicago.**
The original red growth reader teaches cleanse one fruit at an alchemy
still, then brew the pulp alone for a mending tonic. The original
warning is preserved. Same earned save, same visible plant 51714,
and matched tick 4050, 38 HP and custody after Examine. All 570
focused tests passed. [Live readers and checks](Verification/MachineSystems/GrovelandsStillClue20261128/README.md)

"""+plan.read_text())
design=docs/'MACHINE-SYSTEMS-DESIGN.md'
s=design.read_text()
p='[Actual Fen source, Sill still and mending tonic](Verification/MachineSystems/GrovelandsRedDetox20261128/README.md)'
assert s.count(p)==1
design.write_text(s.replace(p,p+'\nThe visible original growth now gives the preparation clue in Examine\nwhile retaining the authored warning.\n[Matched old and new readers](Verification/MachineSystems/GrovelandsStillClue20261128/README.md)'))
roadmap=docs/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md'
s=roadmap.read_text()
assert s.count(p)==1
roadmap.write_text(s.replace(p,p+'\nThe growth’s Examine now teaches this route before the player commits\nto harvest. [Actual clue](Verification/MachineSystems/GrovelandsStillClue20261128/README.md)'))
