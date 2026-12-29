from bog import *
def take(w,key,kind,bagFirst):
 start(w,'reedbank-drank')
 try:
  if bagFirst:
   pack(w);select(w,'tonic flask');print('choose',itemopts(w),flush=True)
   n.cmd(r/'play.py','pick',w,'fill with '+kind)
  else:
   rows=look(w,key,'world');n.pick(w,rows,'fill with '+kind)
  watch(w);game(w);store(w,'filled');bag(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 take('peat-C','A','water',False)
 take('peat-pack','A','water',True)
 take('mire-pack','Numpad7','bog mire',True)
