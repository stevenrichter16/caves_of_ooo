from tries import *
def pilot(w):
 start(w,src)
 try:
  shot(w,'tap M','abilities')
  if not state(w).startswith('input=Normal\n'):
   n.step(w,'tap Escape;wait 0.24')
  assert state(w).startswith('input=Normal\n'),state(w)[:130]
  for i in range(1,5):
   st=shot(w,'tap Digit'+str(i),'choose'+str(i));print('LAST', [s[:115] for s in st.splitlines() if s.startswith('log:')][-1:],flush=True)
   if 'tick=3610 ' not in st:break
   if 'input=AwaitingDirection' in st:
    st=shot(w,'tap Escape;wait 0.2;tap Digit'+str(i)+';wait 0.22;tap W','empty'+str(i))
    print('EMPTY', [s[:119] for s in st.splitlines() if s.startswith('log:')][-4:],flush=True)
   if 'tick=3610 ' not in st or not st.startswith('input=Normal\n'):break
  if state(w).startswith('input=Normal\n'):n.archive(w,w+'-end');print('turn/health',proof(w+'-end')[:4])
 finally:n.step(w,'quit')
if __name__=='__main__':pilot('attempt')
