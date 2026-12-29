from court import *
from helpers import open_food
w='pad-final'
start(w,'pads-in-satchel'); open_food(w,'field satchel')
n.cmd(r/'play.py','pick',w,'Expand contents')
rows=next(l for l in state(w).splitlines() if l.startswith('rows:'))
assert 'knitmoss pad' in rows,rows
n.step(w,'tap Down;tap Enter;wait 0.3')
rows=n.snap(w,'actions-from-satchel');print('pad actions',rows[-60:],flush=True)
assert 'Apply one knitmoss pad (one action)' in rows
capture(w,'apply-one-pad')
n.step(w,'tap Enter;wait 0.7')
print('applied',state(w).splitlines()[:2],re.search(r'zone=.*',state(w)).group(),flush=True)
assert 'input=InventoryOpen' in state(w)
capture(w,'one-left-in-pack')
close(w);a=summary(w,'pad-final-used');ids=(r/'pad-wound'/'fixture-ids').read_text().split()
def verify(a):
 f=a['field_ref'];ptr=next(k for k,(i,bp,b) in a['entries'].items() if i==ids[0] and bp=='FieldSatchel' and f(b,'InInventory')==a['pid'])
 item=next(b for i,bp,b in a['entries'].values() if i==ids[1] and bp=='KnitmossPad')
 assert f(item,'InInventory')==ptr and f(item,'StackCount')==1
 return (a['metadata']['Turn'],a['metadata']['HPSummary'],sum((f(b,'StackCount') or 1) for _,bp,b in a['entries'].values() if bp=='TonicFlask' and f(b,'InInventory')==a['pid']))
v=verify(a);before=read(r/'pads-in-satchel');f=before['field_ref']
assert v[0]-before['metadata']['Turn']==10 and int(v[1].split('/')[0])>11
assert v[2]==sum((f(b,'StackCount') or 1) for _,bp,b in before['entries'].values() if bp=='TonicFlask' and f(b,'InInventory')==before['pid'])
n.step(w,'quit');start('pad-final-continue','pad-final-used')
a=summary('pad-final-continue','pad-final-reloaded');assert verify(a)==v
print('after use and fresh Continue',v,'satchel and pad IDs',ids,flush=True);n.step('pad-final-continue','quit')
