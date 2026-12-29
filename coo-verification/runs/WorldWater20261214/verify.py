from water import *
def after(w,src):
 game(w);n.archive(w,w+'-done')
 old=get(src);new=get(w+'-done')
 assert old[0]+10==new[0],new
 assert [t[2] for t in new[2] if t[1]=='LiquidFlask']==[4]
 assert not any(t[1]=='PouredLiquidPool' for t in new[2])
 was=next(t for t in old[2] if t[1] in ('CampHearth','FieldCampfire'))
 now=next(t for t in new[2] if t[0]==was[0])
 assert now[4]==was[4] and now[3]<150
def field(w,src):
 start(w,src)
 try:
  rows=n.cm(w,'D','fire');print('C',rows,flush=True)
  assert 'put out campfire (8 water)' in ' '.join(rows)
  for i in range(8):
   if any('4 left in the vessel' in l for l in rows):break
   n.step(w,'tap Down;wait 0.07');rows=n.snap(w,'highlight')
  print('hint',rows[-3:],flush=True);capture(w,'quote')
  game(w);n.archive(w,w+'-cancel');assert get(src)==get(w+'-cancel')
  rows=n.cm(w,'D','resumed');n.pick(w,rows,'put out campfire');log(w);after(w,src)
  rows=n.cm(w,'D','out');print('out',rows,flush=True);assert 'Flame remaining: 0' in ' '.join(rows)
  capture(w,'outcome')
 finally:n.step(w,'quit')
def loaded(w,src):
 start(w,src)
 try:
  n.archive(w,w+'-continued');assert get(src)==get(w+'-continued')
  rows=n.cm(w,'D','after');print('continued',rows,flush=True)
  assert 'Flame remaining: 0' in ' '.join(rows) and not any('put out' in l for l in rows)
  capture(w,'continued')
  game(w);pack(w);print('kept',n.snap(w,'kept')[-20:],flush=True);select(w,'liquid flask');rows=n.snap(w,'flask');assert '4/12 water' in ' '.join(rows);capture(w,'water-left')
 finally:n.step(w,'quit')
def packed(w,src):
 start(w,src)
 try:
  pack(w);select(w,'liquid flask')
  actions=next(l.split(': ',1)[1].split(' | ') for l in state(w).splitlines() if l.startswith('item menu '))
  index=next(i for i,l in enumerate(actions) if l.startswith('put out camp hearth'))
  print('inventory',index,actions[index],flush=True)
  if index:n.step(w,'rep '+str(index)+' Down;wait 0.18')
  capture(w,'from-pack');n.step(w,'tap Enter;wait 0.35');after(w,src)
 finally:n.step(w,'quit')
if __name__=='__main__':
 field('direct','field-ignited')
 loaded('reload','direct-done')
 packed('portable',hearth)
