from drive import *
import runpy,json
f=runpy.run_path(str(r/'finish-play.py'));w='new-crew'
f['launch'](w,'at-buyer-after-one');d=follow(w,'15232','new-before-five');rows=chat(w,d,'counter-need');rows=choose(w,rows,'Trade','last-five')
step(w,'tap Tab;rep 6 Down;tap Enter;wait 0.2;tap A;wait 0.25');rows=snap(w,'payment');assert any(l.startswith('Sell 5 / 5') for l in rows),rows
step(w,'tap Y;wait 0.4');f['game'](w);archive(w,'funded-with-stamp');q=json.loads(cmd(r/'read-ledger.py',r/'funded-with-stamp'));print(q,flush=True);assert q['buyer']['Rounds']==1 and q['buyer']['Lots']==2 and q['drams']==21 and q['site']=={'stage':2,'at':2720,'until':5120,'method':11}
step(w,'quit')
