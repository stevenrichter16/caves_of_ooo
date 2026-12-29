from drive import *
import runpy,json
f=runpy.run_path(str(r/'finish-play.py'));w='ledger-before'
def read(s): return json.loads(cmd(r/'read-ledger.py',r/s))
def state():return (r/w/'state.txt').read_text()
d=follow(w,'15190','sorter-before-expiry'); s=state(); tick=int(re.search(r'tick=(\d+)',s)[1])
while tick<5120:
 n=min(40,(5120-tick)//10)
 s=step(w,f'rep {n} Period');print(s.splitlines()[:2],flush=True)
 if 'input=Normal' not in s: f['game'](w)
 t=int(re.search(r'tick=(\d+)',s)[1]);assert t>tick;tick=t
archive(w,'crew-expired-unread'); print('expired',read('crew-expired-unread'),flush=True)
d=follow(w,'15190','sorter-after-expiry'); rows=chat(w,d,'original-sorter-claim')
print(rows,flush=True)
rows=choose(w,rows,'About between','unread-willow');print(rows,flush=True)
rows=choose(w,rows,'Patch the survey line','used-real-willow');f['game'](w);archive(w,'unread-willow-used'); print(read('unread-willow-used'),flush=True)
d=follow(w,'15232','old-buyer-after-willow');step(w,'tap C;tap '+d+';wait 0.35');rows=snap(w,'old-crew-reader');print(rows,flush=True)
f['game'](w);archive(w,'old-crew-after-reading');step(w,'quit')
