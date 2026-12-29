from fog import *
def post(w,src,at):
 with session(w,src):
  s,o=step(w,'wait .2','continue',True)
  assert o.startswith(at+' ') and 'agi22:dv11:raw0:cf:' in o,o
  print('stock',[l for l in s.splitlines() if l.startswith('pack:')],flush=True)
  n.archive(w,w+'-resaved')
def old(w):
 with session(w,'old-both-save'):
  s,o=step(w,'tap L','read',True)
  assert 'agi20:dv8:raw-2:cf' in o and 'Lower Agility and dodge' in o,o
  step(w,'tap Escape','leave')
  for i in range(2):step(w,'tap Period','hold'+str(i),True)
  s,o=step(w,'rep 6 Numpad4','out',True)
  assert 'agi22:dv11:raw0:cf:' in o,o
def clean():
 post('cure-kept','new-reload-clean','3850')
 post('natural-kept','new-wait-clean','3880')
if __name__=='__main__':
 old('older-fog');clean()
