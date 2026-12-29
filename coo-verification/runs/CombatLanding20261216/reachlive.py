from quarter import *
far='../CombatCourtesy20261216/game-darret-save'
name='Darret Colwick, quartermaster'
def who(z):return [l for l in z.splitlines() if l.startswith('actor: Darret')]
def report(w,src,cmd,answer):
 with session(w,src) as j:
  a=state(w);(r/w/'initial.txt').write_text(a)
  print(w,'from',place(a),who(a),flush=True)
  m=act(w,cmd+';wait .48','ask')
  print(w,'question',mode(m),[l[:220] for l in m.splitlines() if 'Confirm attack' in l],brief(m)[-3:],flush=True)
  if answer:
   capture(w,'question')
   assert mode(m)=='AwaitingAttackConfirm' and 'Use Lunge on '+name+'?' in m
   assert snapshots(a)==snapshots(m)
   b=act(w,answer+';wait .85','result',True)
  else:
   b=m;capture_scene(w,'result')
  print(w,'after',mode(b),place(b),who(b),brief(b)[-6:],flush=True)
  assert mode(b)=='Normal'
  if 'accept' in w:
   assert tick(b)==tick(a)+10 and 'CD9' in b and any('(Lunge)' in l and name in l for l in brief(b))
  else:assert snapshots(a)==snapshots(b) and 'CD9' not in b
  if 'pad' in w or 'empty' in w:return
  n.archive(w,w+'-save')
 with session(w+'-again',w+'-save') as j:
  e=state(j);(r/j/'continued.txt').write_text(e)
  print('continued',w,place(e),who(e),flush=True)
  assert mode(e)=='Normal' and snapshots(e)==snapshots(b) and ('CD9' in b)==('CD9' in e)
  if 'cancel' in w:
   m=act(j,'tap C;tap Numpad1;wait .35','options')
   assert 'ask to step aside' in m
   items=n.snap(j,'step-options')
   key=n.key(items,'ask to step aside')
   z=act(j,'tap '+key+';wait .65','aside',True)
   print('alternative',brief(z)[-3:],who(z),flush=True)
   assert 'steps aside' in z and tick(z)==tick(e)+10
def offended(w):
 with session(w,where) as j:
  a=state(w);(r/w/'initial.txt').write_text(a)
  q=act(w,'tap Digit3;wait .23;tap Numpad1','question')
  assert mode(q)=='AwaitingAttackConfirm' and name in q
  z=act(w,'tap Y;wait 1.12','first',True)
  print('first',place(z),who(z),brief(z)[-7:],flush=True)
  if mode(z)!='Normal' or not who(z) or '56,19' not in who(z)[0]:return
  e=act(w,'tap Digit2;wait .26;tap Numpad1;wait 1.15','second',True)
  print('reply',mode(e),place(e),who(e),brief(e)[-8:],flush=True)
  if mode(e)=='Normal' and 'CD9' in e:
   assert tick(e)==tick(z)+10
   n.archive(w,w+'-save')
  else:return
 with session(w+'-again',w+'-save') as j:
  m=state(j);(r/j/'continued.txt').write_text(m)
  assert snapshots(m)==snapshots(e) and 'CD9' in m
  print('continued',w,place(m),who(m),flush=True)
if __name__=='__main__':
 tasks={'cancel':(where,'tap Digit2;wait .23;tap Numpad1','tap Escape'),
 'far-accept':(far,'tap Digit2;wait .23;tap Numpad4','tap Y'),
 'pad-no':(far,'tap Digit2;wait .28;paddirected -1 0 South stick','pad East'),
 'pad-accept':(where,'tap Digit2;wait .28;paddirected -1 -1 South aim','pad South'),
 'empty':(where,'tap Digit2;wait .23;tap Numpad6',None)}
 for key in sys.argv[2:]:
  if key=='offended':offended(sys.argv[1]+key)
  else:report(sys.argv[1]+key,*tasks[key])
