from trapwalk import *
def readcatch(src):
 a=read(r/src);f=a['field_ref'];p=a['pid']
 net=next(b for i,bp,b in a['entries'].values() if i=='71547' and bp=='CampFishTrap' and f(b,'InInventory')==p)
 pond=next(b for k,(i,bp,b) in a['entries'].items() if k in a['cells'] and i=='58374')
 fish=[(i,bp,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if f(b,'InInventory')==p and bp in ['LakePerch','CutlassPerch']]
 state=(a['metadata']['Turn'],a['metadata']['HPSummary'],a['cells'][p],f(net,'Held'),f(net,'LastTick'),f(net,'Progress'),f(pond,'Available'),f(pond,'LastTick'),fish)
 print('paid catch',src,state,flush=True);return state
def land(w,save='take-b-held'):
 start(w,save)
 try:
  old=readcatch(save)
  for cancel in [True,False]:
   pack(w);select(w,'mended fish trap');print(itemopts(w),flush=True)
   choose(w,'take 1')
   if cancel:
    capturetext(w,'offer');game(w);n.archive(w,w+'-back');assert readcatch(w+'-back')==old
   else:
    n.step(w,'tap Enter;wait 0.45');log(w);game(w)
    if 'hp=0 ' in state(w):return False
    n.archive(w,w+'-paid');after=readcatch(w+'-paid')
    assert after[0]==old[0]+10 and after[3]==0 and after[4:8]==old[4:8] and len(after[8])==1 and after[8][0][1:] == ('LakePerch',1)
 finally:n.step(w,'quit')
 w2=w+'-continue';start(w2,w+'-paid')
 try:
  n.archive(w2,w+'-kept');assert readcatch(w+'-kept')==after
  pack(w2);print('after', [x for x in inventory_rows(w2) if 'trap' in x.lower() or 'perch' in x.lower()],flush=True)
  select(w2,'mended fish trap');print('empty',itemopts(w2),flush=True);assert not any('take ' in t for t in itemopts(w2));capturetext(w2,'empty');game(w2)
  pack(w2);select(w2,'lake perch');capturetext(w2,'perch');print('meal',itemopts(w2)[:10])
 finally:n.step(w2,'quit')
 return True
if __name__=='__main__':
 for w in ['land','land-b','land-c']:
  if land(w):break
