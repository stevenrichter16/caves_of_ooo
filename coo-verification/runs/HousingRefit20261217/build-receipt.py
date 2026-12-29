from pathlib import Path
import xml.etree.ElementTree as et
import re,hashlib
r=Path(__file__).parent
for tag in 'red first repeat2 input focus1 checks safe focus2 focus3'.split():
 p=r/(tag+'.xml')
 e=et.parse(p).getroot()
 print(tag,'passed / failed / skipped',*(e.get(k) for k in ('passed','failed','skipped')), 'SHA256',hashlib.sha256(p.read_bytes()).hexdigest())
 if tag=='focus3':
  cases=[c for c in e.iter('test-case') if c.get('name').startswith('HousingBuild')]
  assert len(cases)==22 and e.get('result')=='Passed'
  print('Elapsed seconds', e.get('duration'))
  for c in cases: print(c.get('result'),c.get('name'))
def txt(f):return (r/f).read_text().splitlines()
print('\nEarlier mouse attempt under the legacy input reader')
print(next(line for line in txt('play-summary') if line.startswith('east ')))
print('Final east, repeated east, southeast')
print(*txt('realmouse/pointer.txt'),sep='\n')
print('\nFinal key, mouse and held gamepad observations')
for file in ['final-walk.txt','tight.txt','openfirst-summary']:
 for line in txt(file):
  if line.startswith('Traceback'):
   print('The driver expected the last panel to fit. It stayed in the pack. See the same square after the door opened.')
   break
  if not re.match('^[a-z-]+ [0-9]+ [0-9]+ input=',line): continue
  print(line.strip())
for w in ['realkeys','realreturn','realpad','realmouse','tightcorner','opencorner','joint']:
 print('\n'+w)
 prev=None
 for row in txt(w+'/pantry.txt'):
  rest=row.split(' weight=')[0]
  panels=sorted(map(int,re.findall(r'(\d+)-TimberWallPanelx1',row)))
  placed=re.findall(r'panel=(\d+@\d+,\d+) standing=True solid=True movement=True state=Installed serial=(\d+)',row)
  if w in ("tightcorner","opencorner","joint"):rest+=" closed="+row.split(" closed=")[1].split()[0]
  ids=panels+[int(s.split('@')[0]) for s,k in placed]
  assert len(set(ids))==len(ids)==15,(w,rest,panels,placed)
  s=rest+' packed='+str(len(panels))+' installed='+str(len(placed))+' '+', '.join(id+' #'+serial for id,serial in placed)
  if s!=prev:print(s)
  prev=s
 if w=='realreturn':
  assert ('17605@45,12','2') in placed
 if w=='realpad':
  assert sum('heldbutton' in s for s in txt(w+'/played.txt'))>=3
for name in ('together','openway','fit'):
 print(name,*txt('tightcorner/'+name+'.txt')[:3])
print(*[v for v in txt('joint/after-exam.labels.txt') if 'enclose' in v])
print('\n'+txt('final-copy.txt')[0])
