from store import *
def seedstate(src):
 a=read(r/src);f=a['field_ref'];k=next(k for k,(id,bp,b) in a['entries'].items() if id=='10062')
 def rows(owner):return sorted((id,bp,f(b,'StackCount') or 1) for id,bp,b in a['entries'].values() if bp in ('CandyCarrotSeed','HealingTonic') and f(b,'InInventory')==owner)
 return {'tick':a['metadata']['Turn'],'traveler':f(a['player'],'Drams'),'farmer':f(a['entries'][k][2],'Drams'),'pack':rows(a['pid']),'stock':rows(k)}
w='seed-continued';start(w,'paid-for-seeds')
try:n.archive(w,'seeds-reopened')
finally:n.step(w,'quit')
a=seedstate('paid-for-seeds');b=seedstate('seeds-reopened')
assert a==b and a['traveler']==4 and a['farmer']==101 and ('2701','CandyCarrotSeed',5) in a['pack'] and ('10063','CandyCarrotSeed',2) in a['stock']
(r/'seed-receipt.json').write_text(json.dumps(a,indent=2)+'\n');print(a)
