from cartwood import *
def focus(w,rows,term,tag):
 i=next(i for i,t in enumerate(rows) if term.lower() in t.lower())
 steps=sum(len(v)==1 and v.isalpha() for v in rows[:i])-1
 if steps>0:n.step(w,f'rep {steps} Down;wait 0.22')
 t=capturetext(w,tag);print(tag,t[-445:],flush=True);return t
def save(w,tag):
 game(w);n.archive(w,w+'-'+tag);return profile(w+'-'+tag)
def units(s,bp):
 return sum((ct or 1)for i,b,cell,ct,k in s[3] if b==bp)
def check_result(x,t,strap):
 assert x[:3]==(t,'Overworld.10.11.0',(61,2)),x
 assert not any(i=='12336' for i,b,c,ct,inv in x[3])
 assert units(x,'SalvagedTimber')==2 and units(x,'CuredLeatherOffcut')==int(strap) and units(x,'Hatchet')==1 and units(x,'RawMeat')==1
def inspect_tool(w):
 pack(w);select(w,'hatchet');print('TOOL',itemopts(w),flush=True)
 return [x for x in itemopts(w) if 'overturned cart' in x.lower()]
def chop(w,src,trim=False,via=False):
 start(w,src)
 try:
  prev=profile(src);tick=prev[0]
  rows=look(w,'D','menu')
  if 'overturned cart' in rows:n.pick(w,rows,'overturned cart');rows=n.snap(w,'cartsel')
  assert 'dismantle for timber (2)' in rows,rows
  text=focus(w,rows,'dismantle for timber','decision')
  assert 'whole cart' in text and ('strap' in text)==(src=='intact')
  if src=='intact':
   assert 'Cut one leather offcut' in rows
   game(w);assert save(w,'cancel')==prev
   rows=look(w,'D','next')
  if trim:
   n.pick(w,rows,'Cut one leather offcut');watch(w);result=save(w,'leather');tick+=10
   assert units(result,'CuredLeatherOffcut')==1 and units(result,'SalvagedTimber')==0 and result[0]==tick
   rows=look(w,'D','cut-strap');assert 'Cut one leather offcut' not in rows
   t=focus(w,rows,'dismantle for timber','spent');assert 'strap' not in t and 'whole cart' in t
  if via:
   game(w);opts=inspect_tool(w);assert len(opts)==1
   choose(w,opts[0]);print('FROM TOOL',capturetext(w,'from-hatchet')[-421:],flush=True)
   n.step(w,'tap Enter;wait 0.45')
  else:n.pick(w,rows,'dismantle for timber')
  watch(w);game(w);capture(w,'cleared')
  after=save(w,'after');check_result(after,tick+10,trim)
  rows=look(w,'D','after-menu')
  assert not any('overturned cart' in t or 'dismantle for timber' in t or 'Cut one leather' in t for t in rows)
 finally:n.step(w,'quit')
def again(w,src):
 start(w,src)
 try:
  orig=profile(src);check_result(orig,2490,True);assert save(w,'held')==orig
  n.step(w,'tap D;wait 0.41');watch(w);game(w);capture(w,'crossing');cur=save(w,'stood')
  assert cur[:3]==(2500,'Overworld.10.11.0',(62,2)) and cur[3]==orig[3],cur
  pack(w);print([v for v in inventory_rows(w) if any(x in v for x in ['timber','offcut','hatchet'])]);capture(w,'supplies')
 finally:n.step(w,'quit')
def hot(w):
 start(w,'aflame')
 try:
  rows=look(w,'D','fire')
  if 'overturned cart' in rows:n.pick(w,rows,'overturned cart');rows=n.snap(w,'hot-target')
  print('HOT',rows,flush=True)
  assert 'cook [raw meat x1]' in rows
  t=focus(w,rows,'dismantle for timber','blocked');assert 'burning' in t
  game(w);assert not inspect_tool(w);assert save(w,'still-lit')==profile('aflame')
 finally:n.step(w,'quit')
if __name__=='__main__':
 chop('both','intact',True,True)
 again('kept','both-after')
 chop('wood','intact')
 chop('older','old-cart',via=True)
 hot('burning')
 chop('doused','cooled')
 before('landing','post-near','Numpad1')
