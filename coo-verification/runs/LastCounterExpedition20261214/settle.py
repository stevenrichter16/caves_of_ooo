from equip import *
def say(w):
 a=read(n.cur);d=approach(w,entities(a,'SaccharineEnvoy')[0][0]);return n.chat(w,d,'darret')
def claim(w):
 rows=say(w);print('initial',rows,flush=True)
 if any('About the third retreat' in t for t in rows):rows=n.choose(w,rows,'About the third retreat','report')
 print('report',rows,flush=True)
 for term in ('collect reward','take the pay','collect my','report back','claim reward'):
  if any(term in t.lower() for t in rows):
   rows=n.choose(w,rows,term,'receipt');print(rows,flush=True);break
 close(w);n.archive(w,'earned-pay');say(w);rows=choose(w,'Trade','expedition-shelf');capture(w,'expedition-shelf');print(rows[:40],flush=True)
 buy(w,'warded cloak','warded');n.archive(w,'purchased');wear(w,'warded cloak');shell(w,'tap Enter');print([x for x in state(w).splitlines() if x.startswith('slots:')],flush=True);capture(w,'wearing-the-cloak');close(w);n.archive(w,'cloaked')
