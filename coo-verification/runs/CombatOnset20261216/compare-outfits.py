from importlib import import_module
m=import_module("try-outfit")
from rangeplay import *
def control(w,src):
 start(w,src)
 try:
  st=m.see(w,'tap I','initial')
  if src=='marsh-out':
   st=m.see(w,'tap E;wait 0.28;tap Enter','choose')
   st=m.see(w,'tap Escape','back')
   if 'slots: Body (empty)' in st:
    st=m.see(w,'tap Enter;wait 0.25;tap Enter','wear')
    if 'slots: Body leather armor' in st:
     st=m.see(w,'tap Escape','close')
     if st.startswith('input=Normal'):n.archive(w,w+'-post')
  else:
   st=m.see(w,'tap E;wait 0.20;tap Tab;wait 0.21;tap Slash;wait 0.23;tap A;tap R;tap M;tap O;tap R;wait 0.22;tap Enter','search')
   if 'inventory pane=1' in st:
    st=m.see(w,'tap Enter','choose')
 finally:n.step(w,'quit')
control('outfit-body','marsh-out')
control('outfit-reload','outfit-swap-post')
