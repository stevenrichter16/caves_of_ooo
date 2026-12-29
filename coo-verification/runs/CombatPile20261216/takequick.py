from actionsquick import *
w=sys.argv[1]
with session(w,'live-flask-save') as w:
 a=state(w)
 b=act(w,'tap C;tap Numpad3','here')
 assert mode(b)=='WorldActionMenuOpen' and 'ViewPile=take item (1)' in b
 c=act(w,'tap Enter','take')
 if mode(c)=='PickupOpen':
  capture(w,'flask')
  print('pickup', [l for l in c.splitlines() if 'liquid flask' in l][-3:],flush=True)
  c=act(w,'tap Enter;wait 1.35','taken',True)
 if mode(c)=='PickupOpen':c=act(w,'tap Escape;wait .7','leave')
 print('after',mode(c),place(c),packline(c)[:152],brief(c)[-6:],flush=True)
 assert mode(c)=='Normal' and 'liquid flask' in packline(c)
 n.archive(w,w+'-save')
 print('Recovered',peek(w+'-save'),flush=True)
with session(w+'-return',w+'-save') as j:
 s=state(j)
 assert place(c)==place(s) and packline(s)==packline(c)
 a=act(j,'padmod RightShoulder','recovered')
 assert 'liquid flask (11/12 water)' in a
 capture(j,'again')
