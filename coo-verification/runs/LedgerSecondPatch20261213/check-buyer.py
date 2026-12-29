from drive import *
import sys,runpy,json
f=runpy.run_path(str(r/'finish-play.py'));w,src=sys.argv[1:3]
f['launch'](w,src);d=follow(w,'15232',w+'-close')
step(w,'tap C;tap '+d+';wait 0.35');rows=snap(w,'counter');step(w,'tap '+key(rows,'examine')+';wait 0.35');rows=snap(w,'counter-state');print(rows,flush=True)
if not any('holding' in row for row in rows):
 for n in range(4):
  step(w,'tap Right;wait 0.2');more=snap(w,'counter-state-'+str(n+2));print(more,flush=True)
  if any('holding' in row for row in more):break
f['game'](w);archive(w,w+'-checked');step(w,'quit')
