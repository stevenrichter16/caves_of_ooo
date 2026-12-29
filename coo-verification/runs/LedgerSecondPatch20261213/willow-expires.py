from drive import *
import runpy,json
f=runpy.run_path(str(r/'finish-play.py'));w='willow-expires'
f['launch'](w,'fixed-continue-checked')
remaining=42
while remaining:
 n=min(remaining,14);step(w,f'rep {n} Period');remaining-=n
archive(w,'willow-due');q=json.loads(cmd(r/'read-ledger.py',r/'willow-due'));print(q,flush=True)
assert q['tick']==5830 and q['site']['stage']!=2 and q['drams']==21,q
d=follow(w,'15232','willow-due-at-buyer')
step(w,'tap C;tap '+d+';wait 0.3');rows=snap(w,'counter')
step(w,'tap '+key(rows,'examine')+';wait 0.3');rows=snap(w,'reopened-order');print(rows,flush=True)
joined=' '.join(' '.join(rows).split())
assert 'Wants 6 more' in joined and '2 lots' in joined,joined
f['game'](w);archive(w,'willow-order-read');step(w,'quit')
