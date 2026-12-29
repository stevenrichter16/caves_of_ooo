from basket import *
cue='Empty when you last checked.'
def txt(rows):return ' '.join(' '.join(rows).split())
def menu(w,dr,when,expect,photo=False):
 rows=n.cm(w,dr,when);print(when,' '.join(rows)[:225],flush=True)
 assert (cue in txt(rows))==expect
 if photo:capture(w,when)
 return rows
def look(w,dr,when,expect,photo=False):
 rows=menu(w,dr,when+'-menu',expect,photo and not expect)
 n.pick(w,rows,'examine');words=snap(w,when)
 assert (cue in txt(words))==expect
 if photo and expect:capture(w,when)
 back(w)
def details(name):
 check(name)
 a=read(r/name);p=a['pid'];f=a['field_ref']
 inventory=sorted((i,bp,f(body,'StackCount') or 1) for i,bp,body in a['entries'].values() if f(body,'InInventory')==p)
 mine=sorted((i,bp) for i,bp,count in inventory if bp=='GlacierSalt')
 print('salt',mine,'seen',b'Storage.LastEmpty.83335' in a['player'],'other',b'Storage.LastEmpty.83365' in a['player'],flush=True)
 assert b'Storage.LastEmpty.83365' not in a['player']
 return a['metadata']['Turn'],a['cells'][p],inventory, b'Storage.LastEmpty.83335' in a['player']
def save(w,part):
 s=w+'-'+part;n.archive(w,s);return details(s)
def walk(w):
 start(w,src)
 try:
  n.walk(w,src,55,22,w+'-beside');old=details(w+'-beside')
  look(w,'A','first',False,True)
  rows=peek(w,'A','salt');assert 'glacier salt' in txt(rows);capture(w,'salt')
  back(w);assert save(w,'leave')==old
  rows=menu(w,'A','unchanged',False);n.pick(w,rows,'open')
  n.step(w,'tap Tab;wait 0.25');back(w);x=save(w,'took');assert x[0]==old[0]+10 and x[3] and not old[3] and set(x[2])-set(old[2])=={('74472','GlacierSalt',2)} and set(old[2])-set(x[2])=={('74472','GlacierSalt',1)}
  rows=menu(w,'A','last-take',True,True);back(w)
  n.step(w,'tap D;tap A;wait 0.22');y=save(w,'walked');assert y[1]==(55,22) and y[3] and y[0]==x[0]+20
 finally:n.step(w,'quit')
def backagain(w,s):
 start(w,s)
 try:
  before=details(s);look(w,'A','return',True,True);assert save(w,'read')==before
  opts=peek(w,'A','deposit');assert 'Contents (empty)' in txt(opts) and 'Store from pack' in txt(opts)
  capture(w,'deposit')
  n.step(w,'tap Enter;wait 0.28')
  print('Store',state(w)[:95],flush=True)
  back(w);after=save(w,'put-back')
  assert not after[3] and len(after[2])==len(before[2])-1 and after[0]==before[0]
  rows=menu(w,'A','after-deposit',False);n.pick(w,rows,'open');rows=snap(w,'what-i-left')
  assert 'hatchet' in txt(rows);capture(w,'what-i-left');back(w)
 finally:n.step(w,'quit')
def restore(w,s):
 start(w,s)
 try:
  before=details(s)
  rows=menu(w,'A','renewed',False);n.pick(w,rows,'open');rows=snap(w,'still-here')
  assert 'hatchet' in txt(rows);back(w)
  assert save(w,'still-placed')==before
  n.step(w,'tap A;wait 0.2');old=save(w,'moved');print(old[:2],flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':globals()[args[1]](*args[2:])
