from drive import *
import runpy
f=runpy.run_path(str(r/'finish-play.py'));w='grain-to-exchange';f['launch'](w,'bowl-active-and-supplied')
d=follow(w,'11604','beside-grain-buyer');(r/'exchange-dir').write_text(d)
s=step(w,'tap C;tap '+d+';wait 0.4');rows=snap(w,'exchange-grain-menu');print(rows,flush=True)
