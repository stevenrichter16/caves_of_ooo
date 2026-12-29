from drive import *
import sys,json,runpy
f=runpy.run_path(str(r/'finish-play.py'));w,src,entry=sys.argv[1:4]
def state(n):return json.loads(cmd(r/'read-ledger.py',r/n))
def inspect_buyer(label):
 d=follow(w,'15232',w+'-'+label+'-at-buyer')
 step(w,'tap C;tap '+d+';wait 0.32');rows=snap(w,'contact-'+label)
 step(w,'tap '+key(rows,'examine')+';wait 0.35');rows=snap(w,label);print(label,rows,flush=True)
 f['game'](w);return ' '.join(rows)
f['launch'](w,src)
if entry=='buyer-first':
 rows=inspect_buyer('broken-reader')
 assert '6 more' in rows.lower()
if entry=='physical':
 d=follow(w,'15317',w+'-at-line');step(w,'tap C;tap '+d+';wait 0.32')
 rows=snap(w,'willow-quote');print(rows,flush=True)
 step(w,'tap '+key(rows,'patch the survey line')+';wait 0.3')
else:
 d=follow(w,'15190',w+'-at-sorter');rows=chat(w,d,'sorter')
 rows=choose(w,rows,'About between','willow-quote');print(rows,flush=True)
 step(w,'tap '+key(rows,'Patch the survey line')+';wait 0.32')
f['game'](w);archive(w,w+'-paid')
q=state(w+'-paid');print(q,flush=True);assert not any(a[0]=='WillowHaftComponent' for a in q['goods'].values()) and q['site']['until']-q['site']['at']==700
rows=inspect_buyer('current-repair');assert 'supplied this repair 1 time' in rows
archive(w,w+'-read');print(state(w+'-read'),flush=True);step(w,'quit')
