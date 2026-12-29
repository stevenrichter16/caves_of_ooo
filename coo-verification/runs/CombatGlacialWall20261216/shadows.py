from attempt import *
def compare(w,source,old,tag,delta):
 with session(w,source):
  s,o=step(w,'wait .35','continue',True)
  saved=(r/old/(tag+'.obs')).read_text().strip()
  assert o.split(' wet=')[0]==saved.split(' wet=')[0],(o,saved)
  if 'wet=' in saved:assert o==saved,(o,saved)
  s1,o1=step(w,'tap L;wait .2;rep 3 Numpad6;tap Numpad2;wait .25','look',True)
  print([x for x in s1.splitlines() if x.startswith(('cursor=','focus='))], flush=True)
  assert o1==o
  step(w,'tap Escape','back')
  if delta:step(w,'rep '+str(delta)+' Period','dry',True)
compare('old-ice-view','before-clear-save','before-clear','cast',0)
compare('live-water-view','live-thaw-again-melt-save','live-thaw-again','melt',3)
