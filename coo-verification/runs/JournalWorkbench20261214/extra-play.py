from actions import *
import time
w='sill-trade'
print(cmd(r/'play.py','start',w,'dec14-after-smith'),flush=True)
step(w,'wait 0.45;tap C;wait 1.25;tap Q;tap L;rep 8 Up;rep 5 Down;tap Enter;tap Escape;rep 5 A;tap Numpad7;rep 4 W;rep 2 Numpad7;rep 2 W;tap Numpad7;tap Numpad7;rep 2 A;tap Numpad1')
rows=cm(w,'Numpad1','chat')
assert 'Quest step' in rows,rows
pick(w,rows,'chat');step(w,'wait 1.2')
rows=dialog(w,'choices')
assert 'Quest step' in rows,rows
step(w,'quit');time.sleep(.8)
w='fresh-reader';print(cmd(r/'play.py','start',w,'original'),flush=True)
step(w,'wait 0.45;tap N;wait 0.5;tap Enter;wait 1.3;tap Q;tap L;rep 8 Up;rep 7 Down;tap Enter;labels before-reading;tap Escape;tap I;tap Tab;wait .3;labels inventory')
print((r/w/'before-reading.labels.txt').read_text().split('NEXT STEP')[-1].strip(),flush=True)
