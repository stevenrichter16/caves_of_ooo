from verifyspill import *
def draw(w,src):
 start(w,src)
 try:
  old=info(src);assert old[0]==2630 and old[-1][0][-1]==4
  readit(w,'A','brine',4)
  rows=look(w,'A','west')
  assert sum('fill with brine' in s for s in rows)==1
  n.pick(w,rows,'fill with brine');n.step(w,'wait 0.35');watch(w)
  after=mark(w,w+'-drawn');assert after[0]==2640 and not after[-1] and old[1:4]==after[1:4]
  changes=[(i,k,dict(after[4])[i])for i,k in old[4]if dict(after[4])[i]!=k]
  print('vessel delta',changes);assert len(changes)==1 and changes[0][1:]==(0,4)
 finally:n.step(w,'quit')
def after(w,src):
 start(w,src)
 try:
  rows=look(w,'A','returned');capture(w,'grass')
  assert not any('measures of brine' in s or 'fill with brine' in s or 'fill a vessel' in s for s in rows)
  game(w);pack(w);text=capturetext(w,'flasks');print('pack',text[-365:]);game(w)
  assert mark(w,w+'-again')==info(src)
 finally:n.step(w,'quit')
if __name__=='__main__':
 draw('brine-direct','resumed-brine-after')
 after('brine-back','brine-direct-drawn')
