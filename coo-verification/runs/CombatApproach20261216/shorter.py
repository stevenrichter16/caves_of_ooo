from reachlive import *
def study(j):
 with session(j,far) as w:
  a=act(w,'watch;yard kit;wait .29;charge;tap X;wait .24;rep 4 E;wait .31','shop')
  capture(j,'book')
  assert '> Cudgel' in (r/j/'book.labels.txt').read_text()
  b=act(w,'tap Enter;wait .18;tap Right;tap Enter;wait .26;rep 8 Down;wait .34','choose')
  capture(j,'pick')
  assert '> Charging Strike' in (r/j/'pick.labels.txt').read_text()
  c=act(w,'tap Enter;wait .18;tap Right;tap Enter;wait .28','learn')
  capture(j,'learned')
  z=act(w,'tap Escape;wait .25;charge','after')
  print((r/j/'charge.txt').read_text().splitlines()[-1],flush=True)
  assert 'Cudgel_ChargingStrike' in (r/j/'charge.txt').read_text() and mode(z)=='Normal'
  n.archive(j,'shorter-card-save')
def trial(w,case):
 branch='north-save' if case=='hostile' else 'yard-save'
 with session(w,branch) as j:
  a=act(w,'watch;charge','before')
  prep={'hostile':'stage-charge Cudgel north;','hidden':'yard hidden;','near':'yard near;','empty':'yard aside;','lacking':'yard drop;'}.get(case,'')
  go='tap Digit4;wait .24;tap Numpad4'
  if case=='hostile': go='tap Digit3;wait .24;tap Numpad8'
  if case=='pad':go='tap Digit4;wait .28;paddirected -1 0 South stick'
  z=act(w,prep+'wait .34;charge;'+go+';wait .85;charge','ask',True)
  print(w,mode(z),place(z),who(z),brief(z)[-5:],flush=True)
  if mode(z)=='AwaitingAttackConfirm':
   capture(w,'question')
   choose={'no':'tap Escape','near':'tap N','pad':'pad East','stale':'yard aside;wait .25;tap Y','yes':'tap Y','gear':'yard drop;wait .25;tap Y','lost':'yard hidden;wait .25;tap Y'}.get(case,'tap N')
   z=act(w,choose+';wait 1.1;charge','result',True)
   print('choice',case,mode(z),place(z),who(z),brief(z)[-4:],flush=True)
  else:(r/w/'result.txt').write_text(z)
  print((r/w/'charge.txt').read_text().splitlines()[-1],flush=True)
  if mode(z)=='Normal':n.archive(j,j+'-save')
if __name__=='__main__':
 for x in sys.argv[1:]:
  if x=='study':study('study-yard')
  else:trial(*x.split(':'))
