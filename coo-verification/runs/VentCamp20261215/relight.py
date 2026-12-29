from top import *
def light(w,src,d):
 start(w,src)
 try:
  a=look(w,d,'cold')
  if any('ignite' in s for s in a):n.pick(w,a,'ignite');a=menu(w,'sources')
  source=next(x for x in ['flint striker','relight coals','fire-moss'] if any(x in s for s in a))
  use(w,a,source);game(w);n.archive(w,w+'-lit');stock(w+'-lit');look(w,d,'lit');capture(w,'flame');game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':light('fire-restored','again-cold','S')
