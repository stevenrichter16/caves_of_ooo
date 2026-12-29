from drive import *
from pathlib import Path
import runpy,sys,json
f=runpy.run_path(str(r/'finish-play.py'))
def ro(w,want):
 rows=snap(w,want)
 if any('Finish text' in l for l in rows):
  step(w,'tap Enter;wait 0.3');rows=snap(w,want+'-read')
 return rows
def expecting(w,needle,title):
 for n in range(3):
  rows=ro(w,title+str(n))
  if needle in ' '.join(rows):return rows
  assert 'Next page' in ' '.join(rows) or 'Finish text' in ' '.join(rows) or n==0,rows
  step(w,'tap Enter;wait 0.4')
 raise RuntimeError(needle)
def game(w):
 f['game'](w)
def walk_to(w,x,y):
 target=Path.home()/'Library/Application Support/CavesOfOooPlaytests/Gantry Host Oath/Saves'
 for i in range(30):
  st=step(w,'tap F5;wait 0.33')
  if f'at={x},{y} ' in st:return
  m=cmd(r/'walk.py',target,str(x),str(y)).strip()
  assert m,st[:120]
  keys=[key for n,key in re.findall(r'rep (\d+) (\w+)',m) for _ in range(int(n))]
  step(w,';'.join('tap '+k for k in keys[:3]))
 raise RuntimeError('could not reach caravan shelter')
def start(w,src):f['launch'](w,src)
def read(src):
 a={};sys.argv=['',str(r/src)];exec((r/'walk.py').read_text().split('from collections import deque')[0],a)
 b=a['player'];j=b.find(b'UnderTheClothEffect');e=a['entries'];p=a['pid'];m=a['metadata'];st=json.loads(cmd(r/'read-bowl.py',r/src))
 st['protectUntil']=a['field_ref'](b[j:],'ExpiryTick') if j>=0 else None
 pat=rb'HostId\x01[\x01-\x7f]([0-9]+)';h=re.search(pat,b[j:j+300]) if j>=0 else None;st['host']=h[1].decode() if h else None
 st['pack']=sorted((i,bp,a['field_ref'](bb,'StackCount') or 1) for i,bp,bb in e.values() if a['field_ref'](bb,'InInventory')==p)
 zi=a['string'](m['ActiveZoneID']);pos=a['raw'].index(zi*2)+2*len(zi)+28
 for x in range(80):
  for y in range(25):
   if (x,y)==a['cells'][p]:st['indoors']=bool(a['raw'][pos+2])
   pos+=7+4*a['int_at'](pos+3)
 return st
if __name__=='__main__':
 w='guest';start(w,'bowl-active-and-supplied')
 rows=chat(w,'S','host-opening')
 assert 'public cloth is torn' in ' '.join(rows) and 'caravan tent' in ' '.join(rows),rows
 rows=choose(w,rows,'I sit,','word-given');assert 'For three days' in ' '.join(rows),rows
 game(w);archive(w,'accepted');step(w,'quit')
 w='continue-guest';start(w,'accepted');archive(w,'accepted-reopened');step(w,'quit')
 first=read('bowl-active-and-supplied');accepted=read('accepted');assert accepted==read('accepted-reopened')
 assert accepted['host']=='11575' and accepted['protectUntil']==4900 and accepted['pack']==first['pack'] and accepted['drams']==first['drams'] and accepted['poleStage']==1
 w='traveler';start(w,'bowl-active-and-supplied');rows=chat(w,'S','start');rows=choose(w,rows,'No —','declined');game(w)
 walk_to(w,62,18);archive(w,'under-roof')
 st=read('under-roof');assert st['indoors'] and not st['host'] and st['poleStage']==1
 step(w,'tap C;tap S;wait 0.4');rows=snap(w,'bed');print('bed:',rows,flush=True);game(w);step(w,'quit')
 w='hung';start(w,'mended-at-host');d=follow(w,'15233','repaired-contact');rows=chat(w,d,'hung-greeting');print('repaired:',rows[:7],flush=True)
 assert 'There is shade' in ' '.join(rows) and 'is torn' not in ' '.join(rows);game(w);step(w,'quit')
 names=['bowl-active-and-supplied','accepted','accepted-reopened','under-roof','repaired-contact']
 (r/'outcomes.json').write_text(json.dumps({name:read(name) for name in names},indent=2)+'\n')
