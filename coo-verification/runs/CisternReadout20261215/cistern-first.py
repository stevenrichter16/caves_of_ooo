from walkforage import *
def scout(w,src,pt,moves):
 start(w,src)
 try:
  watch(w)
  n.step(w,'tap I;wait 0.29');print(next(l for l in state(w).splitlines() if l.startswith('slots:')),flush=True);game(w)
  for i,cmd in enumerate(moves):
   n.step(w,cmd+';wait 0.45')
   print(i,state(w).splitlines()[1][:115],flush=True)
   if 'hp=0 ' in state(w) or 'input=Normal' not in state(w):watch(w);break
  if 'at='+pt+' ' in state(w):
   n.archive(w,w+'-arrived')
   for k,d in enumerate(('W','Numpad7','Numpad9','Period')):
    rows=look(w,d,'site'+str(k))
    if 'examine' in ' '.join(rows).lower():
     n.pick(w,rows,'examine');print('details',capturetext(w,'reader'+str(k))[:419],flush=True)
    game(w)
  elif 'input=Normal' in state(w) and 'hp=0 ' not in state(w):n.archive(w,w+'-part')
 finally:n.step(w,'quit')
if __name__=='__main__':scout('rim-walk','../BrineRimDryCrust20261128/archives/ScrapedAtRim','75,17',['tap D;tap Numpad9']+['rep 7 D']*4+['rep 4 Numpad3'])
