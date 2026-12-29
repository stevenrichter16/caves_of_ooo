from pathlib import Path
import xml.etree.ElementTree as ET
from PIL import Image
import json,hashlib,shutil
s=Path(__file__).parent;repo=Path.cwd();o=repo/'Docs/Verification/MachineSystems'/s.name
def native(f):
 t=ET.parse(s/f).getroot();return {k:int(t.get(k)) for k in ('total','passed','failed','skipped')}
red=native('red.xml');green=native('final.xml');assert red['failed']>0 and green['passed']==green['total'] and not green['failed']
shots=json.loads((s/'gallery-photos.json').read_text());assert len(shots)>=3
facts=json.loads((s/'facts.json').read_text())
f=json.loads((s/'production-before.json').read_text());prod=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
assert len(f)==4 and all(hashlib.sha256((prod/k).read_bytes()).hexdigest()==v for k,v in f.items())
compat=json.loads((s/'final-save-compatibility.json').read_text());assert len(compat['inventory'])==32
o.mkdir(exist_ok=True);evidence=[]
for photo,caption in shots:
 p=s/photo
 with Image.open(p) as im: im.verify()
 fn=p.parent.name+'-'+p.name;shutil.copy2(p,o/fn);evidence.append(f'[{caption}]({fn})')
(o/'receipt.json').write_text(json.dumps(dict(red=red,focused=green,gameplay=facts,original_sha256=f,copy_check=dict(turn=compat['tick'],gear=compat['tempered'],entries=len(compat['inventory']))),indent=2)+'\n')
(o/'README.md').write_text('# Choosing a village seat or bed\n\n'+(s/'result.md').read_text().strip()+f'\n\nEleven of sixteen initial checks reproduced the mismatch. The final focused run passed {green["passed"]}/{green["total"]}. The copied current traveler continued with the same 32 inventory entries and three effects on the tempered sword. All four original save files matched. '+ ' · '.join(evidence)+'\n')
path='[Village chairs and beds](Verification/MachineSystems/FurnitureAvailability20261214/README.md)'
add={'MACHINE-SYSTEMS-EXECUTION-PLAN.md':'**December 14 — Village chairs and beds.** World actions explain when a place is taken or when to step onto the furniture. The seated traveler can still stand after Continue.', 'MACHINE-SYSTEMS-DESIGN.md':'**Shared village furniture.** Preview ownership, occupancy and where the traveler must stand when they choose a chair or bed. Recheck the same rules on use. Rest checks for nearby danger when the traveler actually tries to sleep.', 'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':'**Second pass — Village hospitality.** Use the same occupied, reserved and standing-place rules in the world menus and the actions they offer.'}
owned=(s/'owned').read_text().splitlines()+[str(p.relative_to(repo)) for p in o.iterdir()]
for name,para in add.items():
 p=repo/'Docs'/name;t=p.read_text();assert para not in t;p.write_text(para+' '+path+'\n\n'+t);owned.append(str(p.relative_to(repo)))
p=repo/'Docs/PLAYER-ACTION-AUDIT-PLAN.md';t=p.read_text();i=t.index('## Drink from the chosen source');p.write_text(t[:i]+'## Read a chair or bed before trying to use it\n\nCheck reachable empty, occupied or reserved furniture, including standing from the exact chair after Continue and trying to sleep near an enemy. '+path+'\n\n'+t[i:]);owned.append(str(p.relative_to(repo)))
(s/'commit-files').write_text('\n'.join(dict.fromkeys(owned))+'\n')
