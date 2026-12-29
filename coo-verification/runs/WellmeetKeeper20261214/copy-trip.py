from visit import *
w='ask-scribe'
start(w,'../WardOil20261214/steady-continued')
rows=known(w,'53065','scribe')
print('scribe',rows,flush=True);rows=chooseLine(w,rows,'Trade','books')
print('wares',rows,flush=True)
item=next((t for t in rows if 'copy' in t.lower() and 'grimoire' in t.lower()),None)
if item: buy(w,item,'grimoire')
else: close(w)
a=snap_save(w,'met-scribe');print('got',[(i,bp) for i,bp,b in a['entries'].values() if bp=='GrimoireCopy' and a['field_ref'](b,'InInventory')==a['pid']],flush=True)
n.step(w,'quit')
