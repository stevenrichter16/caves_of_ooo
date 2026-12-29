from packlight import *
def goods(src):
 a=read(r/src);f=a['field_ref']; p=a['pid']
 rows=sorted([(i,bp,'held' if f(b,'InInventory')==p else str(a['cells'].get(k)),f(b,'StackCount') or 1) for k,(i,bp,b) in a['entries'].items() if bp in ('HushStrip','HushStripLaid','SpringTrap','SpringTrapLaid') and (k in a['cells'] or f(b,'InInventory')==p)])
 print('DEVICE',src,result(src)[0:3],rows,flush=True);return rows
def run(w):
 start(w,outside)
 try:
  base=goods(outside)
  pack(w);select(w,'hush strip');a=itemopts(w);print('SUPPLY',a,flush=True);assert 'lay hush strip west' in a and not any(v.endswith((' east',' south')) for v in a)
  choose(w,'lay hush strip west');print('HINT',capturetext(w,'choices')[-445:],flush=True);game(w)
  pack(w);select(w,'spring trap');b=itemopts(w);print('SPRING',b,flush=True);assert any(v.endswith(' west') for v in b) and not any(v.endswith((' east',' south')) for v in b);game(w)
  for key,label in [('S','south'),('D','east'),('A','west')]:
   rows=look(w,key,label)
   capture(w,label+'-menu')
   assert any('lay a device' in v.lower() for v in rows)==(label=='west')
   if label=='west':
    n.pick(w,rows,'lay a device');print(label+' group',n.snap(w,label+'-options'),flush=True)
   game(w)
  n.archive(w,w+'-cancel');assert base==goods(w+'-cancel') and result(w+'-cancel')[0]==4280
  pack(w);select(w,'hush strip');choose(w,'lay hush strip west');n.step(w,'tap Enter;wait 0.39');watch(w);game(w);n.archive(w,w+'-laid');goods(w+'-laid')
  rows=look(w,'A','after');capture(w,'laid');assert 'build unlit campfire' not in rows;game(w)
  n.step(w,'tap A;wait 0.41');watch(w);game(w);n.archive(w,w+'-walk');goods(w+'-walk')
  rows=look(w,'Period','underfoot');capture(w,'pickup')
  if any('take up' in e.lower() for e in rows):
   n.pick(w,rows,'take up');watch(w);game(w);n.archive(w,w+'-taken');assert goods(w+'-taken')==base
  else:game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':run('felt')
