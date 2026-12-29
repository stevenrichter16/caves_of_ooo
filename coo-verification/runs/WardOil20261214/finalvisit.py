from make import *
def work():
 w='still-final';start(w,'at-still');rows=n.cm(w,'S','ready-still')
 print('first page',rows,flush=True); assert any('make ward oil' in t.lower() for t in rows)
 capture(w,'ward-on-first-page');n.pick(w,rows,'make ward oil');close(w);n.archive(w,'final-c-batch')
 assert carried('final-c-batch')==carried('made-again');n.step(w,'quit')
def report():
 w='final-quiet';start(w,'paid-kelmra');rows=known(w,'69310','resumed')
 rows=chooseLine(w,rows,'About before the dim','pending');print('saved delivery',rows,flush=True)
 joined=' '.join(rows).lower();assert '[x]' in joined and 'next turn' in joined and 'giving this up' not in joined
 capture(w,'acknowledged-delivery');close(w);n.step(w,'tap Period;wait 0.3');rows=known(w,'69310','report');print('next turn',rows,flush=True)
 opt=next(t for t in rows if "it's done" in t.lower() or 'report back' in t.lower())
 rows=chooseLine(w,rows,opt,'reward');print('quoted reward',rows,flush=True);capture(w,'ward-reward')
 rows=chooseLine(w,rows,'collect reward','awarded');print('claimed reward',rows,flush=True);close(w);n.archive(w,'dim-finished');n.step(w,'quit')
 w='after-quiet';start(w,'dim-finished');rows=known(w,'69310','after')
 print('fresh continue',rows,flush=True);assert not any("it's done" in t.lower() or 'About before the dim' in t or 'collect reward' in t.lower() for t in rows)
 close(w);n.archive(w,'dim-continued');n.step(w,'quit')
if __name__=='__main__':work();report()
