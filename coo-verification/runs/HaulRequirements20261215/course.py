from trail import *
def atwest(w,shot):
 rows=n.cm(w,'A',shot+'-before')
 print('surface',rows,flush=True)
 return rows
def show(w,name):
 capture(w,name)
 s=' '.join((r/w/(name+'.labels.txt')).read_text().split())
 print('screen',name,s[-310:],flush=True)
 return s
def turn(w,option,shot):
 # The world menu initially highlights the first choice. Keyboard navigation only.
 rows=atwest(w,shot)
 offset=next(i for i,l in enumerate(rows) if option in l)
 delta=sum(len(l)==1 and l.isalpha() for l in rows[:offset])-1
 if delta>0:n.step(w,f'rep {delta} Down;wait 0.22')
 return show(w,shot)
def grit(w,src=wet,usePack=True,dry=False,coarse=False):
 start(w,src)
 try:
  pre=facts(src)
  expected='No slip risk now' if dry else 'Slippery ice (3 turns)'
  hint=turn(w,'scatter grit','on-ground')
  assert expected in hint and 'Other hazards remain' in hint,hint[-270:]
  game(w);pack(w);select(w,'coarse grit' if coarse else 'silver sand');choose(w,'scatter grit west')
  view=show(w,'in-pack')
  assert expected in view and 'Other hazards remain' in view,view[-290:]
  game(w);n.archive(w,w+'-cancel');assert pre==facts(w+'-cancel')
  if dry and not coarse:return
  if usePack:
   pack(w);select(w,'silver sand');choose(w,'scatter grit west')
  else:turn(w,'scatter grit','on-ground-again')
  n.step(w,'tap Enter;wait 0.42');log(w);game(w)
  n.archive(w,w+'-paid');paid=facts(w+'-paid')
  assert paid[0]==pre[0]+10 and pre[1]==paid[1] and paid[3]==pre[3] and (sum(i[2] for i in pre[2])-sum(i[2] for i in paid[2])==1)
  rows=atwest(w,'after')
  show(w,'paid')
  assert 'firm footing' in ' '.join(rows)
 finally:n.step(w,'quit')
def resume(w,src):
 start(w,src)
 try:
  before=facts(src)
  rows=atwest(w,'continued');s=show(w,'continued')
  assert 'firm footing' in s and 'ice (2 turns)' in s and 'grit (11 turns)' in s
  game(w);n.archive(w,w+'-saved');assert facts(w+'-saved')==before
  n.step(w,'tap A;wait 0.37');log(w)
  n.archive(w,w+'-on-ice');after=facts(w+'-on-ice')
  assert after[0]==before[0]+10 and after[1]==(46,20) and after[2:]==before[2:]
  rows=n.cm(w,'Period','here');print('stepped',rows,flush=True);show(w,'stepped')
 finally:n.step(w,'quit')
def run():
 import traceback
 for fn,args in [(grit,('bare-ice',edge,True,True)),(grit,('sand-bag',)),(grit,('sand-ground',wet,False)),(resume,('reopen','sand-bag-paid')),(grit,('coarse-ground',coarse,False,True,True))]:
  if fn==resume and not (r/args[1]).exists():continue
  try:fn(*args)
  except Exception:traceback.print_exc()
if __name__=='__main__':run()
