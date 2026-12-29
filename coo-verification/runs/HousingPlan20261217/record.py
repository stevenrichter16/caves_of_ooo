from package import *
from pathlib import Path
import hashlib,xml.etree.ElementTree as ET,shutil,contextlib,io
p=Path('Docs/Verification/MachineSystems/HousingPlan20261217')
p.mkdir(exist_ok=True)
def sl(name):return (r/name).read_text().strip()
lines=[]
for n in ['red','green','focus','clearer-red','clearer-green','focus2']:
 xml=r/(n+'.xml')
 x=ET.parse(xml).getroot()
 lines.append(f"{n}  {x.get('passed')} passed, {x.get('failed')} failed, {x.get('skipped')} skipped. {x.get('duration')} seconds  SHA256 "+hashlib.sha256(xml.read_bytes()).hexdigest())
 if n=='focus2':
  cases=[c for c in x.iter('test-case') if c.get('name').startswith('HousingPlan')]
  assert len(cases)==14 and x.get('passed')=='1045' and x.get('failed')=='0'
  lines.extend([c.get('result')+' '+c.get('name') for c in cases])
for w in ['before','final','final-return','more','restart','after-traveler-savecheck']:
 log=sl(w+'/Player.log')
 assert not re.search('NullReferenceException|ArgumentException|IndexOutOfRangeException|Unhandled Exception',log)
lines.extend(['','Private player • Field clearing to Sill, before the plan'])
for s in sl('before/played.txt').splitlines():
 if s.startswith(('zone=','rep ','tap C;tap ')) and (s.startswith(('rep ','tap C;tap ')) or s!=lines[-1]):lines.append(s.strip())
assert 'trail hut plan' not in sl('before/shelf.labels.txt')
lines.extend(['','Provisioner before, buy side',sl('before/shelf.labels.txt').split('Sell from your pack')[0].rstrip()])
lines.extend(['','Retest from unchanged pre-trade shop save',sl('purchase.txt')])
for k in ['final/proof-price','final/offer','final/proof-funded','final/menu']:
 lines.extend(['',k]+sl(k+'.labels.txt').splitlines()[-9:])
lines+=['','Craft with the same stack in two turns']
lines += [l for l in sl('more/done.state').splitlines() if l.startswith(('zone=','log: You prepare'))]
a=read(r/'box-panel'); pid=a['pid']
stock=[(name,bp) for k,(name,bp,b) in a['entries'].items() if a['field_ref'](b,'InInventory')==pid and bp in ('TrailHutPlan','TimberWallPanel','CampBox','SalvagedTimber')]
assert sum(b=='TimberWallPanel' for _,b in stock)==5 and ('17652','TrailHutPlan') in stock and len(stock)==7
assert 'Missing from pack  24 lb' in sl('restart/proof-packed.labels.txt') and '5 of 11' in sl('more/proof-changed.labels.txt')
lines.extend([str(stock),sl('restart/proof-packed.labels.txt'),'','Independent traveler copy',sl('safe.txt')])
for src,dest in [('final/proof-quote','price'),('final/proof-funded','funded'),('final-return/proof-reader','read'),('restart/proof-packed','packed')]:
 shutil.copyfile(r/(src+'.png'),p/(dest+'.png'))
(p/'proof.txt').write_text('\n'.join(s.rstrip() for s in lines)+'\n')
