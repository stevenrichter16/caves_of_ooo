from wet import *
def pool(w,which,action):
 start(w,which+'-dry')
 try:
  n.step(w,'tap Numpad1;wait 0.26');n.archive(w,w+'-in');s=amount(w+'-in')
  assert s[0][0]==2750 and s[0][1]==(49,17)
  rows=n.cm(w,'Period','c');print('C',rows[:24],flush=True);game(w)
  opts=flask(w,1);print('transfers',[v for v in opts if 'transfer' in v],flush=True)
  if action=='transfer':
   assert not any('rinse' in v for v in opts)
   choose(w,'transfer water');n.step(w,'rep 6 Down;wait 0.17');capturetext(w,'same-rows');n.step(w,'rep 6 Up;tap Enter;wait 0.32');game(w)
  else:paid(w,'rinse acid')
  n.archive(w,w+'-out');s=amount(w+'-out');log(w)
  if action=='transfer':
   if s[2]==0 or s[1]==0:return
   opts=flask(w,1);print('after transfer',str(opts)[:278],flush=True)
   if 'rinse acid' in str(opts):
    paid(w,'rinse acid');n.archive(w,w+'-second');amount(w+'-second');log(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 pool('earlier','split','transfer')
 pool('whole','together','rinse')
