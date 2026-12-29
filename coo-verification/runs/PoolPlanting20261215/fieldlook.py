from wet import *
def near(w,src,d):
 start(w,src)
 try:
  for i,k in enumerate(('plant a seed','make camp')):
   rows=n.cm(w,d,'start'+str(i));print(src,d,k,rows[:26],flush=True)
   if any(k in t.lower() for t in rows):
    n.pick(w,rows,k);print('opened',capturetext(w,'opt'+str(i))[:579],flush=True)
    n.step(w,'tap Down;wait 0.18');print('next',n.snap(w,'more'+str(i))[-6:],flush=True)
   game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 near('view-pool','earlier-in','Period');near('view-land','split-acid','Period');near('view-west','split-acid','A')
