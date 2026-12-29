from make import *
def finish():
 w='first-batch';n.step(w,'rep 14 Down;wait 0.23');rows=n.snap(w,'oil-after-scroll');print('selected',rows,flush=True);assert 'make ward oil' in ' '.join(rows)
 capture(w,'ready-after-scrolling');n.step(w,'tap Enter;wait 0.4');print('after',n.snap(w,'immediate')[-24:],flush=True);close(w);n.archive(w,'one-made')
 items=carried('one-made');print(items,flush=True);assert sum(v[1] for v in items.values() if v[0]=='WardOil')==2
 n.step(w,'quit');start('continue-made','one-made');n.archive('continue-made','made-again');assert carried('made-again')==items;n.step('continue-made','quit')
if __name__=='__main__':finish()
