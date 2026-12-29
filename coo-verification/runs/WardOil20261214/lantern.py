from make import *
def branch():
 w='one-for-sill';start(w,'made-again');rows=known(w,'52928','warden')
 rows=chooseLine(w,rows,'recipe and ward oil','offer');print('first',rows,flush=True)
 rows=chooseLine(w,rows,'reforge the lantern','steady');print('repaired',rows,flush=True);close(w);n.archive(w,'steady-light');print(carried('steady-light'),flush=True);assert sum(x[1] for x in carried('steady-light').values() if x[0]=='WardOil')==1
 n.step(w,'quit');w='continued-light';start(w,'steady-light');n.archive(w,'steady-continued');assert carried('steady-continued')==carried('steady-light');d=approach(w,'52884');rows=n.cm(w,d,'lit-lantern');print('light',rows,flush=True)
 if any('examine' in s for s in rows):n.pick(w,rows,'examine');print('reader',n.snap(w,'light-reader')[:30],flush=True);capture(w,'sill-after-continue')
 close(w);n.step(w,'quit')
if __name__=='__main__':branch()
