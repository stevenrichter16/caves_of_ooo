from verifybog import *
priorpath='../PeatWater20261215/'
caught=priorpath+'second-passed'
def verify_state(w,tick=3500,hp='35/40',remaining=2,root=True):
 t=store(w,'end')
 assert t[:3]==(tick,(59,16),hp) and t[3]=={'RootedEffect':root,'AcidicEffect':False,'WetEffect':True},t
 print('volumes',counts(w+'-end'),flush=True);assert counts(w+'-end')=={'8822':60,'10327':66,'10346':remaining}
def action(w,via):
 start(w,caught)
 try:
  watch(w)
  if via=='C':
   rows=look(w,'Period','feet');capture(w,'here')
   assert 'rinse acid' in ' '.join(rows).lower()
   n.pick(w,rows,'examine');print('reader',n.snap(w,'what')[:14],flush=True);capture(w,'help');game(w)
   rows=look(w,'Period','again');n.pick(w,rows,'rinse acid')
  else:
   pack(w);select(w,'tonic flask');print('glass',itemopts(w)[:8],flush=True);capture(w,'glass')
   game(w);assert store(w,'back')[:3]==(3490,(59,16),'35/40');assert counts(w+'-back')['10346']==4
   pack(w);select(w,'tonic flask');n.cmd(r/'play.py','pick',w,'rinse acid')
  watch(w);game(w);verify_state(w)
  rows=look(w,'Period','clean');assert 'rinse acid' not in ' '.join(rows).lower()
 finally:n.step(w,'quit')
def resume(w,src):
 start(w,src)
 try:
  watch(w);s=store(w,'start');assert s==observe(src) and counts(w+'-start')==counts(src)
  n.step(w,'tap D;wait 0.22');watch(w)
  n.step(w,'rep 3 Period;wait 0.24');watch(w);verify_state(w,3530,root=False)
  n.step(w,'tap D;wait 0.26');watch(w);t=store(w,'out');assert t[:3]==(3540,(60,16),'35/40') and not t[3]['AcidicEffect']
 finally:n.step(w,'quit')
if __name__=='__main__':
 action('feet','C');action('glass','bag');resume('escape','glass-end')
