from grounddry import *
def findfire(w,src):
 start(w,src)
 try:
  d=approach(w,'15343');print('dir',d,flush=True);watch(w);arch(w,'fire')
  rows=n.cm(w,d,'site');print('site',rows[:32],flush=True);game(w)
  inspect(w,'rain-loosened','heater')
 finally:n.step(w,'quit')
if __name__=='__main__':findfire('tofire','before-wet-gathered')
