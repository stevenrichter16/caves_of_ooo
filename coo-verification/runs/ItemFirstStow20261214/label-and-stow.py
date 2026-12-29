from browse import *
from outfit import close
w='name-the-chest';start(w,'two-held-boxes')
try:
 pack(w);select(w,'wooden chest');n.cmd(r/'play.py','pick',w,'Label item')
 n.step(w,'tap Right;tap Down;rep 3 Right;tap Down;tap P;tap A;tap N;tap T;tap R;tap Y;tap Enter;tap Enter;wait 0.25')
 close(w);n.archive(w,'named-chest');pack(w);select(w,'dried meat')
 n.cmd(r/'play.py','pick',w,'Stow in carried storage')
 rows=n.snap(w,'choice');print(rows[-14:],flush=True);assert any('pantry' in row and 'Green' in row for row in rows)
 capture(w,'choose-the-pantry');n.step(w,'tap Enter;wait 0.3');close(w);n.archive(w,'pantry-filled')
finally:n.step(w,'quit')
start(w+'-reload','pantry-filled')
try:
 n.archive(w+'-reload','pantry-continued')
 a=read(r/'pantry-continued');e=a['entries'];ids={i:(k,bp,b) for k,(i,bp,b) in e.items()};f=a['field_ref'];k,_,b=ids['15199']
 assert b'pantry' in b and f(ids['2707'][2],'InInventory')==k and f(ids['15197'][2],'InInventory')==k
 print('Continue',a['metadata']['Turn'],'chest 15199 named pantry, original meat and timber present',flush=True)
finally:n.step(w+'-reload','quit')
