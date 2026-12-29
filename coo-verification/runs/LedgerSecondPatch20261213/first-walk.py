from drive import *
import runpy
f=runpy.run_path(str(r/'finish-play.py'));w='ledger-before'
f['launch'](w,'six-timber')
d=follow(w,'15317','at-original-line');step(w,'tap C;tap '+d+';wait 0.4')
rows=snap(w,'willow-supply');print(rows,flush=True)
pick=next(l for l in rows if any(s in l.lower() for s in ('salvage','gather','pull the spare','take the spare','take spare')) and not 'sword' in l)
step(w,'tap '+key(rows,pick)+';wait 0.4');f['game'](w);archive(w,'two-stakes-and-wood')
d=follow(w,'15190','at-original-sorter');rows=chat(w,d,'sorter-first')
print(rows,flush=True)
pick=next(l for l in rows if 'something wrong' in l.lower() or 'survey stakes' in l.lower())
rows=choose(w,rows,pick,'sorter-takes-work');print(rows,flush=True)
rows=choose(w,rows,'see to it','accepted');f['game'](w);archive(w,'ready-for-crew')
d=follow(w,'15232','at-original-buyer');rows=chat(w,d,'quartermaster');rows=choose(w,rows,'Trade','buy-and-sell');print(rows,flush=True)
