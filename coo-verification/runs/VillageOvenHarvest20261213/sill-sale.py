from drive import *
who='sill-sale'
cmd(r/'play.py','start',who,'sill-entry')
step(who,'wait 0.6;tap C;wait 0.8')
d=follow(who,'10197','first-sill-customer')
rows=chat(who,d,'ordinary-customer');print(rows[:12],flush=True)
rows=choose(who,rows,'Trade','sill-price')
print(rows[:12],rows[-40:],flush=True)
