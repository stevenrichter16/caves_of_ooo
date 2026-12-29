from ref import *
def brief(st):
 return '\n'.join(t for t in st.splitlines() if t.startswith(('zone=','effects=','actor: sari-snake')))
def report(st):
 print(brief(st),flush=True)
 print('History', ' / '.join(t[5:] for t in st.splitlines() if t.startswith('log:'))[-710:],flush=True)
def live(w,press,spent):
 start(w,caught)
 try:
  st=state(w);prior=brief(st);report(st)
  assert 'at=54,17 tick=3700 hp=16 ' in prior and 'RootedEffect 3' in prior
  for key,tag in [('tap D','open'),('tap S','wall'),('tap Digit2;wait 0.23;tap Escape','cancel')]:
   st=shot(w,key,tag)
   assert prior==brief(st) and st.startswith('input=Normal\n'),st[:280]
   if tag=='open':assert 'Failed steps are free' in st
  st=shot(w,press+';wait 0.57',spent);report(st)
  assert 'at=54,17 tick=3710 ' in st and 'RootedEffect 2' in st and 'hp=0 ' not in st,st[:192]
  assert st.startswith('input=Normal\n')
  n.archive(w,w+'-paid')
  assert proof(w+'-paid')[-1]==proof(caught)[-1]
 finally:n.step(w,'quit')
 w2=w+'-again';start(w2,w+'-paid')
 try:
  kept=shot(w2,'tap D','still');report(kept)
  assert sorted(brief(kept).splitlines())==sorted(brief(st).splitlines()),(brief(kept),brief(st))
  assert 'Rooted for 2 turns.' in kept
  n.archive(w2,w+'-kept');assert proof(w+'-paid')==proof(w+'-kept')
 finally:n.step(w2,'quit')
def cord(w):
 start(w,armed)
 try:
  for key,tag,x,tick,turns in [('D','loop',66,2110,2),('A','step',66,2110,2),('Period','one',66,2120,1),('A','blocked',66,2120,1),('Period','released',66,2130,0),('A','left',65,2140,0)]:
   st=act(w,key,tag)
   assert 'at='+str(x)+',10 tick='+str(tick) in st
   if turns:assert 'RootedEffect '+str(turns) in st
   else:assert 'RootedEffect' not in st
   if tag=='loop':assert 'You catch in the cord loop' in st
   if tag=='blocked':assert 'Rooted for 1 turn.' in st
  n.archive(w,w+'-end')
 finally:n.step(w,'quit')
if __name__=='__main__':
 live('north','tap W','face')
 live('diagonal','padstep 1 1','corner')
 live('stay','tap Period','wait')
 cord('cleared')
