from actions import *
import time
w='final-workbench';print(cmd(r/'play.py','start',w,'original'),flush=True)
step(w,'wait 0.4;tap C;wait 1.25;tap Q;tap L;rep 8 Up;rep 7 Down;tap Enter;labels track;tap Escape;tap I;rep 4 Tab;tap P;rep 2 Down;tap Enter;rep 12 Down;labels recipe')
words=(r/w/'recipe.labels.txt').read_text();assert 'Wooden hoe   ·   Quest' in words and '2 / 2' in words,words
step(w,'tap Enter;wait 0.4;tap Escape;tap Q;tap L;rep 8 Up;rep 7 Down;labels completed')
words=(r/w/'completed.labels.txt').read_text()
assert 'Crafting   ·   Completed' in words and 'HOW TO DO THIS AGAIN' in words
step(w,'tap Escape;tap F5;wait 0.4')
cmd(r/'play.py','archive','shipping-completed-save')
step(w,'quit');time.sleep(.8)
w='shipping-continue';print(cmd(r/'play.py','start',w,'shipping-completed-save'),flush=True)
step(w,'wait 0.4;tap C;wait 1.25;tap Q;tap L;rep 8 Up;rep 7 Down;labels reference')
assert 'HOW TO DO THIS AGAIN' in (r/w/'reference.labels.txt').read_text()
step(w,'quit');time.sleep(.8)
w='final-rental';print(cmd(r/'play.py','start',w,'dec14-tine'),flush=True)
step(w,'wait 0.4;tap C;wait 1.25;tap Q;tap L;rep 8 Up;rep 3 Down;labels at-tine;tap Escape;rep 3 W;tap Q;tap L;rep 8 Up;rep 3 Down;labels at-desk;tap Escape')
print((r/w/'at-desk.labels.txt').read_text().split('NEXT STEP')[-1],flush=True)
step(w,'quit')
