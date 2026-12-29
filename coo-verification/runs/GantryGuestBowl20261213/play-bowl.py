from drive import *
import runpy,json
f=runpy.run_path(str(r/'finish-play.py'));w='give-meals'
def read(s):return json.loads(cmd(r/'read-bowl.py',r/s))
def stateno(s):return {k:v for k,v in s.items() if k not in ('cell',)}
f['launch'](w,'bowl-active-and-supplied')
d=follow(w,'11575','final-at-host');rows=chat(w,d,'bowl-dialogue');rows=choose(w,rows,'About the torn','bowl-terms')
print(rows,flush=True)
offer=next(l for l in rows if 'dried meat' in l and 'emberwheat' in l and '[' in l)
step(w,'tap '+key(rows,offer)+';wait 0.45')
f['game'](w);archive(w,'gave-food')
s=read('gave-food')
assert not any(x[2]=='pack' and x[0] in ('DriedMeat','Emberwheat') for x in s['items'].values())
print('paid',s,flush=True)
step(w,'tap Period;wait 0.4');archive(w,'bowl-settled')
d=follow(w,'11575','report-at-host');rows=chat(w,d,'report-available');print(rows,flush=True)
choice=next(l for l in rows if 'done' in l.lower() and 'cloth' in l.lower())
rows=choose(w,rows,choice,'bowl-report');print(rows,flush=True)
claim=next(l for l in rows if 'reward' in l.lower() and '[' in l)
step(w,'tap '+key(rows,claim)+';wait 0.4');f['game'](w);archive(w,'bowl-rewarded');step(w,'quit')
w='bowl-continue';f['launch'](w,'bowl-rewarded');archive(w,'bowl-rewarded-continued')
out=read('bowl-rewarded-continued');assert read('bowl-rewarded')==out and out['bowlConditionRecord'] and out['poleStage']==1
print('continued',out,flush=True)
d=follow(w,'11575','bowl-reopen');rows=chat(w,d,'bowl-after-reload');print(rows,flush=True)
assert not any('About the torn' in l or ('done' in l.lower() and 'cloth' in l.lower()) for l in rows)
f['game'](w);step(w,'quit')
