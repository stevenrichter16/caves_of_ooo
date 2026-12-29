from grounddry import *
def canopy(w,src):
 start(w,src)
 try:
  for step in ['D','Numpad9','W']:
   n.step(w,'tap '+step+';wait 0.2');watch(w)
  a=arch(w,'under')
  if a[2]==(60,9):
   rows=n.cm(w,'W','frame');print('frame',rows[:18],flush=True);game(w)
  o=inspect(w,'rain-loosened','shelter')
  if any('air out' in x.lower() for x in o):
   pack(w);select(w,'rain-loosened');paidkeys(w,'air out');game(w);watch(w);arch(w,'aired')
   inspect(w,'rain-loosened','sheltered')
  else:
   n.step(w,'rep 29 Period;wait 0.45');watch(w);arch(w,'wait')
 finally:n.step(w,'quit')
if __name__=='__main__':canopy('canopy','lighter-gathered')
