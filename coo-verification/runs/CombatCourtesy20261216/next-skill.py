from reply import *
from field import read
low='../CombatDamage20261216/low-foe-after1'
def check(w,src,num,key):
 with session(w,src) as j:
  a=state(w);(r/w/'initial.txt').write_text(a)
  t=act(w,'tap Digit'+num,'choose')
  assert mode(t)=='AwaitingDirection'
  print(w,'aim',place(t),[l for l in t.splitlines() if l.startswith(('log: ','UI GameplayHotbarLedger'))][-2:],flush=True)
  assert place(t)==place(a)
  cancel=act(w,'tap Escape','cancel')
  assert mode(cancel)=='Normal' and place(cancel)==place(a) and watch(cancel)==watch(a) and packline(cancel)==packline(a)
  if key is None:return
  u=act(w,'tap Digit'+num+';wait .21;watch;tap '+key+';wait 1.18','end')
  print('use',w,place(u),mode(u),watch(u),brief(u)[-10:],flush=True)
  print('hotbar',[l for l in u.splitlines() if l.startswith('UI GameplayHotbarLedger')],flush=True)
  if mode(u)=='Normal':n.archive(w,w+'-save')
 if mode(u)=='Normal':
  with session(w+'-again',w+'-save') as j:
   b=state(j);(r/j/'continued.txt').write_text(b)
   assert place(b)==place(u) and packline(b)==packline(u)
   print('continue',place(b),[l for l in b.splitlines() if l.startswith('UI GameplayHotbarLedger')],flush=True)
check('next-wet',near,'1','Numpad3')
check('next-bleeding',low,'1','Numpad9')
check('next-injured',near,'2','Numpad2')
