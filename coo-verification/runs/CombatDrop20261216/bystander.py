from chase import *
def observe(pre,action,visibility,repeat):
 w=pre+'-'+action+'-'+visibility
 with session(w,'../CombatGear20261216/proof-cancel-save') as j:
  a=state(w);assert 'tick=497' in a
  b=act(w,'yard-pursuit '+action+' '+visibility+';wait .35','start',False)
  print((r/w/'scene.txt').read_text(),flush=True)
  z=act(w,'tap Period;wait .68;check-pursuit','waited',True)
  show('waited',z)
  print((r/w/'after.txt').read_text(),flush=True)
  print('audit', [l for l in brief(z) if 'Copperstripe' in l],flush=True)
  n.archive(w,w+'-save')
 if repeat:
  with session(w+'-again',w+'-save') as j:
   b=act(j,'check-pursuit','continued',False)
   print((r/j/'after.txt').read_text(),flush=True)
   assert snapshots(z)==snapshots(b)
   n.archive(j,w+'-resaved')
   u=act(j,'tap Period;wait .63;check-pursuit','further',False);show('further',u)
   print((r/j/'after.txt').read_text().splitlines()[-1],flush=True)
  assert check(w+'-save')==check(w+'-resaved')
if __name__=='__main__':
 prefix=sys.argv[1]
 for key in sys.argv[2:]:
  action,visibility=key.split('-')
  observe(prefix,action,visibility,prefix.startswith('fixed'))
