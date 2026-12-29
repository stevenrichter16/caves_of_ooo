from browse import *
from outfit import travel
import time
def now(w,src):
 a=read(r/src); f=a['field_ref'];es=a['entries'];v={'tick':a['metadata']['Turn'],'hp':a['metadata']['HPSummary'],'zone':a['metadata']['ActiveZoneID'],'ink':f(a['player'],'Ink'),'drams':f(a['player'],'Drams'),'at':a['cells'][a['pid']]}
 for k,(i,b,s) in es.items():
  if i in ['52775','95219'] and b in ['FieldSatchel','HandSieve']:
   owner=f(s,'InInventory');v[b]=(i,es[owner][0] if owner in es else None,b'CavesOfOoo.Core.RentalPart,' in s)
 print(src,v,flush=True);return v
def stable(w,src):n.archive(w,src);return now(w,src)
def leg(w,d,heading):
 n.step(w,'tap C;tap '+d+';wait 0.22');q=n.snap(w,heading);return q
def ready(w,label):
 for k in range(40):
  q=n.snap(w,label)
  if 'Select response' in ' '.join(q):return q
  time.sleep(.15)
 raise RuntimeError(q)
def return_view(w,d):
 n.chat(w,d,'quartermaster')
 rows=ready(w,'quartermaster-ready')
 n.step(w,'tap '+n.key(rows,'return a loan')+';wait 0.20')
 q=ready(w,'return-ready');print('return page',q,flush=True);return q
def stow_screen(w):
 cursor=0
 for t in range(12):
  labels=n.snap(w,'stow-page-'+str(t))
  options=[s for s in labels if s.startswith('Stow ') or s in ('View contents','Back to pack')]
  page=next((re.search(r'(\d+)-(\d+) / (\d+) choices',s) for s in labels if 'choices - scroll' in s),None)
  start=int(page[1])-1 if page else 0
  for j,v in enumerate(options):
   if v=='Stow hand sieve':
    delta=start+j-cursor
    if delta:n.step(w,f'rep {abs(delta)} '+('Down' if delta>0 else 'Up'))
    n.step(w,'tap Enter;wait 0.25');return
  print('available',options,flush=True);assert page
  advance=min(5,int(page[3])-1-cursor);assert advance
  n.step(w,f'rep {advance} Down');cursor+=advance
 raise AssertionError('Could not find loose sieve')
def stow(w):
 pack(w);select(w,'field satchel');n.cmd(r/'play.py','pick',w,'Stow from pack');stow_screen(w)
 game(w);s=stable(w,'sill-packed');assert s['HandSieve'][1]=='52775' and s['HandSieve'][2]
def trip():
 w='using-the-satchel';start(w,'bought-satchel')
 try:
  stow(w);travel(w,0,4);s=stable(w,'tally-arrival')
  d=approach(w,'95125');s=stable(w,'tally-counter');print('at counter',d,flush=True)
  rows=leg(w,d,'before-direct');print('world',rows,flush=True);capture(w,'old-counter');game(w)
  rows=return_view(w,d);capture(w,'before-return');assert 'No loans to return' in rows,rows
 finally:n.step(w,'quit')
if __name__=='__main__':trip()
