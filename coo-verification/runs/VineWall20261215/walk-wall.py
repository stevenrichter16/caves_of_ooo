from walkforage import *
def walk(w,source,points):
 start(w,source)
 try:
  watch(w);n.step(w,'tap I;wait 0.26');print(next(l for l in state(w).splitlines() if l.startswith('slots:')),flush=True);game(w)
  for j,(x,y) in enumerate(points):
   moves=n.cmd(r/'walk.py',r/source,str(x),str(y)).strip()
   print(j,moves,flush=True)
   for i in range(0,len(moves.split(';')),4):
    keys=';'.join(moves.split(';')[i:i+4]);n.step(w,keys+';wait 0.4')
    print(state(w).splitlines()[1][:135],flush=True)
    if 'hp=0 ' in state(w) or 'input=Normal' not in state(w):watch(w);return
   source=w+'-leg'+str(j);n.archive(w,source)
   if f'at={x},{y} ' not in state(w):watch(w);return
  for key,t in [('W','roll'),('Numpad9','covered'),('Period','open')]:
   rows=look(w,key,t);game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':walk('old-wall','../WorkshopShift20261213/earned-working-box',[(21,14),(34,14),(46,6),(60,4)])
