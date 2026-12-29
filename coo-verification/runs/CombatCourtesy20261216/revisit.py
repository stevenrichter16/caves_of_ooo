from live import *
def visit(w):
 with session(w,'game-cancel-save') as j:
  a=state(w)
  ui=act(w,'tap M;wait .42','list')
  assert mode(ui)=='AbilityManagerOpen'
  q=act(w,'tap Enter;wait .4;tap Numpad6;wait .46','question')
  print([l[:172] for l in q.splitlines() if 'Confirm attack' in l],flush=True)
  assert mode(q)=='AwaitingAttackConfirm' and 'Use Flurry on Dovrin' in q and snapshots(q)==snapshots(a)
  b=act(w,'tap N','cancel')
  assert mode(b)=='Normal' and snapshots(a)==snapshots(b)
  rows=n.chat(w,'Numpad6','friend')
  print('contact',rows[:10],flush=True)
  data=n.choose(w,rows,'Trade','shop')
  capture(w,'trade')
  v=state(w);(r/w/'shop.txt').write_text(v)
  print('trade',place(v),mode(v),data[:18],flush=True)
  assert 'Trade' in mode(v) and 'Dovrin Ternfold' in ' '.join(data)
if __name__=='__main__':visit(sys.argv[1])
