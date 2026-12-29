from landplay import *
def run(w):
 with session(w,'../CombatYard20261216/checked-haul-save') as j:
  a=state(j);(r/w/'before.txt').write_text(a)
  print(a[:180],flush=True)
  assert 'at=62,16 tick=497 hp=40' in a
  b=act(w,'tap I;wait .4','open')
  if 'inventory pane=1 ' in b:b=act(w,'tap Q;wait .4','gear')
  capture(w,'view')
  print((r/w/'view.labels.txt').read_text()[:690],flush=True)
  print([l[:168] for l in b.splitlines() if l.startswith(('inventory pane','rows','equip','UI Equipment'))][:4],flush=True)
  if 'inventory pane=0 ' in b:
   for i in range(1,13):
    c=act(w,'tap Down;wait .16','move'+str(i))
    labels=n.snap(w,'gear'+str(i))
    print([l[:85] for l in labels if 'hatchet' in l.lower() or 'turn' in l.lower()],flush=True)
    if 'hatchet' in ' '.join(labels).lower() and sum(1 for l in labels if 'hatchet' in l.lower())>=2:
     capture(w,'held')
     z=act(w,'tap E;wait 1.04','taken',True)
     print(place(z),packline(z),brief(z)[-5:],flush=True);break
if __name__=='__main__':run(sys.argv[1])
