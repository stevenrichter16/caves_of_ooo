from outfit import *
from field import read
tab=';wait .20;'.join(['tap Tab']*5)
def slots(s):return next(t for t in s.splitlines() if t.startswith('slots: '))
def labels(w,tag):return (r/w/(tag+'.labels.txt')).read_text()
def route(w,k):
 with session(w,src) as j:
  setup(w)
  if k=='cards':
   a=mark(w,'save',tab+';wait .29;tap S;wait .28;tap Enter')
   assert 'inventory pane=5' in a
   a=mark(w,'new','tap Escape;wait .34;tap I;wait .38;tap Down;wait .28;tap E;wait .35;'+tab+';wait .36;tap S;wait .26;tap Enter')
   assert 'Hand hatchet' not in slots(a)
   a=mark(w,'cost','tap Enter;wait .25;tap Down')
   a=mark(w,'same','tap Escape;wait .28;tap Enter;wait .25;rep 2 Down;wait .23;tap Enter')
   assert mode(a)=='InventoryOpen' and 'tick=497 hp=40' in a
   z=act(w,'tap Enter;wait .3;tap Down;wait .24;tap Enter;wait .9','changed',True)
   print(place(z),brief(z)[-5:],flush=True);assert mode(z)=='Normal' and 'tick=507' in z
  elif k=='pad':
   a=mark(w,'commands','pad West;wait .4')
   assert 'Unequip left hand - No turn' in labels(w,'commands')
   a=mark(w,'removed','pad DpadDown;wait .24;pad DpadDown;wait .24;pad DpadDown;wait .25;pad South;wait .26')
   assert 'Hand hatchet' not in slots(a)
   a=act(w,'pad East;wait .44','closed')
  else:
   a=mark(w,'slot','tap Enter')
   a=mark(w,'confirm','tap Down;wait .23;tap Enter')
   assert 'REPLACE EQUIPMENT?' in labels(w,'confirm') and 'No turn' in labels(w,'confirm')
   a=mark(w,'outcome','gear-click;wait .52' if k=='mouse' else 'tap Escape;wait .32')
   assert ('Hand dagger' if k=='mouse' else 'Hand hatchet') in slots(a)
   pair.game(w)
  z=state(w);(r/w/'out.txt').write_text(z);print('out',place(z),packline(z),flush=True);assert mode(z)=='Normal'
  if k!='cards':assert 'tick=497 hp=40' in z and snapshots(z)[2]==snapshots((r/w/'before.txt').read_text())[2]
  n.archive(w,w+'-save')
if __name__=='__main__':route(sys.argv[1],sys.argv[2])
