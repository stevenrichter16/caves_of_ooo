from courtesy import *
def snapshots(a):
 return (place(a),packline(a),sorted(l for l in a.splitlines() if l.startswith('actor: ')))
def check(w,src,cmd,decision=None):
 with session(w,src) as j:
  a=state(w);(r/w/'initial.txt').write_text(a)
  c=act(w,cmd+';wait .62','pointed')
  print(w,brief(c)[-2:],flush=True)
  if decision:
   capture(w,'question')
   print(w,[l[:240] for l in c.splitlines() if 'Confirm attack' in l],flush=True)
   assert mode(c)=='AwaitingAttackConfirm' and snapshots(a)==snapshots(c)
   assert 'Dovrin Ternfold' in c and 'Use ' in c and 'CD34' not in c
   b=act(w,decision+';wait 1.25','end',True)
  else:
   b=c;capture_scene(w,'end');(r/w/'end.txt').write_text(b)
  print('result',w,mode(b),place(b),brief(b)[-9:],flush=True)
  assert mode(b)=='Normal'
  if 'cancel' in w or 'free' in w:
   assert snapshots(a)==snapshots(b) and 'CD34' not in b
   assert 'Dovrin Ternfold, farmer at 69,12 HP 20/20' in b
   assert not any('reputation' in l for l in brief(b))
  elif src==near:
   assert 'tick=3620' in b and 'CD34' in b and any('(Flurry)' in l and 'sari-snake' in l for l in brief(b))
  else:
   assert 'tick=2500' in b and 'CD34' in b and any('(Flurry)' in l and 'Dovrin' in l for l in brief(b))
  if 'pad' in w or 'empty' in w:return
  n.archive(w,w+'-save')
 with session(w+'-again',w+'-save') as j:
  e=state(j);(r/j/'continued.txt').write_text(e)
  print('continued',w,place(e),[l for l in e.splitlines() if 'actor: Dovrin Ternfold' in l],flush=True)
  assert mode(e)=='Normal' and snapshots(e)==snapshots(b)
  assert ('CD34' in b)==('CD34' in e)
  if 'cancel' in w:
   again=act(j,'tap Digit1;wait .23;tap Numpad6','second')
   assert mode(again)=='AwaitingAttackConfirm' and 'Shank' in again
   after=act(j,'tap N','no')
   assert mode(after)=='Normal' and snapshots(after)==snapshots(e)
if __name__=='__main__':
 tasks={
 'cancel':(farmer,'tap Digit2;wait .3;tap Numpad6','tap Escape'),
 'allow':(farmer,'tap Digit2;wait .3;tap Numpad6','tap Y'),
 'enemy':(near,'tap Digit2;wait .27;tap Numpad2;wait .82'),
 'pad-cancel':(farmer,'tap Digit1;wait .23;paddirected 1 0 South aim','pad East'),
 'pad-allow':(farmer,'tap Digit2;wait .23;paddirected 1 0 South aim','pad South'),
 'empty-free':(farmer,'tap Digit2;wait .28;tap Numpad2'),
 'direction-free':(farmer,'tap Digit2;wait .28;tap Escape')}
 for key in sys.argv[2:]:check(sys.argv[1]+key,*tasks[key])
