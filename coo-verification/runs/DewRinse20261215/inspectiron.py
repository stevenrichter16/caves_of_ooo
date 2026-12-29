from walkgrove import *
def beside(w,src,kind='ChoirIronVein',pay=False):
 start(w,src)
 try:
  a=read(r/src);ident='78931' if kind=='TepuiboneVein' else entities(a,kind)[0][0]
  d=approach(w,ident);print('direction',d,flush=True);log(w)
  n.archive(w,w+'-beside');veins(w+'-beside')
  rows=n.cm(w,d,'initial');print(rows[:13],flush=True)
  row(w,rows,'harvest','warning')
  n.pick(w,rows,'examine');print('examined',capturetext(w,'examined')[:620],flush=True)
  game(w);n.archive(w,w+'-back');veins(w+'-back')
  if pay:
   rows=n.cm(w,d,'again');n.pick(w,rows,'harvest');log(w);game(w);n.archive(w,w+'-paid');veins(w+'-paid')
 finally:n.step(w,'quit')
if __name__=='__main__':beside('grove','east-landing',pay=True)
