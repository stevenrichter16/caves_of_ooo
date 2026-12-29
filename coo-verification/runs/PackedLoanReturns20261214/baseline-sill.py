import runpy
from browse import *
from outfit import close
lib=runpy.run_path(str(r/'counter-trip.py'))
w='old-sill-talk';start(w,'sill-counter')
try:
 rows=lib['return_view'](w,'Numpad3');assert 'Here you are.' in rows, rows
 capture(w,'old-sill-offer');n.pick(w,rows,'Here you are.');close(w)
 a=lib['stable'](w,'old-sill-unpaid');assert a['ink']==39 and a['HandSieve']==('95219','52775',True);print('old-sill',a,flush=True)
finally:n.step(w,'quit')
