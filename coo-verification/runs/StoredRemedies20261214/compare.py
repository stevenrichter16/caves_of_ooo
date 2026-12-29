from baseline import *
def condition(w):
 ss=state(w)
 effects=next(l for l in ss.splitlines() if l.startswith('effects='))
 where=next(l for l in ss.splitlines() if l.startswith('zone='))
 print(w,where,effects,flush=True)
 return effects
def receipt(src,spent):
 a=read(r/src);f=a['field_ref'];pid=a['pid'];es=a['entries'];slots={i:(k,bp,b) for k,(i,bp,b) in es.items()}
 bk,bp,bag=slots['23321'];assert bp=='FieldSatchel' and f(bag,'InInventory')==pid
 assert f(slots['23322'][2],'InInventory')==bk and f(slots['23322'][2],'StackCount')==2
 if spent:assert '23316' not in slots
 else:assert f(slots['23316'][2],'InInventory')==bk
 res=(a['metadata']['Turn'],a['metadata']['HPSummary'],a['cells'][pid],f(a['player'],'Drams'),sum(f(b,'StackCount') or 1 for _,bp,b in es.values() if bp=='TonicFlask' and f(b,'InInventory')==pid))
 print(src,'paid' if spent else 'unspent',res,flush=True);return res
def trial(w,direct):
 start(w,'poison-and-bag');assert 'PoisonedByGasEffect 9' in condition(w)
 child(w)
 row=n.snap(w,'action');assert 'Apply one sumpsieve pad (one action)' in row and 'Clears ordinary poison and lingering gas poisoning.' in row,row
 if direct:
  capture(w,'pad-offer');n.step(w,'tap Enter;wait 0.5')
 else:
  assert 'Take to pack' in row;n.step(w,'tap Down;tap Enter;wait .25;tap Escape;wait .20')
  select(w,'sumpsieve pad')
  menu=next(l for l in state(w).splitlines() if l.startswith('item menu ')); print('loose menu',menu,flush=True)
  n.cmd(r/'play.py','pick',w,'apply')
 assert 'input=InventoryOpen' in state(w),state(w)[:200];assert 'PoisonedByGasEffect' not in condition(w)
 game(w);condition(w);n.archive(w,w+'-result');n.step(w,'quit');return receipt(w+'-result',True)
def verify():
 before=receipt('poison-and-bag',False);l=trial('loose',False);s=trial('stored',True);assert s==l and before[0]+10==s[0] and before[1:]==s[1:]
 w='continued';start(w,'stored-result');e=condition(w);assert 'PoisonedByGasEffect' not in e and 'CharredEffect' in e
 n.archive(w,'stored-reloaded');assert receipt('stored-reloaded',True)==s;n.step(w,'quit')
if __name__=='__main__':verify()
