from fog import *
def run(w,kind):
 if kind not in ('reload','wait'):
  go(w,kind)
  return
 with session(w,'new-leaf-save'):
  s,o=step(w,'wait .1','continued',True)
  assert 'agi20:dv8:raw-2:cf4' in o,(w,o)
  step(w,'tap Numpad4','directed',True)
  if kind=='reload':
   s,o=use(w,'absentmint','apply')
   if s.startswith('input=InventoryOpen'):step(w,'tap Escape','bag')
  else:step(w,'rep 4 Numpad4','out',True)
  if state(w).startswith('input=Normal'):n.archive(w,w+'-clean')
if __name__=='__main__':run('new-'+sys.argv[1],sys.argv[1])
