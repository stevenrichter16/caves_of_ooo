from reply import *
from field import capture
def check(w,old):
 with session(w,near) as j:
  a=state(w);assert 'tick=3610 hp=18' in a
  menu=act(w,'tap M','list')
  assert mode(menu)=='AbilityManagerOpen'
  for i,name in enumerate(('flurry','shank')):
   key=('tap Down;wait .25;' if i else '')+'tap D;wait .35'
   shown=act(w,key,name)
   print('read',name,mode(shown),[z[:580] for z in shown.splitlines() if z.startswith(('UI ','reader','popup'))][:5],flush=True)
   capture(w,name)
   assert place(shown)==place(a) and packline(shown)==packline(a) and watch(shown)==watch(a)
   close=act(w,'tap Escape','return-'+name)
   assert mode(close)=='AbilityManagerOpen' and place(close)==place(a),close[:165]
  end=act(w,'tap Escape','close')
  assert mode(end)=='Normal' and place(end)==place(a)
  if old:return
  t=act(w,'tap Digit2;wait .25;tap Escape','cancel')
  assert mode(t)=='Normal' and place(t)==place(a)
  result=act(w,'tap Digit2;wait .22;watch;tap Numpad2;wait 1.13','end')
  print('result',brief(result)[-10:],flush=True)
  if mode(result)!='Normal':return
  assert 'tick=3620' in result and 'CD34' in result
  n.archive(w,w+'-save')
 with session(w+'-again',w+'-save') as j:
  b=state(j);assert place(b)==place(result) and packline(b)==packline(result) and 'CD34' in b
  f=act(j,'tap M;wait .3;tap D;wait .3','after')
  capture(j,'after')
  print('continued',place(f),[z[:500] for z in f.splitlines() if z.startswith('UI ')][:3],flush=True)
  assert place(f)==place(b)
if __name__=='__main__':check(sys.argv[1],sys.argv[1]=='before-read')
