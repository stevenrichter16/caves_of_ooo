from peace import *
def commit(w,tag,s):
 assert mode(s)=='Normal',mode(s)
 (r/w/'saved.txt').write_text(s)
 (r/w/'saved.order').write_text(line(w,tag)+'\n')
 n.archive(w,w+'-save')
def confirm(w,base):
 z=obs(w,'watch;wait .2','continued')
 a=(r/base/'saved.txt').read_text()
 assert snapshots(a)==snapshots(z),(snapshots(a),snapshots(z))
 assert line(w,'continued')==line(base,'saved'),(line(w,'continued'),line(base,'saved'))
 n.archive(w,w+'-resaved')
 assert check(base+'-save')==check(w+'-resaved')
 (r/w/'match.txt').write_text('New process Continue matched tick, HP, cell, visible actors, liquid ID, coating amount, source, wet duration and acid resistance. Pack and worn equipment matched on re-save.\n')
 return z
def prove(w,op,src=None):
 if src is not None: seed=src+'-save'
 elif op.startswith('stay'):seed='../CombatOrders20261216/defend-save'
 else:seed='old-follow-save'
 with session(w,seed) as j:
  if src is not None:confirm(w,src)
  if op=='check':return
  if op.startswith('stay'):
   a=obs(w,'watch;teach-calm;withdraw 38 8;wait .23','ready')
  elif src is None:
   a=obs(w,'watch;wait .2','ready')
  if src is None:
   if op in ['long','stay-clean']:obs(w,'clean-wound;wait .2','treated')
   a=obs(w,'tap Digit6;wait .25','aim')
   b=obs(w,'tap '+('Escape' if op=='cancel' else 'Numpad9')+';wait .54','cast',True)
   if op=='cancel':
    assert mode(a)=='AwaitingDirection' and snapshots(a)==snapshots(b) and line(w,'aim')==line(w,'cast')
    z=obs(w,'tap A;wait .35','step',True);commit(w,'step',z);return
   assert 'becomes peaceful' in b and 'peace=1/50/True' in line(w,'cast'),line(w,'cast')
   if op.startswith('stay'):
    z=obs(w,'tap Period;wait .36','wait1',True)
    log(w);commit(w,'wait1',z)
   else:
    commit(w,'cast',b)
   return
  if op=='walk':
   for i in range(1,6):z=obs(w,'tap A;wait .24','walk'+str(i),i==5)
   commit(w,'walk5',z);log(w)
  if op=='rival':
   a=obs(w,'arrival 37 7;wait .32','arrival')
   for i in range(1,9):
    z=obs(w,'tap Period;wait .25','wait'+str(i))
    if (r/w/'contacts.txt').exists() and '10070 Kesset Lowbank, scribe' in (r/w/'contacts.txt').read_text() and any(x.startswith('10070 ') for x in (r/w/'contacts.txt').read_text().splitlines()):break
    if '10070=' not in line(w,'wait'+str(i)):break
   commit(w,'wait'+str(i),z);log(w)
  if op=='hit':
   b=obs(w,'chip 0;wait .2','zero')
   assert line(w,'zero')==line(w,'continued')
   z=obs(w,'tap Digit5;wait .28;tap Numpad9;wait .65','bolt',True)
   commit(w,'bolt',z);log(w)
  if op=='hp':
   z=obs(w,'chip 1;wait .22','hurt')
   assert 'peace=2/50/True' not in line(w,'hurt')
   z=obs(w,'tap Period;wait .22','resume',True)
   commit(w,'resume',z);log(w)
if __name__=='__main__':
 for spec in sys.argv[1:]:
  print('RUN',spec,flush=True); prove(*spec.split(':'))
