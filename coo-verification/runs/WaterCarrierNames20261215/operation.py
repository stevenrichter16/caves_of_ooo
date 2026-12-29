from kit import *
def check(src,cell):
 a=read(r/src);f=a['field_ref'];p=a['pid'];position=lambda k:'carried' if f(a['entries'][k][2],'InInventory')==p else a['cells'].get(k)
 items=[(i,bp,position(k),f(b,'Held'),f(b,'Progress'),f(b,'StackCount') or 1) for k,(i,bp,b) in a['entries'].items() if i in ('2135','2738','2737') or (bp=='VentScale' and position(k)=='carried')]
 print('SAVED',src,a['metadata']['Turn'],items,flush=True)
 assert at(a,'FieldCampfire',(16,15))=='2738' and [t[2] for t in items if t[0]=='2135']==[cell]
 return a['metadata']['Turn']
def pick(w,rows,term):
 n.pick(w,rows,term);watch(w);game(w)
def collect(w,src):
 start(w,src)
 try:
  check(src,(16,15));rows=look(w,'D','legacy');n.pick(w,rows,'manage fitting');rows=n.snap(w,'manage');print('MANAGE',rows,flush=True);capture(w,'old-tray')
  pick(w,rows,'take up');n.archive(w,w+'-lifted');assert check(w+'-lifted','carried')==4300
  rows=look(w,'D','fire');capture(w,'open-fire');assert not any('set down east' in v for v in rows) and 'ignite >>' in rows;game(w)
 finally:n.step(w,'quit')
def match(w,source,viaPack):
 start(w,source)
 try:
  assert check(source,'carried')==4280
  rows=look(w,'D','east');assert not any('set down east' in v for v in rows);game(w)
  pack(w);select(w,'settling tray');a=itemopts(w);print('PACK',a,flush=True);assert not any('set down east' in v for v in a);choose(w,'set down northeast');capture(w,'location')
  if viaPack:n.step(w,'tap Enter;wait 0.36');watch(w);game(w)
  else:
   game(w);n.archive(w,w+'-cancel');assert check(w+'-cancel','carried')==4280
   rows=look(w,'Numpad9','ne');pick(w,rows,'set down northeast')
  n.archive(w,w+'-placed');assert check(w+'-placed',(16,14))==4290
  rows=look(w,'Numpad9','tray');game(w)
  if not viaPack:
   n.step(w,'rep 30 Period;wait 0.5');watch(w);n.step(w,'rep 30 Period;wait 0.5');watch(w)
   n.archive(w,w+'-ready');check(w+'-ready',(16,14))
   rows=look(w,'Numpad9','ready');capture(w,'harvest');game(w)
 finally:n.step(w,'quit')
def use(w,src):
 start(w,src)
 try:
  check(src,(16,14));rows=look(w,'Numpad9','arrived');capture(w,'return');pick(w,rows,'gather the vent scale')
  n.archive(w,w+'-spent');check(w+'-spent',(16,14));look(w,'Numpad9','spent');game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 collect('old-tray',legacy)
 match('from-world',outside,False)
 match('from-pack',outside,True)
 use('harvest','from-world-ready')
