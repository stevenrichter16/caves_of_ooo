from top import *
def horizon(w,src,steps,d='S',ignite=False):
 start(w,src)
 try:
  n.step(w,f'rep {steps} Period;wait 0.5');watch(w);n.archive(w,w+'-wait');stock(w+'-wait');a=look(w,d,'waiting');capture(w,'after-wait');game(w)
  if steps==1:return
  n.step(w,'tap Period;wait 0.35');n.archive(w,w+'-cooled');stock(w+'-cooled');rows=look(w,d,'cooled');capture(w,'cooled')
  if ignite:
   if 'ignite' in ' '.join(rows):
    n.pick(w,rows,'ignite');z=menu(w,'lights');use(w,z,'relight coals')
   else:use(w,rows,'relight coals')
   game(w);n.archive(w,w+'-relit');stock(w+'-relit');look(w,d,'relit');capture(w,'relit')
  game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 horizon('no-extra','t1-wait-ready',1)
 horizon('skip','t1-wait-ready',39)
 horizon('reserve','t1-wait-fed',38,ignite=True)
