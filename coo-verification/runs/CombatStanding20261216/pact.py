from scene import *
import contextlib
ident='concernguest:firsttent.clan:host'
@contextlib.contextmanager
def entered(w,save):
 start(w,save)
 try:yield
 finally:n.step(w,'quit')
def clear(w):
 for i in range(4):
  v=state(w).splitlines()[0]
  if v=='input=Normal':return
  if 'Announcement' in v:n.step(w,'tap Enter;wait .22')
  else:n.step(w,'tap Escape;wait .24')
 assert state(w).startswith('input=Normal'),state(w)[:137]
def accept(w):
 with entered(w,'old-start'):
  o=readout(w,'before')
  assert ident not in o
  a=n.chat(w,direction(o,'TentRightHost'),'host')
  b=n.choose(w,a,'Is something wrong','proposal')
  n.step(w,'wait .95')
  readout(w,'pitch',True)
  b=n.snap(w,'pitch-done')
  if '1 / 2' in b:n.step(w,'tap Right;wait 1.3')
  c=n.dialog(w,'terms');print('terms',c[:16],flush=True)
  readout(w,'offer',True)
  for i in range(3):
   n.step(w,'tap '+ n.key(c,'see to it')+';wait .55')
   if 'state=Working' in readout(w,'accept'+str(i)):break
  clear(w)
  o=readout(w,'present',True)
  n.archive(w,w+'-working')
  assert o.count(ident)==1 and 'hosted=0' in o and 'state=Working' in o
def inspect(w,save):
 with entered(w,save):
  o=readout(w,'resume',True)
  n.archive(w,w+'-saved')
  assert o.count(ident)==1
def act(w,save,mode):
 with entered(w,save):
  o=readout(w,'resume')
  assert o.count(ident)==1
  a=approach(w,ident)
  o=readout(w,'beside',True)
  print('direction',a,flush=True)
  if mode=='veto':n.step(w,'truce-veto')
  for tag in (['cancel','decline','retry'] if mode=='veto' else ['protect']):
   n.step(w,('truce-allow;' if tag=='retry' else '')+'tap Digit3;wait .18')
   readout(w,tag+'-target')
   n.step(w,'tap '+('Escape' if tag=='cancel' else a)+';wait .5')
   now=readout(w,tag,True)
   print([s[:142] for s in state(w).splitlines() if s.startswith('log:')][-5:],flush=True)
   if tag in ('decline','cancel'):assert now==o,(now,o)
   else:
    assert 'hosted=1' in now and 'cloth=2699' in now,now
    if mode!='veto':
     clear(w);n.archive(w,w+'-oath')
def report(w,save):
 with entered(w,save):
  o=readout(w,'resume',True)
  assert 'hosted=1' in o and 'cloth=2699' in o
  a=approach(w,'21978')
  b=n.chat(w,a,'return')
  print(b[-19:],flush=True)
  a=n.choose(w,b,'clan at the poles','report')
  print(a[:26],flush=True)
  n.step(w,'wait .8');readout(w,'report-state',True)
  clear(w);n.archive(w,w+'-end')
if __name__=='__main__':globals()[sys.argv[1]](*sys.argv[2:])
