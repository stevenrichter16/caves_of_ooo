from make import *
def finish():
 w='tally-oil';rows=n.snap(w,'before-paying');rows=chooseLine(w,rows,'Hand over 3 ward oil','given-oil');print('given',rows,flush=True);close(w);n.archive(w,'paid-kelmra')
 print('after payment',carried('paid-kelmra'),flush=True);assert not any(v[0]=='WardOil' for v in carried('paid-kelmra').values())
 rows=known(w,'69310','return-report');print('report',rows[-29:],flush=True)
 opt=next(s for s in rows if "It's done" in s or 'report back' in s.lower());rows=chooseLine(w,rows,opt,'collect');print('collect',rows,flush=True);rows=chooseLine(w,rows,'collect reward','done');capture(w,'quiet-reward');print('paid',rows,flush=True);close(w);n.archive(w,'dim-finished');n.step(w,'quit')
 w='reload-dim';start(w,'dim-finished');rows=known(w,'69310','kelmra-after-continue');print('after Continue',rows,flush=True);close(w);n.archive(w,'dim-continued');n.step(w,'quit')
if __name__=='__main__':finish()
