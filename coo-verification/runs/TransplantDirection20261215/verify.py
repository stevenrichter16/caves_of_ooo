from choice import *
base='prior-beds'
south='move to the bed south of you'
se='move to the bed southeast of you'
under='move to the bed underfoot'
def verify(src,tick,xy,crop):
 a,at,entities=trace(src)
 assert (a,at)==(tick,xy) and len(entities)==2
 still,plant=sorted(entities)
 assert still[:3]==('15138','CampStill',(33,12)) and plant[:4]==('23330','SumpsieveCrop',crop,0),entities
 q=read(r/src); f=q['field_ref'];t=next(t for i,b,t in q['entries'].values() if i=='19151')
 assert f(t,'LastNaturalRainWindow')==12
 return plant[4]
def snapspot(w,name,tick,crop,xy=(34,12)):
 n.archive(w,w+'-'+name);return verify(w+'-'+name,tick,xy,crop)
def menu(w,di,tag,want):
 rows=show(w,di,tag)
 assert 'sumpsieve' in rows[0] and sorted(x for x in rows if x.startswith('move to'))==sorted(want),rows
 return rows
def watered(w):
 start(w,base)
 try:
  rows=menu(w,'D','choice',[south,se])
  n.step(w,'rep 3 Down;wait 0.26');capture(w,'two-beds')
  assert 'growth' in (r/w/'two-beds.labels.txt').read_text()
  back(w);assert snapspot(w,'cancel',7630,(35,12))==0
  rows=menu(w,'D','before-watering',[south,se])
  n.pick(w,rows,'water with liquid flask');log(w);back(w)
  m=snapspot(w,'watered',7640,(35,12));assert m>0
  rows=menu(w,'D','now-move',[south,se]);n.pick(w,rows,se);log(w);back(w)
  m2=snapspot(w,'southeast',7650,(35,13));assert m2>0 and m2<=m
 finally:n.step(w,'quit')
def resume(w,src):
 m=verify(src,7650,(34,12),(35,13))
 start(w,src)
 try:
  rows=show(w,'Numpad3','arrived');assert 'sumpsieve' in rows[0]
  n.pick(w,rows,'examine');capture(w,'watered-after-continue');back(w)
  rows=show(w,'D','opened');assert 'prepared planting bed' in '|'.join(rows)
  back(w);assert m==snapspot(w,'after',7650,(35,13))
 finally:n.step(w,'quit')
def other(w):
 start(w,base)
 try:
  rows=menu(w,'D','other-choice',[south,se]);n.pick(w,rows,south);back(w);snapspot(w,'south',7640,(34,13))
  n.step(w,'tap D;wait 0.28');log(w);snapspot(w,'standing',7650,(34,13),(35,12))
  rows=show(w,'Numpad1','southwest');capture(w,'underfoot-option')
  assert under in rows
  n.pick(w,rows,under);back(w);snapspot(w,'underfoot',7660,(35,12),(35,12))
 finally:n.step(w,'quit')
if __name__=='__main__':
 verify(base,7630,(34,12),(35,12))
 watered('test');resume('returned','test-southeast');other('dry')
