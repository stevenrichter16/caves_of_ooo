import hashlib
import json
import shutil
from pathlib import Path
import xml.etree.ElementTree as ET

run=Path(__file__).resolve().parent
docs=Path('/Users/steven/caves-of-ooo/Docs')
path=docs/'Verification/MachineSystems/InventoryTools20261128'
load=lambda name:json.loads((run/(name+'.json')).read_text())['data']['result']
records={t.get('fullname'):t.get('result')
         for t in ET.parse(run/'stacked.xml').getroot().findall('.//test-case')}
assert records and set(records.values())=={'Passed'}
guard=json.loads((run/'guard-after.json').read_text())
assert all(not g['changed'] for g in guard.values())
before,view,scraper,tray,menu,after=[load(key) for key in ('live-before','live-tools-open','live-scraper','live-standing-tray','live-native-tray-menu','live-gathered')]
assert before['tick']==view['tick']==scraper['tick']==tray['tick']==3610 and after['tick']==3620
copies,regrouped=load('live-all-copies'),load('live-regrouped')
assert any(row['BlueprintName']=='LiquidFlask' and row['units']>1 for row in view['rows'])
assert len(copies['rows'])>len(regrouped['rows'])==len(view['rows'])
assert before['sources']==view['sources']==scraper['sources']==tray['sources']
assert before['hp']==after['hp']==343
assert scraper['selected']=='2144' and tray['selected']=='2134'
assert any(row['Command']=='GatherTray' and not row['IsDisabled'] for row in menu['rows'])
assert any(entry['ID']=='2105' and entry['available']==3 for entry in after['sources'])
assert sum(entry['n'] for entry in after['loot'] if entry['BlueprintName']=='VentScale')==1
path.mkdir(exist_ok=False)
screens={}
for name in ('01-scraper-tools.png','02-ready-tray-tools.png','03-native-gather.png'):
    shutil.copy2(run/'screens'/name,path/name)
    screens[name]=hashlib.sha256((path/name).read_bytes()).hexdigest()
receipt={'entry':'I, Tab, U opens Tools','before':before,'scraper':scraper,'standingTray':tray,
         'nativeAction':menu,'after':after,'groupedRows':len(view['rows']),'individualRows':len(copies['rows']),'passes':len(records),'images':screens,'normalFiles':guard,
         'editorAfter':load('final-environment'),'startingSave':load('fork-receipt')['checkpoint'],
         'fixtureProvenance':'Historical supplied tray and scraper, original vents and ordinary previously earned work state'}
(path/'observations.json').write_text(json.dumps(receipt,indent=2)+'\n')
(path/'README.md').write_text(f"""# Tools in Inventory

Tools appears beside the other Pack tabs. Click it or press U from the
Inventory list. It shows what each accessible tool does, which work is
ready, and the conditions or materials each action needs. Up and Down
choose a tool, and Left and Right page through longer details.
Equivalent carried copies use the same counted rows as Inventory.
G shows the individual copies. Charges, contents, labels and condition
retain their own compatibility. An action still binds to one exact copy.

The view draws carried and equipped tools, cases in valid carried
storage, and stations that are visible and within ordinary reach. The
selected flask, scraper or other held tool opens its normal item action
menu. A stowed item can be taken into the pack. A placed tool opens the
world menu for that exact object. A material recipe can link back to the
same source row when it names the chosen tool and workpiece.

In the retained tray trial the player had a supplied scraper and two
supplied trays, one already standing beside original steam vents. The
new tab showed the carried scraper's needs, the carried tray's setup
state, and the nearby tray's ready catch. Browsing stayed at tick 3610.
Enter opened the standing tray's ordinary action menu. Gather put one
vent scale in the pack at tick 3620 and left three shared source catches.
HP stayed at 343.

{len(records)} focused cases passed in the final native run. They
covered exact flask ownership and payment, the particular sieve named by
a material quote, stowed and hidden controls, setup versus processing,
and the existing inventory and screening behaviors.

The mortar and pestle has no authored item or grinding process in the
current content. A tool with that capability can use the same item and
workpiece recipe paths once its process is authored.

[Scraper in Tools](01-scraper-tools.png) · [Ready tray in Tools](02-ready-tray-tools.png) · [Ordinary Gather action](03-native-gather.png) · [Exact receipts](observations.json)
""")
plan=docs/'MACHINE-SYSTEMS-EXECUTION-PLAN.md'
plan.write_text(f"""**Inventory Tools shows actual work and setup — November 28, 2026, America/Chicago.**
Tools shows carried, equipped, stowed and nearby equipment with
requirements and existing action and recipe routes. A supplied tray
beside original steam vents used Tools → World actions → Gather for
one vent scale at 3620. Browsing stayed at 3610 and 343 HP. All
{len(records)} distinct focused cases passed. [Live Tools and checks](Verification/MachineSystems/InventoryTools20261128/README.md)

"""+plan.read_text())
design=docs/'MACHINE-SYSTEMS-DESIGN.md'
design.write_text("""**Inventory Tools exposes the mechanics on current equipment.**
The Tools tab shows location, current operations and authored guidance
from the underlying Parts. Material-owned quotes record the exact tool
that the real work uses. Stowed tools use ordinary withdrawal and
nearby installations open ordinary Interact for the visible exact
owner. The work menu still owns validation, payment and time.
[Tools design and play](Verification/MachineSystems/InventoryTools20261128/README.md)

"""+design.read_text())
roadmap=docs/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md'
s=roadmap.read_text()
heading="## Work queue and evidence\n\n"
assert s.count(heading)==1
roadmap.write_text(s.replace(heading,heading+"""For #31–#40, the Tools tab shows nearby and carried processing
equipment with available work, setup and requirements. The actual
standing tray's displayed catch can open the ordinary Gather action,
which pays from the same finite source. [Tools tab and live route](Verification/MachineSystems/InventoryTools20261128/README.md)

"""))
print(len(records))
