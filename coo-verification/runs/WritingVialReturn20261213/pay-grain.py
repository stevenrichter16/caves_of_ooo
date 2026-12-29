from drive import *
import runpy
f=runpy.run_path(str(r/'finish-play.py'));w='grain-to-exchange';d=(r/'exchange-dir').read_text()
rows=(r/w/'exchange-grain-menu.labels.txt').read_text().splitlines()
step(w,'tap '+key(rows,'read the regional request')+';wait 0.3');print(snap(w,'native-grain-terms'),flush=True)
f['game'](w)
def actions(name):
 step(w,'tap C;tap '+d+';wait 0.3');return snap(w,name)
rows=actions('before-accept');step(w,'tap '+key(rows,'accept this request')+';wait 0.4');f['game'](w)
rows=actions('exchange-handover');print(rows,flush=True)
hand=next(l for l in rows if any(k in l.lower() for k in ('deliver','hand over','supply ','fulfill')))
step(w,'tap '+key(rows,hand)+';wait 0.4');f['game'](w);archive(w,'gantry-exchange-paid');print((r/w/'state.txt').read_text().split('see:')[0][:950],flush=True);step(w,'quit')
w='gantry-exchange-continue';f['launch'](w,'gantry-exchange-paid');archive(w,'gantry-exchange-paid-continued');step(w,'quit')
