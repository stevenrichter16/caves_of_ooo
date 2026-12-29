from bindings import *
def messages(st):
 result=[k[5:] for k in st.splitlines() if k.startswith('log: ')]
 print('messages',result[-5:],flush=True)
 return result
def quiet(st):
 assert 'input=Normal\n' in st and 'tick=3610 hp=18 drams=104' in st and 'effects=BleedingEffect' in st,st[:241]
def after():
 pilot('after')
 for i,ability in enumerate(['shank','flurry'],1):
  st=(r/'after'/('empty'+str(i)+'.txt')).read_text()
  quiet(st)
  assert messages(st)[-1]=='You have nothing to '+ability+'.' and 'rite fails' not in st
 for i in (3,4):
  st=(r/'after'/('choose'+str(i)+'.txt')).read_text()
  quiet(st);assert 'press '+str(i)+'.' in messages(st)[-1]
 assert proof('after-end')==proof(src)
def bind(w):
 start(w,src)
 try:
  st=shot(w,'tap Digit3','empty');quiet(st);assert 'Slot [3] is empty' in messages(st)[-1]
  st=shot(w,'tap M;wait 0.26;tap Digit3','assign');messages(st)
  if 'input=AbilityManagerOpen' in st:n.step(w,'tap Escape;wait 0.26')
  st=shot(w,'tap Digit3','bound');messages(st)
  assert st.startswith('input=AwaitingDirection') and 'tick=3610 ' in st
  n.step(w,'tap Escape;wait 0.22');quiet(state(w))
  n.archive(w,w+'-save');assert proof(w+'-save')==proof(src)
 finally:n.step(w,'quit')
 start(w+'-again',w+'-save')
 try:
  st=shot(w+'-again','tap Digit3','stillbound');messages(st)
  assert st.startswith('input=AwaitingDirection') and 'tick=3610 ' in st
  n.step(w+'-again','tap Escape;wait 0.22');quiet(state(w+'-again'))
 finally:n.step(w+'-again','quit')
def fight(w):
 start(w,src)
 try:
  st=shot(w,'tap Digit2;wait 0.24;tap W','refused');quiet(st)
  assert messages(st)[-1]=='You have nothing to flurry.'
  st=shot(w,'tap Digit2;wait 0.24;tap S;wait 0.8','paid');messages(st)
  assert 'tick=3620 ' in st and st.startswith('input=Normal'),st[:213]
  st=shot(w,'tap Digit2','retry');assert 'cooldown' in messages(st)[-1].lower() and 'tick=3620 ' in st
  n.archive(w,w+'-paid');assert proof(w+'-paid')[-1]==proof(src)[-1]
 finally:n.step(w,'quit')
 start(w+'-again',w+'-paid')
 try:
  st=shot(w+'-again','tap Digit2','retry');assert 'cooldown' in messages(st)[-1].lower() and 'tick=3620 ' in st
  n.archive(w+'-again',w+'-kept');assert proof(w+'-kept')==proof(w+'-paid')
 finally:n.step(w+'-again','quit')
if __name__=='__main__':
 after()
 bind('bound')
 fight('fight')
