from equip import *
w='helmet';start(w,'mail-purchased');merchant(w,'52799');buy(w,'iron helmet','helmet');a=snap_save(w,'helmet-bought');q=a['field_ref'];print('cash',q(a['player'],'Drams'),[(i,b) for i,b,t in a['entries'].values() if b=='IronHelmet' and q(t,'InInventory')==a['pid']],flush=True);n.step(w,'quit')
