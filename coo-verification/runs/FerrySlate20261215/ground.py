from shadeplay import *
wall='../BeatingFloor20261215/old-wall-leg3'
bare='../BeatingFloor20261215/cistern-unchanged'
spread='../DewRinse20261215/nearberries-beside'
def compare(w,src,d,title,logtitle,shade=False,save=False):
 start(w,src)
 try:
  a=pose(src);rows=look(w,d,'choice');capture(w,'menu')
  assert title in ' '.join(rows)
  n.pick(w,rows,'examine')
  txt=capturetext(w,'examined')
  print('reader',txt[:250],flush=True)
  game(w)
  n.step(w,'tap F2;wait 0.3')
  log=capturetext(w,'log');print('record',log[-430:],flush=True)
  assert logtitle in log,(w,logtitle)
  if shade:assert cue in log.rsplit(logtitle,1)[1] and cue in txt
  game(w)
  if save:assert saved(w,w+'-same')==a
 finally:n.step(w,'quit')
if __name__=='__main__':
 import traceback
 for args in [('before-sand',wall,'Numpad9','You see the sand.','You see a sand.',True),('before-spread',spread,'Period','You see','You see')]:
  try:compare(*args)
  except Exception:traceback.print_exc()
