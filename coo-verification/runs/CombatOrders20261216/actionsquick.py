from quick import *
from field import read
def peek(name):
 a=read(r/name);f=a['field_ref']; p=a['pid']
 rows=sorted((i,bp,f(b,'StackCount') or 1, f(b,'Volume'), f(b,'InInventory')==p, a['cells'].get(k)) for k,(i,bp,b) in a['entries'].items() if bp in ('HealingTonic','LiquidFlask','TonicFlask') and (f(b,'InInventory')==p or a['cells'].get(k) in [(59,9),(59,10),(60,10)]))
 print(name,a['metadata']['Turn'],rows,flush=True)
 return rows
def startpick(w,flask):
 a=state(w)
 menu=act(w,'padmod RightShoulder','list')
 assert mode(menu)=='ControllerMenu'
 if flask:capture(w,'menu')
 b=act(w,('pad DpadDown;' if flask else '')+'pad South;wait .24;pad DpadDown;wait .20;pad DpadRight','aim',True)
 assert 'cursor=ThrowTarget 60,10' in b and 'southeast | HP 14/14 | Soaked' in b
 assert (('11/12 water' in b.split('aim=')[0]) if flask else ('healing tonic' in b.split('aim=')[0]))
 assert place(a)==place(b) and packline(a)==packline(b)
 return a
def cancel(w):
 with session(w,near) as w:
  a=startpick(w,True)
  c=act(w,'pad East','return')
  capture(w,'back')
  assert mode(c)=='ControllerMenu' and '11/12 water' in c
  assert place(a)==place(c) and packline(a)==packline(c) and watch(a)==watch(c)
  b=act(w,'pad South','retry')
  assert mode(b)=='ThrowTargeting' and '11/12 water' in b.split('aim=')[0]
  d=act(w,'pad East;wait .21;pad East','play')
  assert mode(d)=='Normal' and place(d)==place(a) and packline(d)==packline(a) and watch(d)==watch(a)
  n.archive(w,w+'-save')
 assert peek(near)==peek(w+'-save')
def throw(w,flask):
 with session(w,near) as w:
  a=startpick(w,flask)
  c=act(w,'watch;pad South;wait 1.26','after',True)
  print('outcome',watch(c),brief(c)[-9:],packline(c)[:155],flush=True)
  assert mode(c)=='Normal'
  n.archive(w,w+'-save')
 peek(w+'-save')
 with session(w+'-back',w+'-save') as j:
  e=state(j);print('continued',place(e),watch(e),packline(e)[:150],flush=True)
  assert place(e)==place(c) and packline(e)==packline(c)
  n.archive(j,w+'-saved-again')
  z=act(j,'tap L;tap Numpad3','look',flask)
  m=act(j,'tap Escape;wait .21;tap C;tap Numpad3','context')
  print('actions',[l[:350] for l in m.splitlines() if 'menu' in l][:3],flush=True)
 assert peek(w+'-save')==peek(w+'-saved-again')
if __name__=='__main__':
 prefix=sys.argv[1]
 for kind in sys.argv[2:]:
  if kind=='cancel':cancel(prefix+kind)
  elif kind=='pack':packcheck(prefix+kind)
  else:throw(prefix+kind,kind=='flask')
