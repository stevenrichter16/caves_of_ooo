from counter import *
from helpers import open_food
def heal(w):
 close(w);open_food(w,'healing tonic');n.cmd(r/'play.py','pick',w,'drink');close(w);log(w)
def hp(w):
 return int(re.search(r' hp=(\d+)',state(w)).group(1))
def foes(a):
 return [(i,c,b) for i,c,b in entities(a,None) if b in ('DuneLurker','BrittleHound') and any('concern.lastcounter.retreat'.encode() in data or b'lastcounter.retreat' in data for v,(ident,_,data) in a['entries'].items() if ident==i)]
dirs={(-1,0):'A',(1,0):'D',(0,-1):'W',(0,1):'S',(-1,-1):'Numpad7',(-1,1):'Numpad1',(1,-1):'Numpad9',(1,1):'Numpad3'}
def combat(w,base):
 for t in range(65):
  if not hp(w):log(w);return False
  n.step(w,'tap F5;wait 0.18');a=read(n.cur);q=a['cells'][a['pid']];items=foes(a)
  if t==0:print('quest foes',items,flush=True);assert len(items)>0
  if not items:n.archive(w,base+'-cleared');return True
  shadows={(a['field_ref'](raw,'MarkX'),a['field_ref'](raw,'MarkY')) for k,(ent,bp,raw) in a['entries'].items() if k in a['cells'] and bp=='SkySari' and (a['field_ref'](raw,'Countdown') or 0)>0}
  if q in shadows:
   blocked=set(shadows)
   for k,(ident,bp,raw) in a['entries'].items():
    c=a['cells'].get(k);token=a['string']('Solid');pos=raw.find(token)
    if c and (pos>=0 and raw[pos+len(token)]==1 or bp in ('DeepWater','Water','ShallowWater','MirePool') or a['string']('Brain') in raw):blocked.add(c)
   candidates=[(v,(q[0]+dx,q[1]+dy)) for (dx,dy),v in dirs.items() if (q[0]+dx,q[1]+dy) not in blocked and 0<q[0]+dx<79 and 0<q[1]+dy<24]
   if candidates:
    key,nextpos=max(candidates,key=lambda option:sum(min(3,max(abs(option[1][0]-m[1][0]),abs(option[1][1]-m[1][1]))) for m in items))
    n.step(w,'tap '+key+';wait 0.18');print('sidestep',q,nextpos,flush=True);continue
  h=hp(w)
  ready=any(bp=='HealingTonic' and a['field_ref'](raw,'InInventory')==a['pid'] for i,bp,raw in a['entries'].values())
  if h<=18 and ready:
   heal(w);continue
  i,(x,y),bp=min(items,key=lambda v:(max(abs(v[1][0]-q[0]),abs(v[1][1]-q[1])),v[2]!='BrittleHound'))
  dx=x-q[0];dy=y-q[1];dist=max(abs(dx),abs(dy));d=dirs[((dx>0)-(dx<0),(dy>0)-(dy<0))]
  arc=any('Arc Bolt' in l and '[4] Arc Bolt   ·   READY' in l for l in state(w).splitlines() if l.startswith('UI '))
  if dist<=5 and (dx==0 or dy==0 or abs(dx)==abs(dy)) and arc:n.step(w,'tap Digit4;wait 0.1;tap '+d+';wait 0.15')
  else:n.step(w,'tap '+d+';wait 0.13')
  print(t,bp,dist,h,state(w).splitlines()[1],flush=True)
 raise RuntimeError('fight did not resolve')
if __name__=='__main__':print(combat(sys.argv[1],sys.argv[2]))
