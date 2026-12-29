from browse import *
def desc(w,term):
 pack(w);select(w,term)
 n.cmd(r/'play.py','pick',w,'Examine')
 lines=n.snap(w,'flask-description');print('description',lines,flush=True)
 capture(w,'water-instructions');game(w)
def sip(w,term):
 pack(w);select(w,term)
 m=next(x for x in state(w).splitlines() if x.startswith('item menu'))
 print(m[:190],flush=True)
 row=next(x for x in m.split(': ',1)[1].split(' | ') if x.lower().startswith('drink water') and 'unavailable' not in x)
 capture(w,'drink-option');n.cmd(r/'play.py','pick',w,row);game(w)
def saved(a,i):
 f=a['field_ref']; own=a['pid'];body=a['player'];thirst=body.find(b'ParchedEffect')
 m=next(b for j,bp,b in a['entries'].values() if j==i)
 c=m.index(a['string']('LiquidId'))+len(a['string']('LiquidId'));assert m[c]==1
 return [a['metadata']['Turn'],f(m,'Volume'),m[c+2:c+2+m[c+1]].decode(),f(body[thirst:],'Stacks') if thirst>=0 else 0,f(m,'InInventory')==own]
def run(w,src,term,i):
 start(w,src)
 try:
  a=saved(read(r/src),i);desc(w,term);sip(w,term);b=saved(snap_save(w,w+'-sipped'),i)
  print('one sip',a,b,flush=True);assert b==[a[0]+10,a[1]-1,'water' if a[1]>1 else '',max(0,a[3]-1),True],(a,b)
  capture(w,'after-sip')
 finally:n.step(w,'quit')
 start(w+'-resume',w+'-sipped')
 try:
  actual=saved(snap_save(w+'-resume',w+'-continued'),i);print('Continue',actual,flush=True);assert actual==b
 finally:n.step(w+'-resume','quit')
if __name__=='__main__':
 if sys.argv[1]=='sill': run('drink-in-sill','../PackedLoanReturns20261214/bought-satchel','liquid flask','52936')
 else: run('drink-at-wellmeet','wellmeet-water','tonic flask','14837')
