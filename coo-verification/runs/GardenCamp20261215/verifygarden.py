from before import *
def marker(a,x,y):
 return [(i,bp) for k,(i,bp,t) in a['entries'].items() if a['cells'].get(k)==(x,y)]
def garden(src,turn,location,crop=False,seed=True):
 a=read(r/src);e=a['entries'];f=a['field_ref'];p=a['pid'];cell=marker(a,35,12)
 assert a['metadata']['Turn']==turn and a['cells'][p]==(34,12), (src,a['metadata']['Turn'],a['cells'][p])
 assert ('19151','Grass') in cell
 soil=next(t for i,b,t in e.values() if i=='19151');assert f(soil,'LastNaturalRainWindow')==12
 still=[(k,t) for k,(i,b,t) in e.items() if i=='15138' and b=='CampStill'];assert len(still)==1;k,t=still[0]
 assert a['cells'].get(k)==location and (f(t,'InInventory')==p)==(location is None)
 assert (f(t,'SetTick')==-1)==(location is None)
 seeds=[(i,f(b,'StackCount')) for i,bp,b in e.values() if f(b,'InInventory')==p and bp=='SumpsieveSeed']
 assert seeds==([('23329',1)] if seed else []),seeds
 crops=[i for i,b in cell if b=='SumpsieveCrop'];assert len(crops)==int(crop),crops
 print('verified',src,turn,'still',location,'bed',cell,'rain',12,'seed',seeds,flush=True)
 return crops
def sow(w):
 rows=look(w,'D','clear');assert 'On the ground: prepared planting bed' in rows and 'plant a seed here' in '|'.join(rows)
 capture(w,'open-again');n.pick(w,rows,'plant a seed here');rows=snap(w,'plant');n.pick(w,rows,'sumpsieve');log(w);back(w)
def bedtest(w):
 start(w,earned)
 try:
  garden(earned,7580,None)
  rows=look(w,'D','open');assert 'set down east [camp still]' in rows and 'plant a seed' in '|'.join(rows);back(w)
  checkpack(w,'camp still');choose(w,'set down east');n.step(w,'tap Enter;wait 0.33');log(w);back(w)
  rows=look(w,'D','park');assert 'bed covered' in '|'.join(rows) and 'plant a seed' not in '|'.join(rows)
  capture(w,'covered-bed')
  if 'use a carried item >>' in rows:
   n.pick(w,rows,'use a carried item');assert 'plant' not in '|'.join(snap(w,'choices'))
  back(w);checkpack(w,'sumpsieve seed')
  assert 'plant in the bed to the east' not in itemopts(w) and 'plant in the bed to the south' in itemopts(w)
  back(w);save(w,'park');garden(w+'-park',7590,(35,12))
 finally:n.step(w,'quit')
def returntest(w,src):
 start(w,src)
 try:
  rows=look(w,'D','park');assert 'bed covered' in '|'.join(rows)
  back(w);lift(w,'D');save(w,'lift');garden(w+'-lift',7600,None)
  sow(w);save(w,'sown');garden(w+'-sown',7610,None,True,False)
  checkpack(w,'camp still');assert 'set down east' not in itemopts(w) and 'set down west' in itemopts(w);back(w)
  put(w,'A','grass');save(w,'west');garden(w+'-west',7620,(33,12),True,False)
 finally:n.step(w,'quit')
def home(w,src):
 start(w,src)
 try:
  rows=look(w,'D','growing');assert 'sumpsieve' in '|'.join(rows).lower() and 'plant a seed' not in '|'.join(rows);capture(w,'growing-again');back(w)
  rows=manage(w,'A','west');assert 'take up' in rows;back(w)
  save(w,'home');assert garden(w+'-home',7620,(33,12),True,False)==garden(src,7620,(33,12),True,False)
 finally:n.step(w,'quit')
def old(w):
 start(w,'before-overlap')
 try:
  rows=look(w,'D','old')
  if 'manage still' not in rows:
   n.pick(w,rows,'everything here');rows=snap(w,'others')
   n.pick(w,rows,'camp still');rows=snap(w,'other-still')
  n.pick(w,rows,'manage still');rows=snap(w,'old-actions');n.pick(w,rows,'take up');back(w)
  save(w,'saved');assert garden(w+'-saved',7610,None,True,False)==garden('before-overlap',7600,(35,12),True,False)
 finally:n.step(w,'quit')
if __name__=='__main__':
 bedtest('garden');returntest('again','garden-park');home('return','again-west');old('legacy')
