from pathlib import Path
import xml.etree.ElementTree as et
import hashlib
r=Path(__file__).parent
for tag in 'red green review release1 baseline focus2 cold scoped focus3'.split():
 p=r/(tag+'.xml')
 e=et.parse(p).getroot()
 print(tag,'passed / failed / skipped',*(e.get(k) for k in ('passed','failed','skipped')), 'SHA256',hashlib.sha256(p.read_bytes()).hexdigest())
 if tag=='focus3':
  cases=[c for c in e.iter('test-case') if c.get('name').startswith('HousingCover')]
  assert len(cases)==18 and e.get('result')=='Passed'
  print('Elapsed seconds', e.get('duration'))
  for c in cases: print(c.get('result'),c.get('name'))
print('Private GameBootstrap capture excerpts. Repeated samples with the same relevant state omitted.')
def txt(f):return (r/f).read_text().splitlines()
for label in ('stone','loaded','relocate','intact','edge','frayed','lastopen','lastcover'):
 print('\n'+label)
 prev=None
 for row in txt(label+'/pantry.txt'):
  short=row.split(' weight=')[0]+' hp='+row.split(' hp=')[-1]
  if short!=prev:print(short)
  if label=='loaded' and short!=prev and (row.startswith('4740') or row.startswith('4750')):
   print('box='+row.split(' box=')[1].split(' door=')[0])
  prev=short
 if label=='intact':
  assert row.count('17625-CampAwningx1')==1 and row.count('17626-SteamCondenserx1')==1
  print('Packed once each 17625-CampAwning and 17626-SteamCondenser')
 if label.startswith('last'):
  for s in txt(label+'/state.txt'):
   if s.startswith('log:') and any(x in s for x in ('shadow','dive','sky-sari','awning')):print(s)
for f in ['stone/bare-menu','stone/under-menu','edge/atdoor-menu','edge/atdoor-exam','edge/inside-menu','frayed/frayed-menu','relocate/removed-menu']:
 print(f,*[x for x in txt(f+'.labels.txt') if 'Open sky' in x or 'dives' in x.lower()])
print('edge',next(s for s in txt('edge/within.txt') if s.startswith('focus=')))
print(*txt('live-confirmed.txt'))
