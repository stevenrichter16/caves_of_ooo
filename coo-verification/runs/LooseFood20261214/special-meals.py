from browse import *

def status(src):
 a=read(src);f=a['field_ref'];body=a['player'];p=a['pid']
 return dict(tick=a['metadata']['Turn'],hp=a['metadata']['HPSummary'],cell=a['cells'][p],
     food=[(i,bp,a['cells'].get(k),f(b,'InInventory')==p) for k,(i,bp,b) in a['entries'].items() if i in ('9284','9285','12403')],
     bleeding=b'BleedingEffect' in body,parched=b'ParchedEffect' in body,prepared=b'PreparedMealEffect' in body,
     bottles=sorted((i,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if bp=='TonicFlask' and f(b,'InInventory')==p),
     carried=sorted((i,bp,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if f(b,'InInventory')==p))
def report(w,src):
 n.archive(w,src);val=status(r/src)
 print(src,{k:v for k,v in val.items() if k!='carried'},flush=True);return val
def run(name,src,which,needle):
 w=name;start(w,src)
 try:
  if name.startswith('cooked'):
   pack(w);select(w,'cooked meat');print('cooked options',next(t for t in state(w).splitlines() if t.startswith('item menu')),flush=True)
   n.cmd(r/'play.py','pick',w,'Drop');game(w)
  b=report(w,w+'-before');d=approach(w,which);q=n.cm(w,d,'try-meal');print(q,flush=True)
  if q[0].lower().startswith('a pile') or needle not in q[0].lower():
   n.pick(w,q,'everything here');q=n.snap(w,'objects');n.pick(w,q,needle);q=n.snap(w,'food')
  assert needle in q[0].lower() and 'eat one here' in q,q
  capture(w,'food-menu');n.pick(w,q,'eat one here');game(w);log(w)
  t=report(w,w+'-after');capture(w,'after-food')
  assert t['cell']==b['cell'] and t['carried']==b['carried'] and t['tick']==b['tick']+10
  assert any(x[0]==which for x in b['food']) and t['food']==[x for x in b['food'] if x[0]!=which],(b,t)
  if which=='9285':assert b['bleeding'] and not t['bleeding'] and t['parched'] and int(t['hp'].split('/')[0])>16,t
  if which=='9284':assert b['parched'] and t['parched'] and t['bottles']==b['bottles'],t
  if which=='12403':assert t['prepared'],t
 finally:n.step(w,'quit')
 w2=w+'-reload';start(w2,w+'-after')
 try:assert report(w2,w+'-continued')==t
 finally:n.step(w2,'quit')
if __name__=='__main__':
 jobs={'wrapped':('supplied','9285','wrapped field meal'),'morsel':('supplied','9284','mending morsel'),'cooked':('../BurningCartCooking20261127/archives/Cooked','12403','cooked meat')}
 for k in sys.argv[1:] or list(jobs):run(k,*jobs[k.split('-')[0]])
