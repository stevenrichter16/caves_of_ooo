from dew import *
def trial(w,save='house-step',examine=True):
 start(w,save)
 try:
  watch(w);store(w,'in')
  if examine:
   rows=look(w,'Period','underfoot')
   if 'examine' in rows:
    n.pick(w,rows,'examine');print('read',n.snap(w,'now')[:32],flush=True)
   game(w)
  for j,k in enumerate(('D','Period','Period','Period','D')):
   n.step(w,'tap '+k+';wait 0.25');watch(w);store(w,'step'+str(j))
 finally:n.step(w,'quit')
def route(w):
 start(w,'house-bank')
 try:
  for j,k in enumerate(('Numpad9','Numpad3')):
   n.step(w,'tap '+k+';wait 0.27');watch(w);store(w,str(j))
  capture(w,'safe')
 finally:n.step(w,'quit')
if __name__=='__main__':trial('trapped');route('around')
