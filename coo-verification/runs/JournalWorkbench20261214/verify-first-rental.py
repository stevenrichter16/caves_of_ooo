from actions import *
import time
w='first-conversation'
print(cmd(r/'play.py','start',w,'dec14-tine'),flush=True)
step(w,'wait .45;tap C;wait 1.3;rep 3 W;tap Q;tap L;rep 8 Up;rep 3 Down;labels counter;tap Escape')
proof=(r/w/'counter.labels.txt').read_text()
assert 'Can I borrow a fishing net?' in proof,proof
rows=cm(w,'Numpad9','contact')
assert 'Quest step' in rows,rows
pick(w,rows,'chat');step(w,'wait 1.4')
rows=dialog(w,'ask')
assert 'Quest step' in rows,rows
rows=choose(w,rows,'Can I borrow a fishing net?','net-offer')
assert 'Quest step' in rows,rows
print(rows,flush=True)
rows=choose(w,rows,'Knotflax cast net','rented')
state=(r/w/'state.txt').read_text()
assert 'You rent knotflax cast net' in state,state[:850]
step(w,'quit')
