from tactics import *
from attrition import nearby
from collections import deque
from settle import *
w='delivery-return'
def route(a,q,t):
 wall=set()
 for k,(ident,bp,raw) in a['entries'].items():
  c=a['cells'].get(k);tok=a['string']('Solid');i=raw.find(tok)
  if c and k!=a['pid'] and (i>=0 and raw[i+len(tok)]==1 or 'wall' in bp.lower() or bp in ('MirePool','DeepWater','Structure','Cactus')):wall.add(c)
 work=deque([(q,[])]);seen={q}
 while work:
  p,path=work.popleft()
  if max(abs(p[0]-t[0]),abs(p[1]-t[1]))<=1:return path
  for (dx,dy),key in dirs.items():
   v=(p[0]+dx,p[1]+dy)
   if v in wall or v in seen or not (0<v[0]<79 and 0<v[1]<24):continue
   if dx and dy and (p[0]+dx,p[1]) in wall and (p[0],p[1]+dy) in wall:continue
   seen.add(v);work.append((v,path+[(key,v)]))
 return []
def safe_approach(w):
 for j in range(75):
  if state(w).startswith('input=AnnouncementOpen'):n.step(w,'tap Enter;wait 0.25')
  if hp(w)<=0:raise RuntimeError('fell')
  n.step(w,'tap F5;wait 0.17');a=read(n.cur);q=a['cells'][a['pid']];i,t,b=entities(a,'SaccharineEnvoy')[0];path=route(a,q,t);d=max(abs(q[0]-t[0]),abs(q[1]-t[1]))
  if d<=1:print('arrived',q,hp(w),flush=True);return
  targets=nearby(a);bird=next((s for s in targets if s[1]=='SkySari'),None);closefoe=next((s for s in targets if s[4]==1),None)
  avail={b for i,b,raw in a['entries'].values() if a['field_ref'](raw,'InInventory')==a['pid']}
  if bird and bird[4]<=8 and bird[4]>=3 and 'SleepGasGrenade' in avail:
   lob(w,'sleep gas grenade',bird[2],bird[3]);continue
  # Allow sleeping wildlife to stay asleep. Deal with an immediate awake threat.
  if closefoe:
   s=closefoe;raw=next(bd for i,b,bd in a['entries'].values() if i==s[0]);sleep=b'GasAsleepEffect' in raw or b'GasSleepEffect' in raw
   if not sleep:
    key=dirs[(s[2],s[3])];st=state(w)
    act='Digit2' if '| 2 | Ready |' in st else 'Digit4' if '| 4 | Ready |' in st else None
    n.step(w,('tap '+act+';' if act else '')+'tap '+key+';wait 0.15');print('defend',s[1],s[5],hp(w),flush=True);continue
  if not path:raise RuntimeError(('no path',q,t))
  n.step(w,';'.join('tap '+k for k,v in path[:1 if targets else 3])+';wait 0.12');print('walk',q,hp(w),flush=True)
 raise RuntimeError('path')
if __name__=='__main__':
 safe_approach(w);n.archive(w,'envoy-after-road');claim(w)
