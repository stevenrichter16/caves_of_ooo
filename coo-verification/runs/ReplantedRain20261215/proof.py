from air import *
import sys
source='../SeedDirections20261215/final-bag-kept'
def facts(src):
 a=read(r/src);f=a['field_ref'];pid=a['pid'];things={i:(k,bp,b) for k,(i,bp,b) in a['entries'].items()}
 soil=things['19151'];seed=things['23330'];assert a['cells'][soil[0]]==a['cells'][seed[0]]==(35,12) and seed[1]=='SumpsieveCrop'
 flasks=[(i,f(b,'Volume')) for i,(k,bp,b) in things.items() if bp=='LiquidFlask' and f(b,'InInventory')==pid]
 out=(a['metadata']['Turn'],a['cells'][pid],f(soil[2],'LastNaturalRainWindow'),f(seed[2],'LastNaturalRainWorldTick'),f(seed[2],'MoistureTicks'),f(seed[2],'TicksInStage'),f(seed[2],'GrowthStage'),flasks);print(src,out,flush=True);return out
def examine(w,pic):
 rows=n.cm(w,'D',pic+'-rows');n.pick(w,rows,'examine');t=capturetext(w,pic);print(pic,t[:413],flush=True);game(w);return t
def branch(w,water):
 start(w,source)
 try:
  before=facts(source);assert before[:7]==(7560,(34,12),12,-1,0,0,0)
  t=examine(w,'soil')
  assert "This bed has caught all the rain it can for now." in t and 'dry; growth is paused' in t
  if water:
   rows=n.cm(w,'D','choices');print('watering',rows[:14]);n.pick(w,rows,'water with liquid flask')
  else:n.step(w,'tap Period;wait 0.31')
  print(state(w)[:284]);game(w);n.archive(w,w+'-paid');after=facts(w+'-paid')
  assert after[:4]==(7570,(34,12),12,-1)
  assert (after[4]>0)==water and dict(after[7])['9873']==(0 if water else 1) and dict(after[7])['10242']==8
 finally:n.step(w,'quit')
 f=w+'-fresh';start(f,w+'-paid')
 try:
  n.archive(f,w+'-kept');assert facts(w+'-kept')==after
  t=examine(f,'continued')
  assert ('growth continues' in t)==water and ("all the rain it can for now" in t)
  n.step(f,'tap Period;wait 0.25');n.archive(f,w+'-later');later=facts(w+'-later')
  assert later[:4]==(7580,(34,12),12,-1) and later[5]==after[5]+int(water) and later[7]==after[7]
 finally:n.step(f,'quit')
if __name__=='__main__':
 label=sys.argv[1];branch(label+'-wait',False);branch(label+'-water',True);print('both verified')
