from equipped import *
def lift(w):
 n.step(w,'tap G;wait 0.28');watch(w)
 if 'input=Normal\n' not in state(w):
  rows=n.snap(w,'ground-pile');print('pile',rows[:15],flush=True);n.pick(w,rows,'rain-loosened');game(w)
 return arch(w,'returned')
def drywalk(w,src,first=24):
 start(w,src)
 try:
  check(src)
  n.step(w,f'rep {first} Period;wait 0.42');watch(w);s=arch(w,'afterwait')
  if any(bp=='RainClaySpoil' and damp for _,bp,_,_,damp in s[3]):return
  t=lift(w)
  if not any(bp=='RainClaySpoil' and loc=='pack' for _,bp,_,loc,_ in t[3]):return
  inspect(w,'rain-loosened','ready')
 finally:n.step(w,'quit')
if __name__=='__main__':drywalk('ambient','lighter-waited')
