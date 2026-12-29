from rangeplay import *
w='outfit-first'
start(w,'marsh-out')
try:
 for key,name in [('tap I','wardrobe'),(';wait 0.24;'.join(['tap Tab']*5),'outfits'),('tap Escape','back')]:
  n.step(w,key+';wait 0.45')
  st=state(w);(r/w/(name+'.txt')).write_text(st)
  print(name,st.splitlines()[:2],flush=True)
  print(' '.join(x[:1500] for x in st.splitlines() if x.startswith(('inventory pane','UI Inventory','UI Pack','UI Equipment','slots:','UI Loadout')))[:1534],flush=True)
finally:n.step(w,'quit')
