from seedbaseline import *
trial='../VentDirection20261215/trial-opening'
def contents(src):
 a=read(r/src);f=a['field_ref'];key=a['string'];out={};v={}
 for _,(i,bp,b) in a['entries'].items():
  if i in ('2105','2106'):v[i]=(f(b,'Available'),f(b,'Capacity'))
  if f(b,'InInventory')!=a['pid']:continue
  if i=='2159':fruit=f(b,'StackCount')
  if bp=='LiquidFlask':
   out[i]=(f(b,'Volume'),f(b,'ColorIndex'),b'Garden water' in b,b'heat-proofing' in b,key('water') in b)
 summary=checkpoint(src),fruit,out,v
 print('quantities',src,fruit,len(out),out['2734'],out['2735'],v,flush=True)
 return summary
def press(w,dest='Cyan mark'):
 pack(w);select(w,'ember-fruit');options=itemopts(w)
 choices=[q for q in options if q.startswith('press into')]
 print('bottles',choices)
 assert len(set(choices))==len(choices)==10
 assert all(any(f'liquid flask {j} (' in q for q in choices) for j in range(1,9))
 assert len([q for q in choices if 'Garden water' in q])==len([q for q in choices if 'Cyan mark' in q])==1
 choose(w,dest);capture(w,'marked')
def click(w):
 n.step(w,'tap Enter;wait 0.45');watch(w);game(w)
def prepare(w,dest='Cyan mark'):
 start(w,trial)
 try:
  before=contents(trial)
  press(w,dest);game(w);n.archive(w,w+'-cancel');assert contents(w+'-cancel')==before
  press(w,dest);click(w);n.archive(w,w+'-coat')
  b=contents(w+'-coat')
  assert b[0][0]==3640 and b[1]==7 and b[3]==before[3]
  assert [i for i in b[2] if b[2][i]!=before[2][i]]==['2735' if dest=='Cyan mark' else '2734']
  if dest=='Cyan mark':assert b[2]['2735']==(1,4,False,True,False)
  else:assert b[2]['2734']==(1,3,True,True,False)
 finally:n.step(w,'quit')
def collect(w,src):
 start(w,src)
 try:
  prior=contents(src);n.archive(w,w+'-resume');assert contents(w+'-resume')==prior
  pack(w);select(w,'steam condenser');a=itemopts(w)
  print(a,flush=True);assert len([v for v in a if 'Garden water' in v])==1 and not any('Cyan mark' in v for v in a)
  choose(w,'Garden water');capture(w,'water');click(w);n.archive(w,w+'-caught');v=contents(w+'-caught')
  assert v[0][0]==3650 and prior[1]==v[1] and v[3]=={'2105':(3,4),'2106':(None,None)}
  assert [i for i in v[2] if v[2][i]!=prior[2][i]]==['2734']
  assert v[2]['2734']==(1,3,True,False,True)
 finally:n.step(w,'quit')
def back(w,src):
 start(w,src)
 try:
  n.archive(w,w+'-saved');assert contents(src)==contents(w+'-saved')
  press(w);game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 import sys
 for arg in sys.argv[1:]:
  if arg=='coat':prepare('choice')
  if arg=='water':collect('condense','choice-coat')
  if arg=='marked':prepare('deliberate','Garden water')
  if arg=='again':
   w='afterboth';src='condense-caught';start(w,src)
   try:
    n.archive(w,w+'-saved');assert contents(w+'-saved')==contents(src)
    pack(w);select(w,'ember-fruit');a=itemopts(w);print(a)
    assert not any('Garden water' in v for v in a) and any('Cyan mark' in v and '1→2' in v for v in a)
    choose(w,'Cyan mark');capture(w,'top-up');game(w)
   finally:n.step(w,'quit')
