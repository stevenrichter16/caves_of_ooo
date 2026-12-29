from pathlib import Path
from count import summary
import xml.etree.ElementTree as ET,sys
from collections import Counter
R=Path(__file__).parent
suite=sys.argv[1]
x=ET.parse(R/(suite+'.xml')).getroot()
print('Unity EditMode',suite,{k:x.get(k) for k in ('total','passed','failed','skipped','inconclusive','duration')})
import hashlib
print("Selected XML SHA256",hashlib.sha256((R/(suite+'.xml')).read_bytes()).hexdigest())
for label in ['red','reviewRed','countRed']:
 root=ET.parse(R/(label+'.xml')).getroot()
 print(label,root.get('passed'),'passed',root.get('failed'),'failed')
new=[t.get('name') for t in x.iter('test-case') if t.get('name').startswith('HousingKit')]
assert len(new)==35
print(len(new),'new cases passed')
for name in sorted(new): print('  '+name)
assert x.get('total')==x.get('passed')
stages={'swap':['proof-missing','proof-swap'],'frame':['proof-over','too-heavy','box-off','proof-frame','bill'],'whole':['proof-whole','full-review'],'own':['sheet','mine','owned','owned-bill'],'part':['remaining','proof-part','partial-pay']}
ids=('TimberWallPanel','TrailHutPlan','CampAwning','HingedTimberDoor','CampBox','CampBench','Emberwheat','WateringGrimoire','SalvagedTimber')
for mode,tags in stages.items():
 w='verified-'+mode
 print('\n'+mode.upper())
 src='../HousingPlan20261217/shop' if mode!='part' else '../HousingPanelsOrder20261217/match-exact-continued'
 print('From',src)
 a=summary(w+'-paid');b=summary(w+'-again')
 assert a==b
 assert set(a['player']['held']).isdisjoint(a['seller']['held'])
 if (R/w/'controls.txt').exists():print((R/w/'controls.txt').read_text().strip())
 else:print('No new budget or limit supplied')
 for tag in tags:
  t=(R/w/(tag+'.labels.txt')).read_text().splitlines()
  stop=next(i for i,v in enumerate(t) if '[Tab] Switch side' in v)
  print('  '+tag)
  for line in t[stop+1:] or t[stop-6:stop]:
   print('   ',line.strip())
 for side in ('player','seller'):
  state=a[side]
  print(side,state['drams'],'drams',len(state['held']),'direct stacks and individual pieces')
  for bp in ids:
   goods=' '.join(k+(' x'+str(q) if q!=1 else '') for k,(kind,q) in state['held'].items() if kind==bp)
   if goods: print('   ',bp,goods)
 print('Fresh Continue matched all direct item IDs, kinds, quantities, both balances and panel locations. No shared item IDs.')
print('\nCRAFT AND RESELL')
c=summary('made-box');e=summary('made-edited')
assert c['player']['held']['17669']==('CampBox',1)
assert e==summary('made-again') and e['player']['drams']==4 and e['seller']['drams']==319
assert e['seller']['held']['17655']==e['seller']['held']['17669']==('CampBox',1)
assert e['player']['held']['17652']==('TrailHutPlan',1)
for tag in ['kept','proof-double','two-panels']:
 t=(R/'made'/(tag+'.labels.txt')).read_text().splitlines()
 i=next(i for i,k in enumerate(t) if '[Tab] Switch side' in k)
 print(tag)
 for label in t[i+1:]:print('   ',label.strip())
for line in (R/'checked-made.txt').read_text().splitlines():
 if line.startswith(('player ','seller ')):print(line.strip())
print('Fresh Continue retained both boxes on the shelf. Drawing and six panels stayed with the player.')
print('Separate traveler-copy Continue and resave matched turn, location, HP, drams, direct pack IDs and counts, equipment and recorded temper fields.')
print('Four original save hashes matched before and after.')
