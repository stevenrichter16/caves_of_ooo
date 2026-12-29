from states import *
def ground(w,d,label):
 rows=n.cm(w,d,label);print(w,label,rows[:31],flush=True);return rows
def keep(w,label):
 game(w);n.archive(w,w+'-'+label)
 return stock(w+'-'+label)
def use(w,src,d,action,kind,bag=False):
 print('PLAY',w,flush=True)
 before=stock(src)
 start(w,src)
 try:
  rows=ground(w,d,'check')
  assert any(action in v for v in rows),action
  if src=='film':
   for phrase in ['electrify ground','freeze wet ground','wick brine','spread brine']:
    assert phrase in ' '.join(rows)
  elif src==sill:assert 'spread oil' in ' '.join(rows)
  row(w,rows,action,'preview')
  if bag:
   game(w);assert keep(w,'back')==before
   pack(w);select(w,'prismreed pith');choose(w,action)
   print(capturetext(w,'pith')[-386:],flush=True)
   n.step(w,'tap Enter;wait 0.31')
  else:n.pick(w,rows,action)
  game(w);log(w);after=keep(w,'paid')
  old={k:(i,c) for i,k,c in before[-1]};new={k:(i,c) for i,k,c in after[-1]}
  i,c=old[kind];old[kind]=(i,c-1)
  assert old==new and after[0]==before[0]+10
  rows=ground(w,d,'result');capturetext(w,'effect');game(w)
  if kind=='PrismreedPith':
   assert not any(action in v for v in rows)
   if src==sill:assert not any('slippery' in v for v in rows)
  if kind=='FrostLichen':assert 'ice' in ' '.join(rows).lower()
 finally:n.step(w,'quit')
 f=w+'-fresh';start(f,w+'-paid')
 try:
  assert keep(f,'kept')==after
  rows=ground(f,d,'check');game(f)
  if kind=='PrismreedPith':
   assert not any(action in v for v in rows)
   if src==sill:
    n.step(f,'tap A;wait 0.32');log(f);finish=keep(f,'across')
    assert finish[1]==(30,19) and finish[-1]==after[-1]
  if kind=='FrostLichen':assert 'ice' in ' '.join(rows).lower()
 finally:n.step(f,'quit')
if __name__=='__main__':
 use('path',sill,'A','wick oil','PrismreedPith')
 use('sack',sill,'A','wick oil','PrismreedPith',True)
 use('frost','film','W','freeze wet ground','FrostLichen')
 use('clean','film','W','wick brine','PrismreedPith')
 use('spark','film','W','electrify ground','SparkRoot')
