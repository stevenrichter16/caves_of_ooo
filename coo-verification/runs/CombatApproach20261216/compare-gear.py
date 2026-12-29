from landplay import *
def probe(w,do):
 with session(w,'../CombatYard20261216/checked-haul-save') as j:
  a=state(w);(r/w/'before.txt').write_text(a);assert 'tick=497 hp=40' in a
  if do=='wait':b=act(w,'tap Period;wait .60','pass')
  else:
   h=act(w,'tap I;wait .34;tap Down;wait .4','held')
   assert 'inventory pane=0 equip=4' in h and '12$ [E]' in h
   b=act(w,('tap E;wait .5;' if do=='remove' else '')+'tap Escape;wait .62','close')
  print(do,mode(b),place(b),packline(b),brief(b)[-4:],flush=True)
  assert mode(b)=='Normal'
  if do=='remove':assert 'hatchet' in packline(b)
  if do=='cancel':assert 'hatchet' not in packline(b)
  n.archive(w,w+'-save')
for do in ['remove','cancel','wait']: probe('gear-proof-'+do,do)
