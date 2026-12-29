from helpers import open_food
from outfit import *
def shell(w,action):
 return n.step(w,action+';wait 0.28')
def buy(w,name,tag):
 rows=n.snap(w,tag+'-before');s=rows.index('Drams')+1 if 'Drams' in rows else 0
 items=[v for i,v in enumerate(rows[:-2]) if re.fullmatch('×[0-9]+',rows[i+1]) and v not in ('Qty',' ')]
 print('wares',items,flush=True)
 assert name in items,(name,rows)
 # This helper is called immediately after opening a shop, with the first item selected.
 if items.index(name):shell(w,'rep '+str(items.index(name))+' Down')
 shell(w,'tap Enter');rows=n.snap(w,tag+'-confirm');assert name in ' '.join(rows).lower(),rows
 print('confirm',rows[-14:],flush=True);capture(w,tag+'-quote')
 shell(w,'tap Y');rows=n.snap(w,tag+'-bought');print('bought',rows[-14:],flush=True)
 close(w)
def wear(w,name):
 close(w);open_food(w,name);print([x for x in state(w).splitlines() if x.startswith('item menu')],flush=True)
 ops=next(v for v in state(w).splitlines() if v.startswith('item menu')).split(': ',1)[1].split(' | ');key=next(t for t in ops if t.lower().startswith(('equip','wear')))
 n.cmd(r/'play.py','pick',w,key);print(n.snap(w,'placement')[:30],flush=True)
def npc(w,bp):
 n.step(w,'tap F5;wait 0.22');a=read(n.cur);return entities(a,bp)[0][0]
if __name__=='__main__':
 w='supplies';n.step('outfit','quit');start(w,'accepted-before-east');rows=merchant(w,npc(w,'SaccharineEnvoy'));print(rows[:65],flush=True)
 buy(w,'healing tonic','supplies');n.archive(w,'with-supplies');n.step(w,'quit')
