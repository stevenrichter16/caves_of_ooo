import runpy
from browse import *
lib=runpy.run_path(str(r/'counter-trip.py'))
w='walk-to-sill-counter'
start(w,'sill-packed')
try:
 d=approach(w,'52910');s=lib['stable'](w,'sill-counter')
 rows=lib['return_view'](w,d);print('sill',s,d,rows,flush=True);capture(w,'sill-old-offer')
finally:n.step(w,'quit')
w='select-the-spare-key'
start(w,'bought-satchel')
try:
 pack(w);select(w,'spare iron key')
 print(next(l for l in state(w).splitlines() if l.startswith('item menu')),flush=True)
 capture(w,'spare-key-item-menu');game(w);pack(w);select(w,'field satchel')
 n.cmd(r/'play.py','pick',w,'Stow from pack')
 stow={}
 exec((r/'counter-trip.py').read_text().split('def stow_screen(w):')[1].split('def stow(w):')[0].join(['def stow_screen(w):','']).replace('Stow hand sieve','Stow spare iron key'),dict(lib),stow)
 stow['stow_screen'](w);game(w);n.archive(w,'sill-packed-key')
 a=read(r/'sill-packed-key');f=a['field_ref'];keys=[(i,bp,a['entries'].get(f(b,'InInventory'),[''])[0]) for i,bp,b in a['entries'].values() if 'Key' in bp and a['entries'].get(f(b,'InInventory'),[''])[0]=='52775'];print('stowed',keys,flush=True);assert keys
finally:n.step(w,'quit')
