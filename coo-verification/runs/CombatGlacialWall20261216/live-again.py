from attempt import *
import hashlib
def inventory(path):
 a=read(path);p=a['pid'];f=a['field_ref'];e=a['entries']
 return dict(metadata=[a['metadata'][k] for k in ('Turn','ActiveZoneID','HPSummary')],cell=a['cells'][p],
  currency=f(a['player'],'Drams'),items=sorted((i,bp,f(b,'StackCount') or 1,f(b,'Volume')) for i,bp,b in e.values() if f(b,'InInventory')==p),equipped=sorted((i,bp) for i,bp,b in e.values() if f(b,'Equipped')==p))
def resume(role,kind='cast',suffix=''):
 src='live-'+role;w=src+'-again'+suffix;old=src+'-save'+suffix
 with session(w,old):
  s,o=step(w,'wait .18','continued',True)
  original=(r/src/(kind+'.obs')).read_text().strip()
  if o!=original: print('OLD',original,'NEW',o,flush=True)
  n.archive(w,w+'-resave')
  a,b=inventory(r/old),inventory(r/(w+'-resave'))
  (r/w/'inventory.json').write_text(json.dumps([a,b],indent=1))
  assert a==b, (a,b)
  assert o==original,(original,o)
  initial=(r/src/(kind+'.txt')).read_text()
  for flag in ['effects=','subject ','patch frame=']:
   assert sorted(l for l in s.splitlines() if l.startswith(flag))==sorted(l for l in initial.splitlines() if l.startswith(flag)),flag
  if role=='thaw':
   step(w,'rep 6 Period','last-ice',True)
   step(w,'tap Period','melt',True)
   n.archive(w,w+'-melt-save')
   step(w,'rep 2 Period','damp',True)
   step(w,'tap Period','dry',True)
  elif role=='clear':
   a,b=step(w,'tap Numpad4','follow',True)
   assert b==(r/src/'retreat.obs').read_text().strip()
if __name__=='__main__':resume(*sys.argv[1:])
