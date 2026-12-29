from tactics import *
from outfit import travel
from readfield import show
import struct
def nearby(a):
 q=a['cells'][a['pid']];enemies={i for i,c,b in foes(a)}
 rows=[]
 for k,(i,b,raw) in a['entries'].items():
  if k not in a['cells'] or b not in ['SkySari','SariSnake','DuneLurker','BrittleHound','GlassScorpion','BrassHusk']:continue
  x,y=a['cells'][k];dx,dy=x-q[0],y-q[1];d=max(abs(dx),abs(dy))
  if d>9 and i not in enemies:continue
  tok=a['string']('Hitpoints')*2;t=raw.find(tok);h=struct.unpack_from('<i',raw,t+len(tok)+2)[0]
  rows.append((i,b,dx,dy,d,h,i in enemies))
 return rows
def ready(w,key,ds):
 return ('| '+str(key)+' | Ready |') in ds
def move(w,act):n.step(w,act+';wait 0.15')
def round(w,it):
 if state(w).startswith('input=AnnouncementOpen'):
  capture(w,'earned-level');n.step(w,'tap Enter;wait 0.25')
 if not state(w).startswith('input=Normal'):
  print('interrupted',state(w).splitlines()[0],flush=True);return 'check menu'
 n.step(w,'tap F5;wait 0.17');a=read(n.cur);q=a['cells'][a['pid']];targets=nearby(a);left=foes(a)
 if not left:n.archive(w,'eastern-cleared');return 'done'
 h=hp(w);s=state(w);p=a['pid'];avail={b for i,b,raw in a['entries'].values() if a['field_ref'](raw,'InInventory')==p};shadows={(a['field_ref'](raw,'MarkX'),a['field_ref'](raw,'MarkY')) for k,(i,b,raw) in a['entries'].items() if k in a['cells'] and b=='SkySari' and (a['field_ref'](raw,'Countdown') or 0)>0}
 print(it,q,h,[(b,dx,dy,hp) for i,b,dx,dy,d,hp,j in targets if d<=4],len(left),flush=True)
 if q in shadows:
  # The player can see the shadow. Leave the square before using another item.
  occupied={c for i,c,b in entities(a,None) if b in ('SkySari','SariSnake','DuneLurker','BrittleHound','GlassScorpion','BrassHusk','StoneWall','Cactus','Door','MirePool')}
  options=[(d,k) for d,k in dirs.items() if (q[0]+d[0],q[1]+d[1]) not in occupied and 1<q[0]+d[0]<78 and 1<q[1]+d[1]<23]
  if options:
   d,key=max(options,key=lambda o:sum(min(4,max(abs(t[2]-o[0][0]),abs(t[3]-o[0][1]))) for t in targets if t[4]<=5));move(w,'tap '+key);return
 if h<=24 and 'HealingTonic' in avail:heal(w);return
 if h<=10:return 'retreat'
 adj=[t for t in targets if t[4]==1]
 line=[t for t in targets if t[4]<=5 and (not t[2] or not t[3] or abs(t[2])==abs(t[3]))]
 priority=lambda t:(t[5]>13,t[1]!='SkySari',t[5],not t[6])
 if adj:
  target=min(adj,key=priority);i,b,dx,dy,d,hh,j=target
  key=dirs[(dx,dy)]
  act='Digit2' if ready(w,2,s) and hh>=13 else 'Digit4' if ready(w,4,s) else 'Digit1' if ready(w,1,s) else None
  move(w,('tap '+act+';' if act else '')+'tap '+key);return
 if line and ready(w,4,s):
  t=min(line,key=priority);move(w,'tap Digit4;tap '+dirs[((t[2]>0)-(t[2]<0),(t[3]>0)-(t[3]<0))]);return
 t=min([v for v in targets if v[6]],key=lambda t:t[4]);move(w,'tap '+dirs[((t[2]>0)-(t[2]<0),(t[3]>0)-(t[3]<0))])
def go(w):
 for i in range(40):
  if hp(w)<=0:print('fallen',flush=True);break
  out=round(w,i)
  if out:print(out,flush=True);break
if __name__=='__main__':go(sys.argv[1])
