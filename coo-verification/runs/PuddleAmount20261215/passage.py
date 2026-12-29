from vine import *
base='reach-beside'
term='cut back vine wall east'
def run(w,mode,src=base):
 start(w,src)
 try:
  if mode in ('world','cancel'):
   rows=look(w,'D','east')
   assert any(term in t.lower() for t in rows),rows
   assert any('break' in t.lower() for t in rows)
   capture(w,'east-choice')
   if mode=='world':n.pick(w,rows,term)
   else: game(w)
  elif mode in ('pack','finish'):
   pack(w);select(w,'hatchet');print('tool',itemopts(w),flush=True)
   choose(w,term);print('pick',capturetext(w,'pack-choice')[-290:],flush=True)
   n.step(w,'tap Enter;wait 0.32')
  elif mode=='through':
   rows=look(w,'D','after')
   assert not any(term in t.lower() for t in rows)
   game(w);n.step(w,'tap D;wait 0.33');watch(w)
   assert 'at=58,17 ' in state(w)
   capture(w,'through')
  watch(w);game(w)
  if mode in ('world','finish'):
   n.step(w,'tap F2;wait 0.23');print('feedback',capturetext(w,'outcome')[-450:]);game(w)
  n.archive(w,w+'-saved');p,local,held=check(w+'-saved')
  assert p[:3]=={'cancel':(3470,(57,17),'40/40'),'pack':(3480,(57,17),'40/40'),'world':(3480,(57,17),'40/40'),'finish':(3490,(57,17),'40/40'),'through':(3500,(58,17),'40/40')}[mode]
  expected=14 if mode=='cancel' else 7 if mode in ('pack','world') else None
  assert [hp for i,bp,xy,hp,fire in local if i=='10296']==([]if expected==None else [expected])
  assert [hp for i,bp,xy,hp,fire in local if i in ('10301','10307')]==[14,14]
  assert set(i for i,*_ in local if i not in ('10296','2716'))==set(['9597','9598','10301','10307'])
  assert sorted(held)==sorted(check(base)[2])
 finally:n.step(w,'quit')
if __name__=='__main__':run(*sys.argv[1:])
