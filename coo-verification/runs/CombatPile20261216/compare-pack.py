from importlib import import_module
m=import_module('try-outfit')
from rangeplay import *
def control(w,src):
 start(w,src)
 try:
  st=m.see(w,'tap I;wait 0.24;tap E;wait 0.22;tap Tab;wait 0.24;tap Slash;wait 0.22;tap A;tap R;tap M;tap O;tap R;wait 0.22;tap Enter;wait 0.25;tap Enter','choose')
  assert 'c) Equip (auto)' in (r/w/'choose.labels.txt').read_text()
  st=m.see(w,'tap C','auto')
  if 'slots: Body leather armor' in st:
   for j in range(3):
    if st.startswith('input=Normal'):break
    st=m.see(w,'tap Escape','back'+str(j))
   if st.startswith('input=Normal'):
    n.archive(w,w+'-post')
 finally:n.step(w,'quit')
def check(w,src):
 start(w,src)
 try:
  st=m.see(w,'tap I','after')
  assert 'slots: Body leather armor' in st and 'tick=24407 hp=9' in st and 'AV 7   DV 9' in (r/w/'after.labels.txt').read_text()
  print('Reload OK',src)
 finally:n.step(w,'quit')
control('outfit-pack','marsh-out')
for src in ['outfit-body-post','outfit-pack-post']:
 if (r/src).exists():check(src+'-continued',src)
