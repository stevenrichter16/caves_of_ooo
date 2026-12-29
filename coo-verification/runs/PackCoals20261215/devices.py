from packlight import *
def goods(src):
 a=read(r/src);f=a['field_ref']; p=a['pid']
 rows=sorted([(i,bp,'held' if f(b,'InInventory')==p else str(a['cells'].get(k)),f(b,'StackCount') or 1) for k,(i,bp,b) in a['entries'].items() if bp in ('HushStrip','HushStripLaid','SpringTrap','SpringTrapLaid') and (k in a['cells'] or f(b,'InInventory')==p)])
 print('DEVICE',src,result(src)[0:3],rows,flush=True);return rows
def run(w):
 start(w,outside)
 try:
  base=goods(outside)
  pack(w);select(w,'hush strip');a=itemopts(w);print('SUPPLY',a,flush=True)
  choose(w,'lay hush strip west');print('HINT',capturetext(w,'choices')[-445:],flush=True);game(w)
  pack(w);select(w,'spring trap');print('SPRING',itemopts(w),flush=True);game(w)
  for key,label in [('S','south'),('D','east'),('A','west')]:
   rows=look(w,key,label)
   if any('lay >>' in v.lower() for v in rows):
    n.pick(w,rows,'lay >>');print(label+' group',n.snap(w,label+'-options'),flush=True)
   game(w)
  n.archive(w,w+'-cancel');assert base==goods(w+'-cancel')
  pack(w);select(w,'hush strip');choose(w,'lay hush strip west');n.step(w,'tap Enter;wait 0.39');watch(w);game(w);n.archive(w,w+'-laid');goods(w+'-laid')
  rows=look(w,'A','after');capture(w,'laid');game(w)
  n.step(w,'tap A;wait 0.41');watch(w);game(w);n.archive(w,w+'-walk');goods(w+'-walk')
  rows=look(w,'Period','underfoot');capture(w,'pickup')
  if any('take up' in e.lower() for e in rows):
   n.pick(w,rows,'take up');watch(w);game(w);n.archive(w,w+'-taken');goods(w+'-taken')
  else:game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':run('felt')
