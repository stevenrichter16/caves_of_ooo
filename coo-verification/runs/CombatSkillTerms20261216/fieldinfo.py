from actionsquick import *
source='../CombatQuickThrow20261216/live-flask-save'
def evidence(w,tag,keys):
 b=act(w,keys,tag)
 capture(w,tag)
 l=(r/w/(tag+'.labels.txt')).read_text()
 print('shown',l.replace('\n',' | ')[:495],flush=True)
 return b,l
def verify(w,pad):
 with session(w,source) as w:
  a=state(w)
  j=act(w,'tap C;tap Numpad3','cell')
  assert 'take item (1)' in j and place(j)==place(a)
  b,rows=evidence(w,'pile','pad South' if pad else 'tap Enter')
  assert mode(b)=='PickupOpen' and 'liquid flask (11/12 water)' in rows
  c,info=evidence(w,'info','padinfo' if pad else 'tap F1')
  assert mode(c)=='AnnouncementOpen' and 'liquid flask' in info.lower()
  e,rows2=evidence(w,'back','pad East' if pad else 'tap Escape')
  assert mode(e)=='PickupOpen' and 'liquid flask (11/12 water)' in rows2
  for z in [b,c,e]:
   assert place(a)==place(z) and packline(a)==packline(z) and watch(a)==watch(z)
  v=act(w,'pad South;wait 1.23' if pad else 'tap Escape','after',True)
  print('done',place(v),packline(v)[:184],brief(v)[-4:],flush=True)
  assert mode(v)=='Normal'
  if pad:assert 'tick=3630' in place(v) and 'liquid flask' in packline(v)
  else:assert place(v)==place(a) and packline(v)==packline(a)
  n.archive(w,w+'-save')
 old=peek(source);new=peek(w+'-save')
 if pad:assert ('9873','LiquidFlask',1,11,True,None) in new and ('2706','HealingTonic',2,None,True,None) in new
 else:assert new==old
 with session(w+'-continue',w+'-save') as j:
  z=state(j)
  assert place(z)==place(v) and packline(z)==packline(v)
  if pad:
   check=act(j,'padmod RightShoulder','list')
   assert 'liquid flask (11/12 water)' in check
   capture(j,'again')
  else:
   b,rows=evidence(j,'reopen','tap C;tap Numpad3;wait .20;tap Enter')
   assert mode(b)=='PickupOpen' and 'liquid flask (11/12 water)' in rows
 print('ok',w,flush=True)
verify(sys.argv[1],sys.argv[2]=='pad')
