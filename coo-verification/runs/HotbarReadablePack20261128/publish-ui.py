import hashlib
import json
import shutil
import xml.etree.ElementTree as ET
from pathlib import Path

run=Path(__file__).resolve().parent
repo=Path('/Users/steven/caves-of-ooo')
proof=repo/'Docs/Verification/MachineSystems/HotbarReadablePack20261128'
read=lambda name: json.loads((run/(name+'.json')).read_text())['data']['result']
before,pack,cast=(read(name) for name in ('ui-before','ui-pack','ui-hotbar-cast'))
assert before['tick']==pack['tick']==5480 and cast['tick']==5490
assert before['hp']==pack['hp']==cast['hp']==40
assert pack['pack'] and not pack['barActive'] and cast['barActive'] and 'CD 11' in cast['barCards']
assert {'Armor','Food','Seeds','Tonics','Books','Melee Weapons'} <= set(pack['paneLabels'])
tests=ET.parse(run/'final-green.xml').getroot()
assert tests.get('passed')=='640' and tests.get('failed')=='0'
guard=json.loads((run/'guard-after.json').read_text())
assert all(not section['changed'] for section in guard.values())
proof.mkdir(exist_ok=False)
screens=['01-hotbar-ready.png','02-inventory-categories.png','03-hotbar-in-use.png']
for name in screens:
    shutil.copy2(run/'screens'/name,proof/name)
result={'from':'c450f8888','tests':{'passed':640,'failed':0,'baselineGeometryFailures':4,'baselineSortFailures':1},
        'gameplay':{'before':before,'pack':pack,'afterActivation':cast},
        'screens':{name:hashlib.sha256((proof/name).read_bytes()).hexdigest() for name in screens},
        'preservation':guard,'editorAfter':read('final-environment')}
(proof/'observations.json').write_text(json.dumps(result,indent=2)+'\n')
(proof/'README.md').write_text("""# Larger inventory sections and skill hotbar

The large Inventory tab paints a heading before each item category and
repeats headings where sections continue into a new column or page.
Default item rows grew from 24 to 36 pixels and names from 20 to 26
pixels at normal scale. The icon boxes grew to 28 pixels. Name and
weight sorting work within each category. The list still selects and
opens the same item, including counted groups and nested storage.

The game hotbar uses ten cards and a shared shape for drawing and
pointer targeting. Each skill shows its binding, icon and current
state. The summary and help line has no activation hit. Full-screen
inventory hides the strip.

Ordinary Continue loaded the earned Tally save at tick 5480 and 40 HP.
Opening Inventory revealed nine item rows and six categories without
advancing time. Back in gameplay, the 1 key used En Garde. The same
card showed its cooldown at tick 5490, with HP still 40. Independent
reviews covered item custody, pointer details and the hotbar help
strip. All 640 focused Edit Mode tests passed.

[Inventory](02-inventory-categories.png) · [Hotbar ready](01-hotbar-ready.png) · [En Garde cooldown](03-hotbar-in-use.png) · [Play and test observations](observations.json)
""")
continuation=repo/'Docs/MACHINE-SYSTEMS-EXECUTION-PLAN.md'
prior=continuation.read_text()
continuation.write_text("""**Gameplay hotbar and larger categorized Inventory — November 28, 2026, America/Chicago.**
The large Inventory tab uses 36-pixel item rows and folio sections.
Category headings persist through name and weight sorts. Skill cards
show binding, icon, readiness and cooldown in the existing hotbar strip.
Tally Continue verified six categories, unchanged tick while browsing,
and the 1 key using En Garde with a visible cooldown. All 640 focused
Unity tests passed. [Play and screenshots](Verification/MachineSystems/HotbarReadablePack20261128/README.md)

"""+prior)
