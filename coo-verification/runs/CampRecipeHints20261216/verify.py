from rec import *
def views(w,src,theme):
 ls=steampage(w,src,7 if theme=='full' else 11)
 if theme=='split':
  assert 'NEARBY SUPPLIES' in ls and any('Take ' in v for v in ls) and '1 / 1' in ls and '0 / 1' in ls
  capture(w,'box-hint')
  n.step(w,'tap F1;wait .3')
  print('details',n.snap(w,'inspect')[:31])
  n.step(w,'tap Escape;wait .24;tap Escape;wait .24;quit')
 elif theme=='carry':
  assert 'NEARBY SUPPLIES' not in ls and '1 / 1' in ls
  n.step(w,'tap Escape;wait .23;quit')
 else:
  assert 'NEARBY SUPPLIES' in ls and 'At box' in ls
  capture(w,'offer')
  n.step(w,'tap Enter;wait .22;pantry')
  print('after Enter',n.snap(w,'advice')[-3:],oset(w))
  assert 'tick=4310' in oset(w)
  n.step(w,'tap Escape;wait .22')
  menu=n.cm(w,'A','box')
  print(menu[:24],flush=True)
  assert 'make hearth nozzle' in menu
  idx=menu.index('make hearth nozzle')
  count=sum(1 for label in menu[:idx] if len(label)==1)-1
  n.step(w,'rep '+str(count)+' Down;wait .25')
  print('chosen',n.snap(w,'boxrecipe')[-4:],flush=True)
  assert '2 fire clay' in ' '.join(n.snap(w,'confirm'))
  capture(w,'nozzle')
  n.step(w,'tap Enter;wait .4;pantry')
  print(state(w)[:200])
  text=(r/w/'pantry.txt').read_text().splitlines()[-1]
  print(text[-165:]);assert 'HearthNozzle' in text.split('holds=')[1] and 'FireClay' not in text and 'IronSpike' not in text
  assert 'tick=4320' in oset(w)
  n.archive(w,'nozzle-after-'+w)
  n.step(w,'quit')
def continued(w,src):
 start(w,src);n.step(w,'pantry;tap C;tap A;tap O;wait .33')
 labels=n.snap(w,'contents')
 print('reopened',oset(w),labels[:23])
 assert 'hearth nozzle' in labels
 capture(w,'finished')
 n.step(w,'tap Escape;wait .24;quit')
if __name__=='__main__':
 views('top','read-full','full')
 continued('proof','nozzle-after-top')
 views('partial','split-stock','split')
 views('complete','carried-stock','carry')
