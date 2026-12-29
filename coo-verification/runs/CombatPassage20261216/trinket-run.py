from importlib import import_module
o=import_module("check-outfits")
from outfitcase import *
def rank(s,want):
 assert 'trinket skill rank='+str(want)+' learned=0' in s,[x for x in s.splitlines() if 'rank=' in x]
def trygrant(w):
 start(w,o.origin)
 try:
  s=rec(w,'tap I;wait 0.22;'+tab+';wait 0.24;tap S;wait 0.24;tap Enter;wait 0.23;tap Escape','save')
  rank(s,0)
  acts=o.finditem(w,'knot')
  s=rec(w,o.action(acts,'equip_auto'),'on');print('ON',s[:99],flush=True)
  t=o.leave(w,s);rank(t,1)
  s=rec(w,'tap I;wait 0.25;'+tab+';wait 0.26;tap S;wait 0.28;tap Enter;wait 0.24;tap Digit2','same')
  assert 'inventory pane=5' in s and 'tick=24407 ' in s;rank(s,1)
  s=rec(w,'tap Digit1;wait 0.85','removed')
  assert s.startswith('input=Normal') and 'tick=24417 ' in s;rank(s,0)
  n.archive(w,w+'-off')
 finally:n.step(w,'quit')
 start(w+'-next',w+'-off')
 try:
  t=w+'-next';rank(state(t),0)
  s=rec(t,'tap I;wait 0.25;'+tab+';wait 0.25;tap Digit2;wait 0.85','restored')
  assert s.startswith('input=Normal') and 'tick=24427 ' in s;rank(s,1)
  n.archive(t,w+'-on')
 finally:n.step(w+'-next','quit')
 t=w+'-last';start(t,w+'-on')
 try:
  rank(state(t),1)
  s=rec(t,'tap I','worn')
  assert "duelist's knot" in s.split('slots: ')[1].split('\n')[0]
  print('VERIFIED both hotkeys, grant, no learned rank, two reloads', flush=True)
 finally:n.step(t,'quit')
if __name__=='__main__':trygrant(sys.argv[1])
