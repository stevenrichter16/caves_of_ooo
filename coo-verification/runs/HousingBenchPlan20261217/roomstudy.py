from hut import *
src='../HousingRoom20261217/arrival-wood'
def event(w,key,tag):
 do(w,key)
 record(w,tag)
 print([v for v in state(w).splitlines() if v.startswith('log:')][-2:],flush=True)
def yardwork(w,k):
 t=now(w)
 a=menu(w,k,'make')
 b=choose(w,a,'make steam condenser','working')
 if b:print('options:',b,flush=True);return b
 record(w,'worked')
 assert now(w)==t+10 and 'SteamCondenserx1' in held(w) and 'IronSpike' not in held(w)
def little(w):
 start(w,src)
 do(w,'wait .1')
 for i,d in enumerate(order):
  fit(w,0,*d)
 fit(w,0,0,-1,'hinged timber door','door')
 move(w,0,0)
 turnDoor(w,'W','close','shut')
 place(w,0,0,1,0,'camp bench','table')
 place(w,0,0,1,1,'camp box','stock')
 n.step(w,'scene small')
 n.archive(w,w+'-ready')
 yardwork(w,'Numpad3')
if __name__=='__main__':little('compact')
