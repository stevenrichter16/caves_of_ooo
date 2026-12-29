from importlib import import_module
o=import_module('check-outfits')
from outfitcase import *
def recover(w,src):
 start(w,src)
 try:
  s=rec(w,'tap I;wait 0.24;'+tab+';wait 0.26;tap Down;wait 0.19;tap Enter;wait 0.18;tap Down','missing',True)
  assert 'Missing item: leather armor' in o.labels(w,'missing')
  t=rec(w,'tap Enter','refuse')
  assert brief(s)==brief(t) and 'slots: Body (empty)' in t
  o.leave(w,t)
  t=rec(w,'tap G;wait 0.73','pickup')
  assert 'tick=24427 ' in t and 'You equip leather armor.' in messages(t)
  s=rec(w,'tap I;wait 0.24;'+tab+';wait 0.3;tap Enter;wait 0.19;tap Down','automatic',True)
  assert 'slots: Body leather armor' in s and 'A - Loadout 1 (Already equipped, free)' in o.labels(w,'automatic')
  t=rec(w,'tap Enter','same')
  assert brief(s)==brief(t) and 'That loadout is already equipped.' in o.labels(w,'same')
  o.leave(w,t)
  n.archive(w,w+'-recovered')
  print('KEPT PICKUP',w,flush=True)
 finally:n.step(w,'quit')
 t=w+'-again';start(t,w+'-recovered')
 try:
  s=rec(t,'tap I','same')
  assert 'slots: Body leather armor' in s and 'tick=24427 ' in s and 'AV 7   DV 9' in o.labels(t,'same')
  s=rec(t,'tap E;wait 0.33;'+tab+';wait 0.30;tap Enter','charge')
  assert 'Use A - Loadout 1 (1 turn)' in o.labels(t,'charge')
  s=rec(t,'wear-click;wait 0.8','pointer')
  assert s.startswith('input=Normal') and 'tick=24437 ' in s and 'You ready Loadout 1.' in messages(s)
  n.archive(t,t+'-paid')
  print('POINTER OK',t,flush=True)
 finally:n.step(t,'quit')
if __name__=='__main__':recover(sys.argv[1],sys.argv[2])
