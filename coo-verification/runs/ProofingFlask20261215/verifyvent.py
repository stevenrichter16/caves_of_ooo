from vents import *
def detail(loc):
 a=read(r/loc);f=a['field_ref'];v={}
 for t,(i,bp,b) in a['entries'].items():
  if i in ('2105','2106'):v[i]=(f(b,'Available'),f(b,'Capacity'),f(b,'LastTick'))
  if f(b,'InInventory')==a['pid'] and bp=='LiquidFlask':v[i]=f(b,'Volume')
 z=(a['metadata']['Turn'],a['cells'][a['pid']],v);print('state',loc,z,flush=True);return z
def save(w,k):
 n.archive(w,w+'-'+k);return detail(w+'-'+k)
def carried(w):
 pack(w);select(w,'steam condenser');a=itemopts(w)
 print('pack choices',len(a),a[:3],a[-6:],flush=True)
 assert len([s for s in a if 'condense 1 water' in s])==12 and len(set(a))==len(a)
 assert len([s for s in a if 'Garden water' in s])==1
 choose(w,'Garden water');t=capturetext(w,'garden');print('selected',t[-401:],flush=True)
def vent(w,side,index):
 d={'south':'S','southwest':'Numpad1'}[side]
 rows=n.cm(w,d,'steam'+index);print(side,rows[:15],flush=True)
 assert 'condense water (12)' in ' '.join(rows)
 n.pick(w,rows,'condense water');choices=n.snap(w,'names'+index)
 assert len([v for v in choices if 'Garden water' in v])==1
 row(w,choices,'Garden water','choose'+index)
def trip(w,side,src='trial-opening'):
 start(w,src)
 try:
  a=detail(src)
  if side=='pack':carried(w)
  else:vent(w,side,'-free')
  game(w);assert save(w,'back')==a
  if side=='pack':carried(w)
  else:vent(w,side,'-select')
  n.step(w,'tap Enter;wait 0.34');game(w);watch(w);b=save(w,'caught')
  assert b[0]==3640 and b[2]['2105'][:2]==(3,4) and b[2]['2106']==(None,None,None),b
  assert b[2]['2734']==1 and b[2]['2735']==0
  assert all(a[2][k]==v for k,v in b[2].items() if k not in ('2734','2105'))
 finally:n.step(w,'quit')
def again(w,src):
 start(w,src)
 try:
  assert save(w,'kept')==detail(src)
  carried(w);game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 import traceback
 for side in ('south','southwest','pack'):
  try:trip('earn-'+side,side)
  except Exception:traceback.print_exc()
 if (r/'earn-pack-caught').is_dir():again('continued','earn-pack-caught')
