from browse import *
dry='../CampGarden20261213/dry-sprout'
def observe(w):
 a=read(r/w);f=a['field_ref'];pos=a['cells'][a['pid']]
 v=[(i,bp,f(b,'Volume'),f(b,'MoistureTicks'),f(b,'GrowthStage'),f(b,'TicksInStage'),f(b,'Charges')) for k,(i,bp,b) in a['entries'].items() if a['cells'].get(k)==(pos[0]+1,pos[1]) or (f(b,'InInventory')==a['pid'] and ('Flask' in bp or bp=='Waterskin'))]
 s=(a['metadata']['Turn'],a['metadata']['HPSummary'],pos,sorted(v))
 print(w,s,flush=True);return s
def itemopts(w):
 return next(l.split(': ',1)[1].split(' | ') for l in state(w).splitlines() if l.startswith('item menu '))
def choose(w,term):
 actions=itemopts(w);i=next(i for i,l in enumerate(actions) if term.lower() in l.lower())
 if i:n.step(w,'rep '+str(i)+' Down;wait 0.17')
def first(w):
 start(w,dry)
 try:
  observe(dry);rows=n.cm(w,'D','east');print('world',rows,flush=True);game(w)
  pack(w);print('bag',inventory_rows(w),flush=True);select(w,'liquid flask')
  print('vessel',itemopts(w),flush=True);capture(w,'pack')
  game(w);rows=n.cm(w,'D','plant');n.pick(w,rows,'water with');log(w);n.archive(w,w+'-paid');observe(w+'-paid')
 finally:n.step(w,'quit')
if __name__=='__main__':first('field')
def water(w):
 pack(w);select(w,'liquid flask')
 if any('brine' in k for k in itemopts(w)):
  assert not any(k.startswith('water ') for k in itemopts(w)),itemopts(w)
  n.step(w,'tap Escape;wait 0.16;tap Down;tap Enter;wait 0.18')
 print('water',itemopts(w),flush=True);assert any('drink water' in t for t in itemopts(w))
def pour(w,single):
 start(w,dry)
 try:
  water(w);capture(w,'before');choose(w,'pour one water east' if single else 'pour water east')
  capture(w,'pour');n.step(w,'tap Enter;wait 0.33');log(w);game(w);n.archive(w,w+'-after');observe(w+'-after')
  rows=n.cm(w,'D','after');print('after',rows,flush=True)
 finally:n.step(w,'quit')
