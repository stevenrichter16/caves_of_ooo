from actions import *
import time
w='final-porter'
print(cmd(r/'play.py','start',w,'surface-with-clay'),flush=True)
step(w,'wait 0.45;tap C;wait 1.25')
def highlighted(rows,entry):
 for i,t in enumerate(rows):
  if entry in t and i > 0 and rows[i-1].isalpha() and len(rows[i-1])==1:
   assert 'Quest step' in rows[i+1:i+2],(entry,rows)
   return
 raise AssertionError((entry,rows))
rows=cm(w,'D','pile');highlighted(rows,'everything here');pick(w,rows,'everything here')
rows=snap(w,'which-box');highlighted(rows,'small lining clay box');pick(w,rows,'small lining clay box')
rows=snap(w,'open');highlighted(rows,'open');pick(w,rows,'open')
step(w,'tap Right;wait 0.2;tap Enter;wait 0.25;tap Escape')
rows=cm(w,'D','packed-pile');highlighted(rows,'everything here');pick(w,rows,'everything here')
rows=snap(w,'which-marker');highlighted(rows,'clay loading marker');pick(w,rows,'clay loading marker')
rows=snap(w,'hire');highlighted(rows,'hire porter');pick(w,rows,'hire porter')
step(w,'rep 36 Period;tap Q;tap L;rep 8 Up;rep 6 Down;labels delivered')
assert 'Hauling   ·   Completed' in (r/w/'delivered.labels.txt').read_text()
step(w,'quit');time.sleep(.8)
w='final-workbench';print(cmd(r/'play.py','start',w,'original'),flush=True)
step(w,'wait 0.4;tap C;wait 1.25;tap Q;tap L;rep 8 Up;rep 7 Down;tap Enter;labels track;tap Escape;tap I;rep 4 Tab;tap P;rep 2 Down;tap Enter;rep 12 Down;labels recipe')
words=(r/w/'recipe.labels.txt').read_text();assert 'Wooden hoe   ·   Quest' in words and '2 / 2' in words,words
step(w,'tap Enter;wait 0.4;tap Escape;tap Q;tap L;rep 8 Up;rep 7 Down;labels completed')
words=(r/w/'completed.labels.txt').read_text()
assert 'Crafting   ·   Completed' in words and 'HOW TO DO THIS AGAIN' in words
step(w,'quit');time.sleep(.8)
w='final-rental';print(cmd(r/'play.py','start',w,'dec14-tine'),flush=True)
step(w,'wait 0.4;tap C;wait 1.25;tap Q;tap L;rep 8 Up;rep 3 Down;labels at-tine;tap Escape;rep 3 W;tap Q;tap L;rep 8 Up;rep 3 Down;labels at-desk;tap Escape')
print((r/w/'at-desk.labels.txt').read_text().split('NEXT STEP')[-1],flush=True)
step(w,'quit')
