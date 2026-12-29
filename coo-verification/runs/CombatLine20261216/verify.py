from recovery import *
def compare(w):
 start(w,src)
 try:
  assert 'BleedingEffect' in state(w) and 'tick=3610 ' in state(w)
  pack(w);select(w,'healing tonic');choose(w,'drink');n.step(w,'tap Enter;wait 0.77')
  summarize(w,'menu')
  assert 'input=InventoryOpen' in state(w) and 'tick=3620 ' in state(w)
  game(w);st=shot(w,'','recovery')
  bleeding='BleedingEffect' in st
  print('continued bleeding?',w,bleeding,flush=True)
  n.archive(w,w+'-paid');rec=proof(w+'-paid')
  assert sorted((b,n) for _,b,n,_ in rec[5] if b in ('HealingTonic','TonicFlask'))==[('HealingTonic',1),('TonicFlask',1)]
  assert rec[1]==3620
  return not bleeding
 finally:n.step(w,'quit')
def plain(w):
 start(w,src)
 try:
  assert 'BleedingEffect' in state(w)
  for k,key in enumerate(['W','W','W','W','W','W','W','W']):
   n.step(w,'tap '+key+';wait 0.32')
   if 'BleedingEffect' not in state(w) or 'hp=0 ' in state(w):break
  shot(w,'','walking');summarize(w,'fled')
  if 'hp=0 ' not in state(w):n.archive(w,w+'-paid')
 finally:n.step(w,'quit')
if __name__=='__main__':
 first=None;remains=None
 for i in range(1,6):
  w='dose-'+str(i)
  if compare(w):first=w;break
  if not remains:remains=w
 print('first recovery',first,'still bleeding',remains,flush=True)
 if first:reload(first+'-again',first+'-paid')
 if remains:reload(remains+'-again',remains+'-paid')
 if not first:plain('retreat')
