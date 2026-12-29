import sys
args=list(sys.argv)
from carrier import *
seed='carrier-setup-stock'
baseline=water(seed)
paid=water('carrier-setup-after')
def words(lines):return ' '.join(' '.join(lines).split())
def receive(w,name,level):
 game(w);watch(w)
 shot(w,'filled')
 assert 'You fill the '+name+'. (+1 water, '+level+')' in state(w),state(w)[-640:]
 return snap(w,'paid')
def use(w,item,action):
 menu(w,item);choose(w,action);n.step(w,'tap Enter;wait 0.45')
def focus(w,rows,name):
 j=rows.index(name);m=sum(len(l)==1 and l.isalpha() for l in rows[:j])-1
 if m:n.step(w,'rep '+str(m)+' Down;wait 0.25')
 return shot(w,'chosen')
def well(w,action):
 start(w,args[3] if action=='return' else seed)
 try:
  if action=='c':
   lines=filllist(w,'picker')
   for k,state_needed in [('sunbladder shell','1/2'),('raingourd cup','0/4'),('drawgourd shell','0/3'),('waterskin','0/3')]:assert lines[lines.index(k)+1]==state_needed,lines
   sel=words(focus(w,lines,'sunbladder shell'))
   assert '2/2' in sel and '0 left' in sel and 'Draw 1 water' in sel,sel
   n.step(w,'tap Escape;wait 0.3');assert snap(w,'cancel')==baseline
   lines=filllist(w,'again');n.pick(w,lines,'sunbladder shell')
   assert receive(w,'sunbladder shell','2/2')==paid
  elif action=='pack':
   text=examine(w,'drawgourd shell','empty')
   assert 'fill the drawgourd shell' in text and 'drawgourd shell is empty' in text,text
   use(w,'sunbladder shell','fill from nearby fresh water')
   assert receive(w,'sunbladder shell','2/2')==paid
  elif action=='cup':
   lines=filllist(w,'picker');focus(w,lines,'raingourd cup')
   n.pick(w,lines,'raingourd cup');a=receive(w,'raingourd cup','1/4')
   expected=list(baseline[4]);expected[2]=('2759','RaingourdCup',1,4,1)
   assert a[:4]==paid[:4] and a[4]==expected and a[5]==paid[5]
  elif action=='return':
   assert snap(w,'continued')==paid
   text=examine(w,'sunbladder shell','full')
   assert 'sunbladder shell is full' in text and '2/2 drinks' in text,text
   use(w,'sunbladder shell','drink water');game(w);watch(w);shot(w,'drank')
   assert 'sunbladder shell' in state(w) and '1/2 left' in state(w)
   a=snap(w,'drank');assert a[0]==2650 and a[4]==baseline[4] and a[5]==paid[5]
  else:raise ValueError(action)
  print('PASS',w,flush=True)
 finally:n.step(w,'quit')
well(args[1],args[2])
