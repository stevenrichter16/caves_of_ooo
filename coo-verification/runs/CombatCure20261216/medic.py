from relief import *
def control(w):
 m=w.split('-')[-1]
 with session(w):
  if m in ('panacea','healthy','antidote'):
   s,o=step(w,'cure-case '+m,'prep',True)
   s,o=use(w, 'panacea' if m=='panacea' else 'antidote','drink')
   if s.startswith('input=InventoryOpen'):s,o=step(w,'tap Escape','report',True)
  else:
   s,o=step(w,'remedy-case '+m,'prep',True)
   if m.startswith('venom'):s,o=step(w,'medic-dose '+m,'exposure',True)
   if m=='water':
    s,o=step(w,'tap Period','first')
    s,o=step(w,'tap Numpad4','report',True)
   else:
    s,o=step(w,'tap Period','report',True)
    if 'HealingTonic,Antidote' in o.split('MarlbackPatchbearer')[-1]:s,o=step(w,'tap Period','again',True)
  print('RESULT',w, [l for l in s.splitlines() if l.startswith('log:')][-7:],flush=True)
  assert s.startswith('input=Normal')
  n.archive(w,w+'-saved')
if __name__=='__main__':
 for w in sys.argv[1:]:control(w)
